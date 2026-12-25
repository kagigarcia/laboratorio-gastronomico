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
        if (o.Situacao == SituacaoOficina.Planejada || o.Data is not { } d || Relogio.Dia(d) > relogio.Hoje) throw new RegraException("O questionário abre no dia da oficina.", 409);
        return o;
    }

    public async Task<RespondidaResponse> ResponderAsync(string codigo, ResponderRequest r, CancellationToken ct)
    {
        // Folgado de propósito: a turma inteira costuma responder pela mesma rede.
        limite.Usar($"avaliacao:{quem.Origem}", 200, TimeSpan.FromHours(1));
        var o = await AbertaAsync(codigo, ct);
        if (r.Momento is null) throw new RegraException("Diga se é antes ou depois da oficina.", campo: "momento");
        var momento = Regras.Escolha(r.Momento, "momento", "Momento");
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
        int Acertos(string id, Momento m) => a.Count(x => x.Momento == m && x.Certas.Contains(id));
        // Em ordem alfabética, e não de chegada, para o comentário não indicar quem respondeu.
        return new(o.AvaliacaoCodigo, Total, Resumir(a, Momento.Antes), Resumir(a, Momento.Depois),
            [.. Questionario.Perguntas.Select(p => new AcertosResponse(p.Texto, Acertos(p.Id, Momento.Antes), Acertos(p.Id, Momento.Depois)))],
            [.. a.Where(x => x.Comentario is not null).Select(x => x.Comentario!).Order(StringComparer.Create(Regras.PtBr, true))], Perguntas());
    }

    public async Task<AvaliacaoPeriodoResponse> PeriodoAsync(DateOnly de, DateOnly ate, CancellationToken ct)
    {
        var oficinas = (await db.Oficinas.AsNoTracking().Where(o => o.Simulado == quem.Simulado && o.Data != null).Select(o => new { o.Id, o.Data }).ToListAsync(ct))
            .Where(o => Relogio.Dia(o.Data!.Value) >= de && Relogio.Dia(o.Data.Value) <= ate).Select(o => o.Id).ToList();
        var a = await db.Avaliacoes.AsNoTracking().Where(x => oficinas.Contains(x.OficinaId)).ToListAsync(ct);
        return new(a.Select(x => x.OficinaId).Distinct().Count(), Total, Resumir(a, Momento.Antes), Resumir(a, Momento.Depois));
    }

    private static MomentoResponse Resumir(List<Avaliacao> todas, Momento m)
    {
        var a = todas.Where(x => x.Momento == m).ToList();
        int Contar(Preparo p) => a.Count(x => x.Preparo == p);
        return new(a.Count, a.Count == 0 ? null : a.Average(x => x.Certas.Count), Contar(Preparo.Sim), Contar(Preparo.EmParte), Contar(Preparo.AindaNao));
    }

    public async Task ApagarAsync(int oficinaId, CancellationToken ct)
    {
        var o = await db.Oficinas.Where(x => x.Id == oficinaId).AcharAsync("Oficina não encontrada.", ct);
        await db.Avaliacoes.Where(a => a.OficinaId == oficinaId).ExecuteDeleteAsync(ct);
        db.Auditar(quem, relogio, "apagou as respostas da avaliação", o.Titulo);
    }
}
