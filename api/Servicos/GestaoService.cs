using System.Globalization;
using Microsoft.EntityFrameworkCore;
using RedeSolidaria.Contratos;
using RedeSolidaria.Dados;
using RedeSolidaria.Dominio;

namespace RedeSolidaria.Servicos;

public interface IGestaoService
{
    Task<PainelResponse> PainelAsync(CancellationToken ct);
    Task PublicarAsync(CancellationToken ct);
    Task MudarModoAsync(Modo? modo, CancellationToken ct);
    Task MudarInicioAsync(string? mes, CancellationToken ct);
    Task MudarMetasAsync(MetasRequest r, CancellationToken ct);
    Task SalvarEntregaAsync(string id, SalvarEntregaRequest r, CancellationToken ct);
    Task<FormacaoResponse> FormacaoAsync(CancellationToken ct);
    Task<int> SalvarOficinaAsync(int? id, SalvarOficinaRequest r, CancellationToken ct);
    Task SalvarPresencaAsync(int oficinaId, IReadOnlyList<int> presentes, CancellationToken ct);
    Task ApagarContatosAsync(int oficinaId, CancellationToken ct);
    Task RetirarInscricaoAsync(int id, CancellationToken ct);
    Task MarcarAutorizacoesAsync(int id, AutorizacoesRequest r, CancellationToken ct);
    Task CorrigirInscricaoAsync(int id, CorrigirInscricaoRequest r, CancellationToken ct);
    Task ApagarParticipanteAsync(int inscricaoId, CancellationToken ct);
    Task ApagarEstudanteAsync(int id, CancellationToken ct);
    Task<int> SalvarEstudanteAsync(int? id, SalvarEstudanteRequest r, CancellationToken ct);
    Task<int> CriarAtividadeAsync(CriarAtividadeRequest r, CancellationToken ct);
    Task CorrigirAtividadeAsync(int id, CorrigirAtividadeRequest r, CancellationToken ct);
    Task ExcluirAtividadeAsync(int id, CancellationToken ct);
    Task<IReadOnlyList<RelatorioResponse>> RelatoriosAsync(CancellationToken ct);
    Task<RelatorioCompletoResponse> RelatorioAsync(int id, CancellationToken ct);
    Task<int> SalvarRelatorioAsync(int? id, SalvarRelatorioRequest r, CancellationToken ct);
}

/// <summary>Painel, entregas, formação e relatórios.</summary>
public sealed class GestaoService(Banco db, Contexto quem, Relogio relogio, IIndicadoresService indicadores, IRedeService rede, ILaboratorioService laboratorio, IAvaliacaoService avaliacao, IAuditoriaService auditoria) : IGestaoService
{
    public static PainelPublicoResponse Ver(Publicacao p) => new(p.Mes, p.PublicadaEm, p.MassaG, p.Operacoes, p.Pessoas, p.Oficinas, p.Rodadas, p.Prototipos, p.Estudantes);

    // ---------- Painel ----------

    public async Task<PainelResponse> PainelAsync(CancellationToken ct)
    {
        var entregas = await indicadores.EntregasAsync(ct);
        var c = await indicadores.CalcularAsync(quem.Simulado, ct);
        var mes = Projeto.MesDe(relogio.Hoje, await db.InicioAsync(ct));
        var publicacoes = await db.Publicacoes.AsNoTracking().OrderByDescending(p => p.Mes).ToListAsync(ct);
        return new(mes, await TarefasAsync(entregas, mes, ct), c.Indicadores, c.Massa, c.Marcos, entregas, Ver(await ResumoAsync(ct)), [.. publicacoes.Select(Ver)]);
    }

    /// <summary>O que fazer agora, do mais urgente para o menos urgente.</summary>
    private async Task<IReadOnlyList<TarefaResponse>> TarefasAsync(IReadOnlyList<EntregaResponse> entregas, int mes, CancellationToken ct)
    {
        List<TarefaResponse> t = [];
        var novas = (await rede.OfertasAsync(ct)).Where(o => o.Situacao == SituacaoOferta.Nova).OrderBy(o => o.RetirarAte).ToList();
        if (novas.Count(o => o.CriadaEm > relogio.Agora.AddHours(-1)) is >= OfertasDemais and var chegaram)
            t.Add(new(TipoTarefa.Oferta, $"{chegaram} ofertas em uma hora", "É muito mais do que o normal. Pode ser alguém enviando ofertas falsas: ligue antes de combinar qualquer retirada.", "Ver ofertas", "/equipe/ofertas", true));
        foreach (var o in novas)
            t.Add(new(TipoTarefa.Oferta, $"{o.Alimento}, {Regras.Kg(o.QuantidadeG)}", o.Vencida ? "O prazo de retirada passou. Combine de novo ou recuse." : $"Oferta nova. Retirar até {Quando(o.RetirarAte)}.",
                "Responder", $"/equipe/ofertas?abrir={o.Id}", o.Vencida || o.RetirarAte < relogio.Agora.AddHours(24)));
        var lotes = await db.Lotes.AsNoTracking().Include(l => l.Usos).Where(l => l.Simulado == quem.Simulado).OrderBy(l => l.Id).ToListAsync(ct);
        foreach (var l in lotes)
        {
            var vencido = l.RetirarAte < relogio.Agora;
            var tarefa = l.Situacao switch
            {
                SituacaoLote.EmTriagem => new TarefaResponse(TipoTarefa.Triagem, $"{l.Alimento}, {Regras.Kg(l.RecebidoG)}", $"{l.Codigo} chegou e espera a triagem.", "Fazer triagem",
                    $"/equipe/lotes/{l.Id}/triagem", true),
                SituacaoLote.Disponivel => new(TipoTarefa.Receptor, $"{l.Alimento}, {Regras.Kg(l.AprovadoG ?? 0)}", vencido ? $"{l.Codigo}: o prazo passou sem ninguém reservar." : $"{l.Codigo} espera uma instituição até {Quando(l.RetirarAte!.Value)}.",
                    vencido ? "Resolver" : "Ver lote", $"/equipe/lotes/{l.Id}", vencido),
                SituacaoLote.Reservado => new(TipoTarefa.Retirada, $"{l.Alimento}, {Regras.Kg(l.AprovadoG ?? 0)}", vencido ? $"{l.Codigo}: o prazo passou e a entrega não foi confirmada." : $"{l.Codigo} reservado. Retirada até {Quando(l.RetirarAte!.Value)}.",
                    vencido ? "Resolver" : "Ver lote", $"/equipe/lotes/{l.Id}", vencido),
                SituacaoLote.EmEnsaio when l.SaldoG > 0 => new(TipoTarefa.Cozinha, $"{l.Alimento}, {Regras.Kg(l.SaldoG)}", $"{l.Codigo} está liberado para a cozinha.", "Registrar ensaio", $"/equipe/ensaios/novo?lote={l.Id}", false),
                _ => null,
            };
            if (tarefa is not null) t.Add(tarefa);
        }
        t.AddRange(await LancamentosAsync(ct));
        if (quem.Coordenacao)
        {
            t.AddRange(await PrazosDeDadosAsync(ct));
            var ate = relogio.Hoje.AddDays(DiasDeAviso);
            foreach (var p in await db.Pendencias.AsNoTracking().Where(p => p.Prazo <= ate && (p.Situacao == SituacaoPendencia.Aberta || p.Situacao == SituacaoPendencia.Andamento)).OrderBy(p => p.Prazo).ToListAsync(ct))
                t.Add(new(TipoTarefa.Pendencia, p.Titulo, p.Prazo < relogio.Hoje ? "O prazo desta pendência já passou." : p.Prazo == relogio.Hoje ? "O prazo desta pendência é hoje." : $"Resolva até {p.Prazo!.Value.ToString("dd/MM", Regras.PtBr)}.",
                    "Ver pendência", $"/equipe/pendencias?abrir={p.Id}", p.Prazo <= relogio.Hoje));
        }
        foreach (var r in await db.Receitas.AsNoTracking().Where(r => r.Simulado == quem.Simulado && r.Situacao == SituacaoReceita.Enviada).OrderBy(r => r.Id).ToListAsync(ct))
            t.Add(new(TipoTarefa.Receita, r.Titulo, r.Tipo == TipoReceita.Receita ? "Receita enviada pelo site, esperando revisão." : "Dica enviada pelo site, esperando revisão.", "Revisar", $"/equipe/receitas/{r.Id}", false));
        foreach (var e in entregas.Where(e => e.Situacao != SituacaoEntrega.Concluida && e.Prazo <= mes + 1))
            t.Add(new(TipoTarefa.Entrega, e.Titulo, e.Prazo < mes ? "O prazo da proposta já passou." : e.Prazo == mes ? "Vence neste mês." : "Vence no mês que vem.", "Ver entrega", $"/equipe/cronograma?abrir={e.Id}", e.Prazo < mes));
        return [.. t.OrderByDescending(x => x.Urgente).ThenBy(x => x.Tipo)];
    }

    private const int OfertasDemais = 15;

    private static string Quando(DateTimeOffset d) => Relogio.Quando(d);

    private static bool TemContatos(Oficina o) => o.Inscricoes.Any(i => i.Contato is not null || i.Responsavel is not null || i.ContatoResponsavel is not null);

    /// <summary>Uma semana antes, para dar tempo de cumprir o que o aviso de privacidade promete.</summary>
    private const int DiasDeAviso = 7;

    /// <summary>Contatos no fim do prazo que a escola definiu. O sistema lembra; quem apaga é a coordenação.</summary>
    private async Task<IEnumerable<TarefaResponse>> PrazosDeDadosAsync(CancellationToken ct)
    {
        var agora = relogio.Agora;
        var passadas = (await db.Oficinas.AsNoTracking().Include(o => o.Inscricoes).Where(o => o.Simulado == quem.Simulado && o.Data != null && o.Data < agora).OrderBy(o => o.Data).ToListAsync(ct))
            .Where(o => o.LancarAte < agora && TemContatos(o)).ToList();
        if (passadas.Count == 0) return [];
        if (await db.PrazoContatosAsync(ct) is not { } dias)
            return [new(TipoTarefa.Privacidade, "Prazo para guardar contatos", $"{(passadas.Count == 1 ? "Uma oficina já terminou e ainda guarda" : $"{passadas.Count} oficinas já terminaram e ainda guardam")} contatos. Defina por quantos dias eles ficam.", "Definir prazo", "/equipe/ajustes", false)];
        return passadas.Select(o => (Oficina: o, Ate: Relogio.Dia(o.Data!.Value).AddDays(dias))).Where(x => x.Ate.AddDays(-DiasDeAviso) <= relogio.Hoje)
            .Select(x => new TarefaResponse(TipoTarefa.Privacidade, x.Oficina.Titulo, x.Ate < relogio.Hoje ? $"Os contatos passaram do prazo de {dias} dias. Apague para cumprir o que o aviso de privacidade promete."
                : $"Apague os contatos até {x.Ate.ToString("dd/MM", Regras.PtBr)}. É o prazo do aviso de privacidade.", "Apagar contatos", $"/equipe/formacao/{x.Oficina.Id}", x.Ate <= relogio.Hoje));
    }

    /// <summary>Chamada e fichas de papel que ainda cabem no prazo de lançamento.</summary>
    private async Task<IEnumerable<TarefaResponse>> LancamentosAsync(CancellationToken ct)
    {
        var agora = relogio.Agora;
        var limite = agora.AddHours(-Projeto.HorasParaLancar);
        var amanha = agora.AddDays(1);
        List<TarefaResponse> t = [];
        foreach (var o in await db.Oficinas.AsNoTracking().Include(o => o.Inscricoes).Where(o => o.Simulado == quem.Simulado && o.Data >= limite && o.Data <= amanha
            && (o.Situacao == SituacaoOficina.Aberta || o.Situacao == SituacaoOficina.Realizada)).OrderBy(o => o.Data).ToListAsync(ct))
        {
            if (Relogio.Dia(o.Data!.Value) > relogio.Hoje) continue;
            var prazo = Quando(o.LancarAte!.Value);
            if (o.Situacao == SituacaoOficina.Aberta) t.Add(new(TipoTarefa.Oficina, o.Titulo, $"Registre a presença até {prazo}.", "Fazer chamada", $"/equipe/formacao/{o.Id}", true));
            else if (o.AvaliacaoEncerradaEm is null && o.MomentoEncerrado != Momento.Depois && o.Inscricoes.Count(i => i.Presente) - await db.Avaliacoes.CountAsync(a => a.OficinaId == o.Id && a.Momento == Momento.Depois, ct) is > 0 and var faltam)
                t.Add(new(TipoTarefa.Oficina, o.Titulo, $"{(faltam == 1 ? "Falta 1 avaliação" : $"Faltam {faltam} avaliações")} do fim da oficina. Lance até {prazo}.", "Lançar fichas", $"/equipe/formacao/{o.Id}", true));
        }
        foreach (var p in (await db.Provas.AsNoTracking().Include(p => p.Prototipo).Include(p => p.Notas).Where(p => p.Prototipo!.Ensaio!.Simulado == quem.Simulado && p.Data >= limite && p.Data <= amanha).ToListAsync(ct))
            .Where(p => Relogio.Dia(p.Data) <= relogio.Hoje && p.EncerradaEm is null && p.Notas.Count < p.Pessoas).OrderBy(p => p.Data))
        {
            var faltam = p.Pessoas - p.Notas.Count;
            t.Add(new(TipoTarefa.Prova, $"Prova de sabor: {p.Prototipo!.Nome}", $"{(faltam == 1 ? "Falta 1 nota" : $"Faltam {faltam} notas")}. Lance até {Quando(p.LancarAte)}.", "Lançar notas", $"/equipe/sabor/{p.Id}", true));
        }
        return t;
    }

    /// <summary>Totais reais, sem nada que identifique pessoas ou parceiros.</summary>
    private async Task<Publicacao> ResumoAsync(CancellationToken ct)
    {
        var c = await indicadores.CalcularAsync(simulado: false, ct);
        return new()
        {
            Mes = relogio.Hoje.ToString("yyyy-MM"), PublicadaEm = relogio.Agora, MassaG = c.Massa.TotalG, Operacoes = c.Realizado("operacoes"), Pessoas = c.Realizado("pessoas"),
            Oficinas = c.Realizado("oficinas"), Rodadas = c.Realizado("rodadas"), Prototipos = c.Realizado("prototipos"), Estudantes = c.Realizado("estudantes"),
        };
    }

    public async Task PublicarAsync(CancellationToken ct)
    {
        var p = await ResumoAsync(ct);
        if (await db.Publicacoes.AnyAsync(x => x.Mes == p.Mes, ct))
            throw new RegraException("Este mês já tem uma atualização publicada. Ela fica guardada como evidência; publique a próxima em outro mês.", 409);
        db.Publicacoes.Add(p);
        db.Auditar(quem, relogio, "publicou atualização do painel", p.Mes);
    }

    public async Task MudarModoAsync(Modo? modo, CancellationToken ct)
    {
        var novo = Regras.Escolha(modo, "modo", "Modo");
        if (novo == Modo.Real)
        {
            if (await db.LerAjusteAsync(BancoExtensoes.ChaveContato, ct) is null)
                throw new RegraException("Antes de operar com doações reais, informe o contato que aparece no aviso de privacidade.");
            var faltam = (await indicadores.EntregasAsync(ct)).Where(e => e.Libera && e.Situacao != SituacaoEntrega.Concluida).Select(e => e.Titulo).ToList();
            faltam.AddRange(await db.Pendencias.Where(p => p.Trava && (p.Situacao == SituacaoPendencia.Aberta || p.Situacao == SituacaoPendencia.Andamento)).OrderBy(p => p.Id).Select(p => p.Titulo).ToListAsync(ct));
            // Sem lista, ninguém olhou o que falta decidir. Depois de montada, a coordenação muda, dispensa ou tira a trava do que quiser.
            if (!await db.Pendencias.AnyAsync(ct)) faltam.Add("Montar a lista em Projeto > Pendências (dá para começar pela sugerida)");
            if (faltam.Count > 0) throw new RegraException($"Antes de operar com doações reais, conclua: {string.Join("; ", faltam)}.");
        }
        await db.GravarAjusteAsync(BancoExtensoes.ChaveModo, novo.ToString(), ct);
        db.Auditar(quem, relogio, novo == Modo.Real ? "iniciou a operação real" : "voltou para a fase de teste");
    }

    /// <summary>Muda o primeiro mês. Todos os prazos, contados em meses do projeto, andam junto.</summary>
    public async Task MudarInicioAsync(string? mes, CancellationToken ct)
    {
        if (!DateOnly.TryParseExact($"{mes}-01", "yyyy-MM-dd", out var d) || d < new DateOnly(2026, 12, 1) || d > new DateOnly(2027, 12, 1))
            throw new RegraException("Mês de início: escolha entre dezembro de 2026 e dezembro de 2027.", campo: "mes");
        await db.GravarAjusteAsync(BancoExtensoes.ChaveInicio, mes!, ct);
        db.Auditar(quem, relogio, "mudou o início do projeto", d.ToString("MMMM 'de' yyyy", Regras.PtBr));
    }

    /// <summary>A equipe pode mirar mais alto. A meta da proposta continua guardada e nunca diminui.</summary>
    public async Task MudarMetasAsync(MetasRequest r, CancellationToken ct)
    {
        var atuais = await db.AlvosAsync(ct);
        List<string> mudou = [];
        foreach (var (id, valor) in r.Metas ?? new Dictionary<string, int?>())
        {
            var m = Projeto.Ajustaveis.GetValueOrDefault(id) ?? throw new RegraException("Esta meta não pode ser mudada.");
            var novo = valor ?? m.Proposta;
            if (novo < m.Proposta) throw new RegraException($"{m.Nome}: a proposta aprovada prevê {m.Proposta}. A meta da equipe pode ser igual ou maior.", campo: id);
            if (novo > 100_000) throw new RegraException($"{m.Nome}: número grande demais. Confira o valor.", campo: id);
            var antes = atuais.GetValueOrDefault(id, m.Proposta);
            if (novo == antes) continue;
            if (novo == m.Proposta) db.Ajustes.Remove(await db.Ajustes.SingleAsync(a => a.Chave == BancoExtensoes.PrefixoMeta + id, ct));
            else await db.GravarAjusteAsync(BancoExtensoes.PrefixoMeta + id, novo.ToString(CultureInfo.InvariantCulture), ct);
            mudou.Add($"{m.Nome.ToLowerInvariant()} de {antes} para {novo}");
        }
        if (mudou.Count > 0) db.Auditar(quem, relogio, "mudou as metas da equipe", string.Join("; ", mudou));
    }

    public async Task SalvarEntregaAsync(string id, SalvarEntregaRequest r, CancellationToken ct)
    {
        var e = Projeto.Entregas.FirstOrDefault(x => x.Id == id) ?? throw new RegraException("Entrega não encontrada.", 404);
        if (e.Libera && !quem.Coordenacao) throw new RegraException("Só a coordenação atualiza as entregas que liberam a operação real.", 403);
        var situacao = Regras.Escolha(r.Situacao, "situacao", "Situação");
        var evidencia = Regras.Opcional(r.Evidencia, "evidencia", "Evidência", 500);
        if (situacao == SituacaoEntrega.Concluida && evidencia is null && !await db.Anexos.AnyAsync(a => a.Tipo == TipoAnexo.Entrega && a.Alvo == id, ct))
            throw new RegraException("Para concluir, anexe um arquivo ou informe a evidência: um link ou onde o documento está guardado.", campo: "evidencia");
        var x = await db.Entregas.FindAsync([id], ct) ?? db.Entregas.Add(new EntregaRegistro { Id = id }).Entity;
        (x.Situacao, x.Evidencia, x.Observacao) = (situacao, evidencia, Regras.Opcional(r.Observacao, "observacao", "Observação", 1000));
        x.ConcluidaEm = situacao == SituacaoEntrega.Concluida ? relogio.AteHoje(r.ConcluidaEm, "concluidaEm", "Data de conclusão") : null;
        db.Auditar(quem, relogio, $"marcou entrega como {situacao switch { SituacaoEntrega.Concluida => "concluída", SituacaoEntrega.Andamento => "em andamento", _ => "pendente" }}", e.Titulo);
    }

    // ---------- Formação ----------

    public async Task<FormacaoResponse> FormacaoAsync(CancellationToken ct)
    {
        var oficinas = await db.Oficinas.AsNoTracking().Include(o => o.Inscricoes).Where(o => o.Simulado == quem.Simulado).ToListAsync(ct);
        var estudantes = await db.Estudantes.AsNoTracking().Include(e => e.Atividades).Where(e => e.Simulado == quem.Simulado).OrderBy(e => e.Nome).ToListAsync(ct);
        var atividades = await db.Atividades.AsNoTracking().Include(a => a.Estudantes).Where(a => a.Estudantes.Any(e => e.Simulado == quem.Simulado)).OrderByDescending(a => a.Data).ThenByDescending(a => a.Id).ToListAsync(ct);
        return new(
            [.. oficinas.OrderBy(o => o.Data ?? DateTimeOffset.MaxValue).Select(o => new OficinaResponse(o.Id, o.Titulo, o.Descricao, o.Data, o.Local, o.Vagas, o.Situacao, o.LancarAte, o.LancarAte < relogio.Agora, TemContatos(o),
                [.. o.Inscricoes.OrderBy(i => i.Nome, StringComparer.Create(Regras.PtBr, true)).Select(i => Ver(i, quem.Coordenacao || !(o.LancarAte < relogio.Agora)))]))],
            [.. estudantes.Select(e => new EstudanteResponse(e.Id, e.Nome, e.Turma, e.Bolsista, e.Autorizacao, quem.Coordenacao ? e.NotaAntes : null, quem.Coordenacao ? e.NotaDepois : null, e.Atividades.Count, e.Nome == Regras.DadosApagados))],
            [.. atividades.Select(a => new AtividadeResponse(a.Id, a.Data, a.Descricao, a.Supervisao, [.. a.Estudantes.Select(e => e.Nome).Order()]))]);
    }

    /// <param name="tudo">Depois do prazo de lançamento, a equipe não precisa mais de contato, idade nem responsável.</param>
    private static InscricaoResponse Ver(Inscricao i, bool tudo) => new(i.Id, i.Nome, tudo ? i.Contato : null, tudo ? i.Menor : null, tudo ? i.Responsavel : null, tudo ? i.ContatoResponsavel : null,
        tudo ? i.AutorizacaoEm : null, i.ImagemAutorizada, i.PeloSite, i.ConsentimentoEm, i.Presente, i.Nome == Regras.DadosApagados, i.VersaoAviso);

    private Task<Oficina> OficinaAsync(int id, CancellationToken ct) => db.Oficinas.Include(o => o.Inscricoes).Where(o => o.Id == id && o.Simulado == quem.Simulado).AcharAsync("Oficina não encontrada.", ct);

    public async Task<int> SalvarOficinaAsync(int? id, SalvarOficinaRequest r, CancellationToken ct)
    {
        var titulo = Regras.Texto(r.Titulo, "titulo", "Título", 150);
        var o = id is null ? db.Oficinas.Add(new Oficina { Titulo = titulo, Simulado = quem.Simulado, AvaliacaoCodigo = Regras.NovoCodigo(8) }).Entity : await OficinaAsync(id.Value, ct);
        var situacao = Regras.Escolha(r.Situacao, "situacao", "Situação");
        // Cancelada sem data, a oficina escaparia do prazo que fecha os contatos para a equipe e lembra de apagar.
        var data = r.Data ?? (situacao == SituacaoOficina.Cancelada && o.Inscricoes.Count > 0 ? o.Data ?? relogio.Agora : null);
        if (data is null && situacao is SituacaoOficina.Aberta or SituacaoOficina.Realizada) throw new RegraException("Data e hora: informe quando será a oficina.", campo: "data");
        if (data is { } d) relogio.Perto(d, "data", "Data e hora");
        if (situacao == SituacaoOficina.Realizada)
        {
            if (Relogio.Dia(data!.Value) > relogio.Hoje) throw new RegraException("Uma oficina futura não pode ser marcada como realizada.", campo: "situacao");
            if (!o.Inscricoes.Any(i => i.Presente)) throw new RegraException("Registre a lista de presença antes de marcar a oficina como realizada.", campo: "situacao");
        }
        // Sem isto, mudar a data reabriria o prazo de lançamento. A coordenação ainda corrige uma data errada, e a troca fica no histórico.
        if (id is not null && data != o.Data && o.LancarAte < relogio.Agora)
        {
            if (!quem.Coordenacao) throw new RegraException("O prazo de lançamento desta oficina já terminou. Só a coordenação pode mudar a data.", 403, "data");
            // Quem já viu um resultado descobriria a próxima resposta por comparação. Por isso ele não reabre com a data nova. O que ainda não apareceu, sim.
            if (o.AvaliacaoEncerradaEm is null)
            {
                var vistos = await db.Avaliacoes.Where(a => a.OficinaId == o.Id).GroupBy(a => a.Momento).Where(g => g.Count() >= Anonimato.Minimo).Select(g => g.Key).ToListAsync(ct);
                if (vistos.Count == 2) o.AvaliacaoEncerradaEm = relogio.Agora;
                else if (vistos.Count == 1) o.MomentoEncerrado = vistos[0];
            }
        }
        o.Titulo = titulo;
        o.Descricao = Regras.Opcional(r.Descricao, "descricao", "Descrição", 2000);
        o.Data = data;
        o.Local = Regras.Opcional(r.Local, "local", "Local");
        o.Vagas = Regras.Inteiro(r.Vagas, "vagas", "Vagas");
        o.Situacao = situacao;
        await db.SaveChangesAsync(ct);
        // O título é texto livre e pode ter o nome de alguém. O histórico não se apaga, então guarda só o número.
        db.Auditar(quem, relogio, "salvou oficina", $"oficina {o.Id}");
        return o.Id;
    }

    public async Task SalvarPresencaAsync(int oficinaId, IReadOnlyList<int> presentes, CancellationToken ct)
    {
        var o = await OficinaAsync(oficinaId, ct);
        if (o.Situacao == SituacaoOficina.Cancelada) throw new RegraException("Esta oficina foi cancelada.");
        relogio.ConferirLancamento(o.Data, o.LancarAte);
        if (!o.Inscricoes.Any(i => presentes.Contains(i.Id))) throw new RegraException("Marque pelo menos uma pessoa presente.");
        foreach (var i in o.Inscricoes) i.Presente = presentes.Contains(i.Id);
        // A chamada encerra a oficina, sem um segundo passo. Vale também para quem chama um pouco antes do horário.
        o.Situacao = SituacaoOficina.Realizada;
        db.Auditar(quem, relogio, "registrou presença", $"oficina {o.Id}");
    }

    public async Task ApagarContatosAsync(int oficinaId, CancellationToken ct)
    {
        var o = await OficinaAsync(oficinaId, ct);
        if (o.Situacao != SituacaoOficina.Cancelada && !(o.Data < relogio.Agora)) throw new RegraException("Apague os contatos depois que a oficina terminar.");
        foreach (var i in o.Inscricoes) (i.Contato, i.Responsavel, i.ContatoResponsavel) = (null, null, null);
        db.Auditar(quem, relogio, "apagou contatos de oficina", $"oficina {o.Id}");
    }

    private Task<Inscricao> InscricaoAsync(int id, CancellationToken ct) =>
        db.Oficinas.Where(o => o.Simulado == quem.Simulado).SelectMany(o => o.Inscricoes).Where(i => i.Id == id && i.Nome != Regras.DadosApagados).AcharAsync("Inscrição não encontrada.", ct);

    /// <summary>Desistência, nome falso ou repetido. Quem esteve presente continua na lista, porque conta na meta de pessoas.</summary>
    public async Task RetirarInscricaoAsync(int id, CancellationToken ct)
    {
        var i = await InscricaoAsync(id, ct);
        if (i.Presente) throw new RegraException("Esta pessoa tem presença registrada. Desmarque a presença antes de retirar da lista.", 409);
        db.Inscricoes.Remove(i);
        db.Auditar(quem, relogio, "retirou inscrição", $"inscrição {i.Id}{(i.PeloSite ? ", feita pelo site" : "")}");
    }

    /// <summary>Retirar a autorização de imagem não tem prazo. Autorizar, depois das 72 horas, só a coordenação: a equipe já não vê quem é menor.</summary>
    public async Task MarcarAutorizacoesAsync(int id, AutorizacoesRequest r, CancellationToken ct)
    {
        var i = await InscricaoAsync(id, ct);
        if (!quem.Coordenacao && (await OficinaAsync(i.OficinaId, ct)).LancarAte < relogio.Agora)
        {
            if (r.Imagem && !i.ImagemAutorizada) throw new RegraException("O prazo desta oficina já terminou. Peça à coordenação para registrar uma ficha que chegou depois.", 403);
        }
        else
        {
            if (r.Responsavel && !i.Menor) throw new RegraException("A ficha do responsável vale só para menor de 18 anos.");
            if (r.Imagem && i.Menor && !r.Responsavel) throw new RegraException("Para usar a imagem de menor de 18 anos, marque antes que a ficha assinada pelo responsável chegou.");
            i.AutorizacaoEm = r.Responsavel ? i.AutorizacaoEm ?? relogio.Hoje : null;
        }
        i.ImagemAutorizada = r.Imagem;
        db.Auditar(quem, relogio, "conferiu autorizações da ficha", $"inscrição {i.Id}");
    }

    public async Task CorrigirInscricaoAsync(int id, CorrigirInscricaoRequest r, CancellationToken ct)
    {
        var i = await InscricaoAsync(id, ct);
        var d = DadosDaInscricao.Ler(r.Nome, r.Contato, r.Menor, r.Responsavel, r.ContatoResponsavel, obrigatorio: false, semResponsavel: i.Menor && i.Responsavel is null);
        if (await db.Inscricoes.AnyAsync(x => x.OficinaId == i.OficinaId && x.Id != i.Id && x.ChaveNome == d.Chave, ct)) throw new RegraException("Já existe uma inscrição com este nome nesta oficina.", 409, "nome");
        (i.Nome, i.ChaveNome, i.Contato, i.Menor, i.Responsavel, i.ContatoResponsavel) = (d.Nome, d.Chave, d.Contato, d.Menor, d.Responsavel, d.ContatoResponsavel);
        if (!d.Menor) i.AutorizacaoEm = null;
        else if (i.AutorizacaoEm is null) i.ImagemAutorizada = false;
        db.Auditar(quem, relogio, "corrigiu dados pessoais", $"inscrição {i.Id}");
    }

    /// <summary>
    /// Apaga os dados de quem pediu, em todas as oficinas do mesmo caderno. Onde a pessoa esteve presente fica só a presença, sem nome;
    /// a mesma chave aleatória em todas mantém certa a conta de pessoas distintas.
    /// </summary>
    public async Task ApagarParticipanteAsync(int inscricaoId, CancellationToken ct)
    {
        var pessoa = (await InscricaoAsync(inscricaoId, ct)).ChaveNome;
        var chave = $"apagado:{Regras.NovoCodigo(16)}";
        foreach (var i in await db.Oficinas.Where(o => o.Simulado == quem.Simulado).SelectMany(o => o.Inscricoes).Where(i => i.ChaveNome == pessoa).ToListAsync(ct))
        {
            if (!i.Presente) db.Inscricoes.Remove(i);
            else (i.Nome, i.ChaveNome, i.Contato, i.Menor, i.Responsavel, i.ContatoResponsavel, i.AutorizacaoEm, i.ImagemAutorizada) = (Regras.DadosApagados, chave, null, false, null, null, null, false);
        }
        db.Auditar(quem, relogio, "apagou dados pessoais", "participante de oficina");
    }

    /// <summary>Apaga nome, turma e autorização. As atividades e as notas continuam nas somas, sem dizer de quem são.</summary>
    public async Task ApagarEstudanteAsync(int id, CancellationToken ct)
    {
        var e = await db.Estudantes.Where(x => x.Id == id && x.Simulado == quem.Simulado).AcharAsync("Estudante não encontrado.", ct);
        (e.Nome, e.Turma, e.Autorizacao, e.Bolsista) = (Regras.DadosApagados, null, null, false);
        db.Auditar(quem, relogio, "apagou dados pessoais", $"estudante {e.Id}");
    }

    public async Task<int> SalvarEstudanteAsync(int? id, SalvarEstudanteRequest r, CancellationToken ct)
    {
        var nome = Regras.Texto(r.Nome, "nome", "Nome", 120);
        var e = id is null ? db.Estudantes.Add(new Estudante { Nome = nome, Simulado = quem.Simulado }).Entity : await db.Estudantes.Where(x => x.Id == id && x.Simulado == quem.Simulado).AcharAsync("Estudante não encontrado.", ct);
        if (e.Nome == Regras.DadosApagados && id is not null) throw new RegraException("Os dados desta pessoa foram apagados. Faça um cadastro novo.", 409);
        e.Nome = nome;
        e.Turma = Regras.Opcional(r.Turma, "turma", "Turma", 80);
        e.Bolsista = r.Bolsista;
        e.Autorizacao = Regras.Opcional(r.Autorizacao, "autorizacao", "Autorização", 300);
        e.NotaAntes = Regras.Medida(r.NotaAntes, "notaAntes", "Avaliação antes", 10);
        e.NotaDepois = Regras.Medida(r.NotaDepois, "notaDepois", "Avaliação depois", 10);
        await db.SaveChangesAsync(ct);
        db.Auditar(quem, relogio, "salvou estudante", $"estudante {e.Id}");
        return e.Id;
    }

    public async Task<int> CriarAtividadeAsync(CriarAtividadeRequest r, CancellationToken ct)
    {
        var ids = r.Estudantes ?? [];
        var estudantes = await db.Estudantes.Where(e => ids.Contains(e.Id) && e.Simulado == quem.Simulado).ToListAsync(ct);
        if (estudantes.Count == 0) throw new RegraException("Marque quem participou da atividade.", campo: "estudantes");
        if (estudantes.Find(e => e.Autorizacao is null) is { } sem) throw new RegraException($"{sem.Nome} ainda não tem autorização institucional registrada.", campo: "estudantes");
        var a = new Atividade
        {
            Data = relogio.AteHoje(r.Data, "data", "Data"), Descricao = Regras.Texto(r.Descricao, "descricao", "Atividade", 500),
            Supervisao = Regras.Texto(r.Supervisao, "supervisao", "Supervisão", 120), Estudantes = estudantes,
        };
        db.Atividades.Add(a);
        await db.SaveChangesAsync(ct);
        db.Auditar(quem, relogio, "registrou atividade", $"atividade {a.Id}");
        return a.Id;
    }

    private Task<Atividade> AtividadeAsync(int id, CancellationToken ct) => db.Atividades.Where(x => x.Id == id && x.Estudantes.Any(e => e.Simulado == quem.Simulado)).AcharAsync("Atividade não encontrada.", ct);

    /// <summary>Só os textos, onde pode haver o nome de alguém. O dia e quem participou continuam como foram registrados.</summary>
    public async Task CorrigirAtividadeAsync(int id, CorrigirAtividadeRequest r, CancellationToken ct)
    {
        var a = await AtividadeAsync(id, ct);
        (a.Descricao, a.Supervisao) = (Regras.Texto(r.Descricao, "descricao", "Atividade", 500), Regras.Texto(r.Supervisao, "supervisao", "Supervisão", 120));
        db.Auditar(quem, relogio, "corrigiu atividade", $"atividade {a.Id}");
    }

    public async Task ExcluirAtividadeAsync(int id, CancellationToken ct)
    {
        var a = await AtividadeAsync(id, ct);
        db.Atividades.Remove(a);
        db.Auditar(quem, relogio, "excluiu atividade", $"atividade {a.Id}");
    }

    // ---------- Relatórios ----------

    internal static AprendizagemResponse Aprendizagem(List<Estudante> notas) =>
        notas.Count >= Anonimato.Minimo ? new(notas.Count, notas.Average(e => e.NotaAntes), notas.Average(e => e.NotaDepois)) : new(notas.Count, null, null);

    private static RelatorioResponse Ver(Relatorio r) => new(r.Id, r.De, r.Ate, r.Bolsista, r.Resumo, r.Dificuldades, r.Proximos);

    public async Task<IReadOnlyList<RelatorioResponse>> RelatoriosAsync(CancellationToken ct) =>
        [.. (await db.Relatorios.AsNoTracking().Where(r => r.Simulado == quem.Simulado).OrderByDescending(r => r.Ate).ThenByDescending(r => r.Id).ToListAsync(ct)).Select(Ver)];

    public async Task<int> SalvarRelatorioAsync(int? id, SalvarRelatorioRequest r, CancellationToken ct)
    {
        if (r.De is not { } de) throw new RegraException("Início do período: informe a data.", campo: "de");
        if (r.Ate is not { } ate) throw new RegraException("Fim do período: informe a data.", campo: "ate");
        if (de > ate) throw new RegraException("O início do período precisa vir antes do fim.", campo: "de");
        var x = id is null ? db.Relatorios.Add(new Relatorio { Simulado = quem.Simulado }).Entity : await db.Relatorios.Where(y => y.Id == id && y.Simulado == quem.Simulado).AcharAsync("Relatório não encontrado.", ct);
        (x.De, x.Ate) = (de, ate);
        x.Bolsista = Regras.Opcional(r.Bolsista, "bolsista", "Bolsista", 120);
        x.Resumo = Regras.Opcional(r.Resumo, "resumo", "Resumo", 3000);
        x.Dificuldades = Regras.Opcional(r.Dificuldades, "dificuldades", "Dificuldades", 5000);
        x.Proximos = Regras.Opcional(r.Proximos, "proximos", "Próximos passos", 5000);
        await db.SaveChangesAsync(ct);
        db.Auditar(quem, relogio, "salvou relatório", $"relatório {x.Id}");
        return x.Id;
    }

    public async Task<RelatorioCompletoResponse> RelatorioAsync(int id, CancellationToken ct)
    {
        var r = await db.Relatorios.AsNoTracking().Where(x => x.Id == id && x.Simulado == quem.Simulado).AcharAsync("Relatório não encontrado.", ct);
        var periodo = await indicadores.CalcularAsync(quem.Simulado, ct, r.De, r.Ate);
        var acumulado = await indicadores.CalcularAsync(quem.Simulado, ct, ate: r.Ate);
        var notas = await db.Estudantes.AsNoTracking().Where(e => e.Simulado == quem.Simulado && e.NotaAntes != null && e.NotaDepois != null).ToListAsync(ct);
        return new(Ver(r), quem.Simulado, periodo.Indicadores, acumulado.Indicadores, periodo.Massa, await indicadores.EntregasAsync(ct),
            await rede.LotesDoPeriodoAsync(r.De, r.Ate, ct), await laboratorio.EnsaiosDoPeriodoAsync(r.De, r.Ate, ct),
            Aprendizagem(notas), await avaliacao.PeriodoAsync(r.De, r.Ate, ct), await auditoria.UltimoAsync(ct));
    }
}
