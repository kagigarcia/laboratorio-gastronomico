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
    Task SalvarContatoAsync(string? contato, CancellationToken ct);
    Task SalvarEntregaAsync(string id, SalvarEntregaRequest r, CancellationToken ct);
    Task<FormacaoResponse> FormacaoAsync(CancellationToken ct);
    Task<int> SalvarOficinaAsync(int? id, SalvarOficinaRequest r, CancellationToken ct);
    Task SalvarPresencaAsync(int oficinaId, IReadOnlyList<int> presentes, CancellationToken ct);
    Task ApagarContatosAsync(int oficinaId, CancellationToken ct);
    Task ApagarParticipanteAsync(int inscricaoId, CancellationToken ct);
    Task ApagarEstudanteAsync(int id, CancellationToken ct);
    Task<int> SalvarEstudanteAsync(int? id, SalvarEstudanteRequest r, CancellationToken ct);
    Task<int> CriarAtividadeAsync(CriarAtividadeRequest r, CancellationToken ct);
    Task ExcluirAtividadeAsync(int id, CancellationToken ct);
    Task<IReadOnlyList<RelatorioResponse>> RelatoriosAsync(CancellationToken ct);
    Task<RelatorioCompletoResponse> RelatorioAsync(int id, CancellationToken ct);
    Task<int> SalvarRelatorioAsync(int? id, SalvarRelatorioRequest r, CancellationToken ct);
}

/// <summary>Painel, entregas, formação e relatórios.</summary>
public sealed class GestaoService(Banco db, Contexto quem, Relogio relogio, IIndicadoresService indicadores, IRedeService rede, ILaboratorioService laboratorio, IAvaliacaoService avaliacao) : IGestaoService
{
    public static PainelPublicoResponse Ver(Publicacao p) => new(p.Mes, p.PublicadaEm, p.MassaG, p.Operacoes, p.Pessoas, p.Oficinas, p.Rodadas, p.Prototipos, p.Estudantes);

    // ---------- Painel ----------

    public async Task<PainelResponse> PainelAsync(CancellationToken ct)
    {
        var entregas = await indicadores.EntregasAsync(ct);
        var c = await indicadores.CalcularAsync(quem.Simulado, ct);
        var mes = Projeto.MesDe(relogio.Hoje);
        var publicacoes = await db.Publicacoes.AsNoTracking().OrderByDescending(p => p.Mes).ToListAsync(ct);
        return new(mes, await TarefasAsync(entregas, mes, ct), c.Indicadores, c.Massa, entregas, Ver(await ResumoAsync(ct)), [.. publicacoes.Select(Ver)]);
    }

    /// <summary>O que fazer agora, do mais urgente para o menos urgente.</summary>
    private async Task<IReadOnlyList<TarefaResponse>> TarefasAsync(IReadOnlyList<EntregaResponse> entregas, int mes, CancellationToken ct)
    {
        List<TarefaResponse> t = [];
        foreach (var o in (await rede.OfertasAsync(ct)).Where(o => o.Situacao == SituacaoOferta.Nova).OrderBy(o => o.RetirarAte))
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
        foreach (var o in (await db.Oficinas.AsNoTracking().Where(o => o.Simulado == quem.Simulado && o.Situacao == SituacaoOficina.Aberta).ToListAsync(ct)).Where(o => o.Data is { } d && Relogio.Dia(d) <= relogio.Hoje))
            t.Add(new(TipoTarefa.Oficina, o.Titulo, "É dia de registrar a presença.", "Fazer chamada", $"/equipe/formacao/{o.Id}", true));
        foreach (var r in await db.Receitas.AsNoTracking().Where(r => r.Simulado == quem.Simulado && r.Situacao == SituacaoReceita.Enviada).OrderBy(r => r.Id).ToListAsync(ct))
            t.Add(new(TipoTarefa.Receita, r.Titulo, r.Tipo == TipoReceita.Receita ? "Receita enviada pelo site, esperando revisão." : "Dica enviada pelo site, esperando revisão.", "Revisar", $"/equipe/receitas/{r.Id}", false));
        foreach (var e in entregas.Where(e => e.Situacao != SituacaoEntrega.Concluida && e.Prazo <= mes + 1))
            t.Add(new(TipoTarefa.Entrega, e.Titulo, e.Prazo < mes ? "O prazo da proposta já passou." : e.Prazo == mes ? "Vence neste mês." : "Vence no mês que vem.", "Ver entrega", $"/equipe/cronograma?abrir={e.Id}", e.Prazo < mes));
        return [.. t.OrderByDescending(x => x.Urgente).ThenBy(x => x.Tipo)];
    }

    private static string Quando(DateTimeOffset d) => Relogio.Local(d).ToString("dd/MM 'às' H'h'mm", Regras.PtBr).Replace("h00", "h");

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
            if (faltam.Count > 0) throw new RegraException($"Antes de operar com doações reais, conclua: {string.Join("; ", faltam)}.");
        }
        await db.GravarAjusteAsync(BancoExtensoes.ChaveModo, novo.ToString(), ct);
        db.Auditar(quem, relogio, novo == Modo.Real ? "iniciou a operação real" : "voltou para a fase de teste");
    }

    public async Task SalvarContatoAsync(string? contato, CancellationToken ct)
    {
        await db.GravarAjusteAsync(BancoExtensoes.ChaveContato, Regras.Texto(contato, "contato", "Contato"), ct);
        db.Auditar(quem, relogio, "alterou o contato do aviso de privacidade");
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
            [.. oficinas.OrderBy(o => o.Data ?? DateTimeOffset.MaxValue).Select(o => new OficinaResponse(o.Id, o.Titulo, o.Descricao, o.Data, o.Local, o.Vagas, o.Situacao,
                [.. o.Inscricoes.OrderBy(i => i.Nome, StringComparer.Create(Regras.PtBr, true)).Select(i => new InscricaoResponse(i.Id, i.Nome, i.Contato, i.Menor, i.Responsavel, i.Presente, i.Nome == Regras.DadosApagados))]))],
            [.. estudantes.Select(e => new EstudanteResponse(e.Id, e.Nome, e.Turma, e.Bolsista, e.Autorizacao, quem.Coordenacao ? e.NotaAntes : null, quem.Coordenacao ? e.NotaDepois : null, e.Atividades.Count, e.Nome == Regras.DadosApagados))],
            [.. atividades.Select(a => new AtividadeResponse(a.Id, a.Data, a.Descricao, a.Supervisao, [.. a.Estudantes.Select(e => e.Nome).Order()]))]);
    }

    private Task<Oficina> OficinaAsync(int id, CancellationToken ct) => db.Oficinas.Include(o => o.Inscricoes).Where(o => o.Id == id).AcharAsync("Oficina não encontrada.", ct);

    public async Task<int> SalvarOficinaAsync(int? id, SalvarOficinaRequest r, CancellationToken ct)
    {
        var titulo = Regras.Texto(r.Titulo, "titulo", "Título", 150);
        var o = id is null ? db.Oficinas.Add(new Oficina { Titulo = titulo, Simulado = quem.Simulado, AvaliacaoCodigo = Regras.NovoCodigo(8) }).Entity : await OficinaAsync(id.Value, ct);
        var situacao = Regras.Escolha(r.Situacao, "situacao", "Situação");
        if (r.Data is null && situacao is SituacaoOficina.Aberta or SituacaoOficina.Realizada) throw new RegraException("Data e hora: informe quando será a oficina.", campo: "data");
        if (situacao == SituacaoOficina.Realizada)
        {
            if (r.Data > relogio.Agora) throw new RegraException("Uma oficina futura não pode ser marcada como realizada.", campo: "situacao");
            if (!o.Inscricoes.Any(i => i.Presente)) throw new RegraException("Registre a lista de presença antes de marcar a oficina como realizada.", campo: "situacao");
        }
        o.Titulo = titulo;
        o.Descricao = Regras.Opcional(r.Descricao, "descricao", "Descrição", 2000);
        o.Data = r.Data;
        o.Local = Regras.Opcional(r.Local, "local", "Local");
        o.Vagas = Regras.Inteiro(r.Vagas, "vagas", "Vagas");
        o.Situacao = situacao;
        db.Auditar(quem, relogio, "salvou oficina", titulo);
        await db.SaveChangesAsync(ct);
        return o.Id;
    }

    public async Task SalvarPresencaAsync(int oficinaId, IReadOnlyList<int> presentes, CancellationToken ct)
    {
        var o = await OficinaAsync(oficinaId, ct);
        if (o.Situacao == SituacaoOficina.Cancelada) throw new RegraException("Esta oficina foi cancelada.");
        if (o.Data is not { } d || Relogio.Dia(d) > relogio.Hoje) throw new RegraException("A lista de presença só abre no dia da oficina.");
        if (!o.Inscricoes.Any(i => presentes.Contains(i.Id))) throw new RegraException("Marque pelo menos uma pessoa presente.");
        foreach (var i in o.Inscricoes) i.Presente = presentes.Contains(i.Id);
        // Chamada feita depois do horário encerra a oficina, sem um segundo passo.
        if (d <= relogio.Agora) o.Situacao = SituacaoOficina.Realizada;
        db.Auditar(quem, relogio, "registrou presença", o.Titulo);
    }

    public async Task ApagarContatosAsync(int oficinaId, CancellationToken ct)
    {
        var o = await OficinaAsync(oficinaId, ct);
        if (o.Situacao is not (SituacaoOficina.Realizada or SituacaoOficina.Cancelada)) throw new RegraException("Apague os contatos depois que a oficina terminar.");
        foreach (var i in o.Inscricoes) i.Contato = null;
        db.Auditar(quem, relogio, "apagou contatos de oficina", o.Titulo);
    }

    /// <summary>
    /// Apaga os dados de quem pediu, em todas as oficinas do mesmo caderno. Onde a pessoa esteve presente fica só a presença, sem nome;
    /// a mesma chave aleatória em todas mantém certa a conta de pessoas distintas.
    /// </summary>
    public async Task ApagarParticipanteAsync(int inscricaoId, CancellationToken ct)
    {
        var oficina = await db.Oficinas.AsNoTracking().Include(o => o.Inscricoes).Where(o => o.Inscricoes.Any(i => i.Id == inscricaoId)).AcharAsync("Inscrição não encontrada.", ct);
        var pessoa = oficina.Inscricoes.Single(i => i.Id == inscricaoId).ChaveNome;
        var chave = $"apagado:{Regras.NovoCodigo(16)}";
        foreach (var i in await db.Oficinas.Where(o => o.Simulado == oficina.Simulado).SelectMany(o => o.Inscricoes).Where(i => i.ChaveNome == pessoa).ToListAsync(ct))
        {
            if (!i.Presente) db.Inscricoes.Remove(i);
            else (i.Nome, i.ChaveNome, i.Contato, i.Menor, i.Responsavel) = (Regras.DadosApagados, chave, null, false, null);
        }
        db.Auditar(quem, relogio, "apagou dados pessoais", "participante de oficina");
    }

    /// <summary>Apaga nome, turma e autorização. As atividades e as notas continuam nas somas, sem dizer de quem são.</summary>
    public async Task ApagarEstudanteAsync(int id, CancellationToken ct)
    {
        var e = await db.Estudantes.Where(x => x.Id == id).AcharAsync("Estudante não encontrado.", ct);
        (e.Nome, e.Turma, e.Autorizacao, e.Bolsista) = (Regras.DadosApagados, null, null, false);
        db.Auditar(quem, relogio, "apagou dados pessoais", $"estudante {e.Id}");
    }

    public async Task<int> SalvarEstudanteAsync(int? id, SalvarEstudanteRequest r, CancellationToken ct)
    {
        var nome = Regras.Texto(r.Nome, "nome", "Nome", 120);
        var e = id is null ? db.Estudantes.Add(new Estudante { Nome = nome, Simulado = quem.Simulado }).Entity : await db.Estudantes.Where(x => x.Id == id).AcharAsync("Estudante não encontrado.", ct);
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
        var estudantes = await db.Estudantes.Where(e => r.Estudantes.Contains(e.Id) && e.Simulado == quem.Simulado).ToListAsync(ct);
        if (estudantes.Count == 0) throw new RegraException("Marque quem participou da atividade.", campo: "estudantes");
        if (estudantes.Find(e => e.Autorizacao is null) is { } sem) throw new RegraException($"{sem.Nome} ainda não tem autorização institucional registrada.", campo: "estudantes");
        var a = new Atividade
        {
            Data = relogio.AteHoje(r.Data, "data", "Data"), Descricao = Regras.Texto(r.Descricao, "descricao", "Atividade", 500),
            Supervisao = Regras.Texto(r.Supervisao, "supervisao", "Supervisão", 120), Estudantes = estudantes,
        };
        db.Atividades.Add(a);
        db.Auditar(quem, relogio, "registrou atividade", a.Descricao);
        await db.SaveChangesAsync(ct);
        return a.Id;
    }

    public async Task ExcluirAtividadeAsync(int id, CancellationToken ct)
    {
        var a = await db.Atividades.Where(x => x.Id == id).AcharAsync("Atividade não encontrada.", ct);
        db.Atividades.Remove(a);
        db.Auditar(quem, relogio, "excluiu atividade", a.Descricao);
    }

    // ---------- Relatórios ----------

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
            new(notas.Count, notas.Average(e => e.NotaAntes), notas.Average(e => e.NotaDepois)), await avaliacao.PeriodoAsync(r.De, r.Ate, ct));
    }
}
