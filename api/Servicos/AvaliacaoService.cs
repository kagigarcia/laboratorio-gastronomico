using Microsoft.EntityFrameworkCore;
using RedeSolidaria.Contratos;
using RedeSolidaria.Dados;
using RedeSolidaria.Dominio;

namespace RedeSolidaria.Servicos;

public interface IAvaliacaoService
{
    Task<QuestionarioResponse> AbrirAsync(string codigo, CancellationToken ct);
    Task<RespondidaResponse> ResponderAsync(string codigo, ResponderRequest r, CancellationToken ct);
    Task<AvaliacaoResponse> ResultadoAsync(int oficinaId, CancellationToken ct);
    Task<AvaliacaoPeriodoResponse> PeriodoAsync(DateOnly de, DateOnly ate, CancellationToken ct);
    /// <summary>Fecha antes do prazo, para ver o resultado ainda na aula. Não dá para abrir de novo.</summary>
    Task EncerrarAsync(int oficinaId, CancellationToken ct);
    Task ApagarAsync(int oficinaId, CancellationToken ct);
}

/// <summary>Questionário anônimo, respondido antes e depois da oficina. Compara o grupo, não cada pessoa.</summary>
public sealed class AvaliacaoService(Banco db, Contexto quem, Relogio relogio, LimiteTentativas limite) : IAvaliacaoService
{
    private static int Total => Questionario.Perguntas.Count;

    public async Task<QuestionarioResponse> AbrirAsync(string codigo, CancellationToken ct)
    {
        var o = await AbertaAsync(codigo, ct);
        return new(o.Titulo, o.Data, o.Simulado, Perguntas());
    }

    private static List<PerguntaResponse> Perguntas() => [.. Questionario.Perguntas.Select(p => new PerguntaResponse(p.Id, p.Texto, p.Opcoes))];

    private async Task<Oficina> AbertaAsync(string codigo, CancellationToken ct)
    {
        var limpo = codigo.Trim().ToUpperInvariant();
        var o = await db.Oficinas.Where(x => x.AvaliacaoCodigo == limpo).AcharAsync("Questionário não encontrado. Confira o código com a equipe.", ct);
        if (o.Situacao == SituacaoOficina.Cancelada) throw new RegraException("Esta oficina foi cancelada.", 409);
        if (o.Situacao == SituacaoOficina.Planejada) throw new RegraException("O questionário abre no dia da oficina.", 409);
        if (o.AvaliacaoEncerradaEm is not null) throw new RegraException("Este questionário já foi encerrado.", 409);
        relogio.ConferirLancamento(o.Data, o.LancarAte);
        return o;
    }

    public async Task<RespondidaResponse> ResponderAsync(string codigo, ResponderRequest r, CancellationToken ct)
    {
        // Folgado de propósito: a turma inteira costuma responder pela mesma rede.
        limite.Usar($"avaliacao:{quem.Origem}", 200, TimeSpan.FromHours(1));
        var o = await AbertaAsync(codigo, ct);
        if (r.Momento is null) throw new RegraException("Diga se é antes ou depois da oficina.", campo: "momento");
        var momento = Regras.Escolha(r.Momento, "momento", "Momento");
        if (o.MomentoEncerrado == momento) throw new RegraException($"As respostas de {(momento == Momento.Antes ? "antes" : "depois")} da oficina já foram encerradas, porque o resultado delas já apareceu.", 409, "momento");
        var respostas = r.Respostas ?? [];
        for (var i = 0; i < Total; i++)
            if (i >= respostas.Count || respostas[i] is not { } n || n < 0 || n >= Questionario.Perguntas[i].Opcoes.Count)
                throw new RegraException($"Pergunta {i + 1}: escolha uma resposta.", campo: $"respostas.{i}");
        var preparo = Regras.Escolha(r.Preparo, "preparo", "Como você se sente");
        var comentario = Regras.Opcional(r.Comentario, "comentario", "Comentário", 500);
        // Sem nome, o limite é o número de inscritos: evita que o link seja respondido muitas vezes.
        var inscritos = await db.Inscricoes.CountAsync(i => i.OficinaId == o.Id, ct);
        if (await db.Avaliacoes.CountAsync(a => a.OficinaId == o.Id && a.Momento == momento, ct) >= inscritos)
            throw new RegraException(inscritos == 0 ? "Esta oficina ainda não tem inscritos." : "Já chegaram respostas de todas as pessoas inscritas. Fale com a equipe se faltou a sua.", 409);

        var certas = Questionario.Perguntas.Where((p, i) => respostas[i] == p.Certa).Select(p => p.Id).ToList();
        db.Avaliacoes.Add(new Avaliacao { OficinaId = o.Id, Momento = momento, Certas = certas, Preparo = preparo, Comentario = comentario });
        return momento == Momento.Antes ? new(null, Total, [])
            : new(certas.Count, Total, [.. Questionario.Perguntas.Select(p => new CorrecaoResponse(p.Texto, certas.Contains(p.Id), p.Opcoes[p.Certa], p.Porque))]);
    }

    public async Task<AvaliacaoResponse> ResultadoAsync(int oficinaId, CancellationToken ct)
    {
        var o = await db.Oficinas.AsNoTracking().Where(x => x.Id == oficinaId && x.Simulado == quem.Simulado).AcharAsync("Oficina não encontrada.", ct);
        var a = await db.Avaliacoes.AsNoTracking().Where(x => x.OficinaId == oficinaId).ToListAsync(ct);
        var encerrada = Encerrada(o);
        List<Avaliacao>? De(Momento m) => a.Where(x => x.Momento == m).ToList() is var l && Anonimato.Mostra(l.Count, Encerrada(o, m)) ? l : null;
        var (antes, depois) = (De(Momento.Antes), De(Momento.Depois));
        // Em ordem alfabética, e não de chegada, para o comentário não indicar quem respondeu.
        return new(o.AvaliacaoCodigo, Total, encerrada, encerrada ? null : o.MomentoEncerrado, Resumir(antes, a.Count(x => x.Momento == Momento.Antes)), Resumir(depois, a.Count(x => x.Momento == Momento.Depois)),
            antes is null && depois is null ? [] : [.. Questionario.Perguntas.Select(p => new AcertosResponse(p.Texto, antes?.Count(x => x.Certas.Contains(p.Id)), depois?.Count(x => x.Certas.Contains(p.Id))))],
            [.. (antes ?? []).Concat(depois ?? []).Select(x => x.Comentario).OfType<string>().Order(StringComparer.Create(Regras.PtBr, true))], Perguntas());
    }

    /// <summary>Cancelar não encerra: dá para voltar atrás, e a comparação do antes com o depois mostraria a próxima resposta.</summary>
    private bool Encerrada(Oficina o) => o.AvaliacaoEncerradaEm is not null || o.LancarAte < relogio.Agora;
    private bool Encerrada(Oficina o, Momento m) => Encerrada(o) || o.MomentoEncerrado == m;

    public async Task EncerrarAsync(int oficinaId, CancellationToken ct)
    {
        var o = await DoCadernoAsync(oficinaId, ct);
        if (Encerrada(o)) throw new RegraException("O questionário desta oficina já está encerrado.", 409);
        if (await db.Avaliacoes.CountAsync(a => a.OficinaId == o.Id && a.Momento == Momento.Depois, ct) < Anonimato.Minimo)
            throw new RegraException($"Espere pelo menos {Anonimato.Minimo} respostas do fim da oficina. Com menos, o resultado não aparece, para ninguém ser identificado.", 409);
        o.AvaliacaoEncerradaEm = relogio.Agora;
        db.Auditar(quem, relogio, "encerrou a avaliação da oficina", $"oficina {o.Id}");
    }

    private Task<Oficina> DoCadernoAsync(int id, CancellationToken ct) => db.Oficinas.Where(x => x.Id == id && x.Simulado == quem.Simulado).AcharAsync("Oficina não encontrada.", ct);

    public async Task<AvaliacaoPeriodoResponse> PeriodoAsync(DateOnly de, DateOnly ate, CancellationToken ct)
    {
        var oficinas = (await db.Oficinas.AsNoTracking().Where(o => o.Simulado == quem.Simulado && o.Data != null).ToListAsync(ct))
            .Where(o => Relogio.Dia(o.Data!.Value) >= de && Relogio.Dia(o.Data.Value) <= ate).ToDictionary(o => o.Id);
        var a = await db.Avaliacoes.AsNoTracking().Where(x => oficinas.Keys.Contains(x.OficinaId)).ToListAsync(ct);
        // O mínimo vale para cada oficina e momento. Somadas, duas respostas de uma turma apareceriam por diferença entre dois relatórios.
        var grupos = a.GroupBy(x => (x.OficinaId, x.Momento)).Select(g => (g.Key, Mostra: Anonimato.Mostra(g.Count(), Encerrada(oficinas[g.Key.OficinaId], g.Key.Momento)), Respostas: g.ToList())).ToList();
        MomentoResponse Somar(Momento m) => grupos.Where(g => g.Mostra && g.Key.Momento == m).SelectMany(g => g.Respostas).ToList() is var l && l.Count > 0 ? Resumir(l, l.Count) : Resumir(null, 0);
        return new(grupos.Where(g => g.Mostra).Select(g => g.Key.OficinaId).Distinct().Count(), Total, Somar(Momento.Antes), Somar(Momento.Depois),
            grupos.Where(g => !g.Mostra).Select(g => g.Key.OficinaId).Distinct().Count());
    }

    private static MomentoResponse Resumir(List<Avaliacao>? a, int respostas)
    {
        int? Contar(Preparo p) => a?.Count(x => x.Preparo == p);
        return new(respostas, a?.Average(x => x.Certas.Count), Contar(Preparo.Sim), Contar(Preparo.EmParte), Contar(Preparo.AindaNao));
    }

    public async Task ApagarAsync(int oficinaId, CancellationToken ct)
    {
        var o = await DoCadernoAsync(oficinaId, ct);
        (o.AvaliacaoEncerradaEm, o.MomentoEncerrado) = (null, null); // Sem respostas antigas, o questionário pode ser usado de novo dentro do prazo.
        await db.Avaliacoes.Where(a => a.OficinaId == oficinaId).ExecuteDeleteAsync(ct);
        db.Auditar(quem, relogio, "apagou as respostas da avaliação", $"oficina {o.Id}");
    }
}
