using System.Text;
using Microsoft.EntityFrameworkCore;
using RedeSolidaria.Contratos;
using RedeSolidaria.Dados;
using RedeSolidaria.Dominio;

namespace RedeSolidaria.Servicos;

public interface IRedeService
{
    Task<IReadOnlyList<OfertaResponse>> OfertasAsync(CancellationToken ct);
    Task<CriadoResponse> CadastrarOfertanteDaOfertaAsync(int ofertaId, CancellationToken ct);
    Task<CriadoResponse> ReceberAsync(int ofertaId, ReceberOfertaRequest r, CancellationToken ct);
    Task CorrigirOfertaAsync(int ofertaId, CorrigirOfertaRequest r, CancellationToken ct);
    Task<OfertaRecusadaResponse> RecusarOfertaAsync(int ofertaId, string? motivo, CancellationToken ct);
    Task<LivroResponse> LivroAsync(CancellationToken ct);
    Task<LoteResponse> LoteAsync(int id, CancellationToken ct);
    Task<IReadOnlyList<LoteResponse>> LotesDoPeriodoAsync(DateOnly de, DateOnly ate, CancellationToken ct);
    Task<byte[]> PlanilhaAsync(CancellationToken ct);
    Task<LoteResponse> TriarAsync(int id, TriagemRequest r, CancellationToken ct);
    Task<LoteResponse> ReservarAsync(int id, int? receptorId, CancellationToken ct);
    Task<LoteResponse> LiberarAsync(int id, CancellationToken ct);
    Task<LoteResponse> ConfirmarAsync(int id, ConfirmarRequest r, CancellationToken ct);
    Task<LoteResponse> EncerrarAsync(int id, string? motivo, CancellationToken ct);
    Task<LoteResponse> ReabrirAsync(int id, CancellationToken ct);
    Task<LoteResponse> AnularAsync(int id, string? motivo, CancellationToken ct);
    Task<AreaReceptorResponse> AreaReceptorAsync(CancellationToken ct);
    Task ReceptorReservarAsync(int id, CancellationToken ct);
    Task ReceptorConfirmarAsync(int id, ConfirmarRequest r, CancellationToken ct);
    Task ReceptorCancelarAsync(int id, CancellationToken ct);
    Task<ParceirosResponse> ParceirosAsync(CancellationToken ct);
    Task<CriadoResponse> SalvarOfertanteAsync(int? id, SalvarOfertanteRequest r, CancellationToken ct);
    Task<CriadoResponse> SalvarReceptorAsync(int? id, SalvarReceptorRequest r, CancellationToken ct);
    Task ApagarDadosAsync(int ofertanteId, CancellationToken ct);
    Task ApagarDadosDoReceptorAsync(int receptorId, CancellationToken ct);
}

/// <summary>Ofertas, lotes, receptores e parceiros: o caminho do alimento.</summary>
public sealed class RedeService(Banco db, Contexto quem, Relogio relogio, IIndicadoresService indicadores) : IRedeService
{
    public static string Protocolo(int id) => $"OFT-{id:0000}";

    // ---------- Ofertas ----------

    public async Task<IReadOnlyList<OfertaResponse>> OfertasAsync(CancellationToken ct)
    {
        // O limite vale só para o que já foi tratado: uma enxurrada de ofertas não pode esconder uma que ainda espera resposta.
        var todas = db.Ofertas.AsNoTracking().Include(o => o.Ofertante).Include(o => o.Lotes).Where(o => o.Simulado == quem.Simulado).OrderByDescending(o => o.Id);
        List<Oferta> ofertas = [.. await todas.Where(o => o.Situacao == SituacaoOferta.Nova).ToListAsync(ct), .. await todas.Where(o => o.Situacao != SituacaoOferta.Nova).Take(200).ToListAsync(ct)];
        var conhecidos = (await db.Ofertantes.AsNoTracking().Where(o => o.Ativo && o.Simulado == quem.Simulado && o.Contato != null).ToListAsync(ct))
            .GroupBy(o => Regras.ChaveContato(o.Contato!)).ToDictionary(g => g.Key, g => g.First());
        return [.. ofertas.Select(o =>
        {
            var de = o.Ofertante ?? (o.Contato is null ? null : conhecidos.GetValueOrDefault(Regras.ChaveContato(o.Contato)));
            return new OfertaResponse(o.Id, Protocolo(o.Id), o.Alimento, o.QuantidadeG, o.Condicao, o.RetirarAte, o.RetirarAte < relogio.Agora, o.Local, o.Nome,
                o.Contato, o.Situacao, o.Motivo, o.CriadaEm, de?.Id, de?.Codigo, de?.AnuenciaEm is not null,
                o.Lotes.Count == 0 ? null : string.Join(", ", o.Lotes.OrderBy(l => l.Id).Select(l => l.Codigo)), o.Produtos, o.EmPapel, o.VersaoAviso);
        })];
    }

    public async Task<CriadoResponse> CadastrarOfertanteDaOfertaAsync(int ofertaId, CancellationToken ct)
    {
        var o = await NovaAsync(ofertaId, ct);
        if (o.OfertanteId is not null) throw new RegraException("Esta oferta já tem ofertante.", 409);
        var novo = new Ofertante { Nome = o.Nome, Contato = o.Contato, Local = o.Local, Simulado = o.Simulado };
        db.Ofertantes.Add(novo);
        await db.SaveChangesAsync(ct); // Primeiro o cadastro ganha número; só então a oferta aponta para ele.
        o.Ofertante = novo;
        await db.SaveChangesAsync(ct);
        db.Auditar(quem, relogio, "cadastrou ofertante a partir de oferta", novo.Codigo);
        return new(novo.Id, novo.Codigo);
    }

    public async Task<CriadoResponse> ReceberAsync(int ofertaId, ReceberOfertaRequest r, CancellationToken ct)
    {
        var o = await NovaAsync(ofertaId, ct);
        if (!o.Simulado && await db.ModoAsync(ct) == Modo.Demonstracao)
            throw new RegraException("O sistema está em fase de teste: não é possível receber doações reais.");
        var de = await db.Ofertantes.FirstOrDefaultAsync(x => x.Id == r.OfertanteId && x.Simulado == o.Simulado, ct)
            ?? throw new RegraException("Escolha quem está doando.", campo: "ofertanteId");
        if (!de.Ativo) throw new RegraException("Este ofertante está inativo.", campo: "ofertanteId");
        if (!o.Simulado && de.AnuenciaEm is null) throw new RegraException($"Registre a anuência de {de.Codigo} antes de receber o alimento.", campo: "ofertanteId");
        var em = relogio.AteHoje(r.RecebidoEm, "recebidoEm", "Data do recebimento");
        Lote Novo(string alimento, int g) => new() { Oferta = o, Ofertante = de, Alimento = alimento, Simulado = o.Simulado, Situacao = SituacaoLote.EmTriagem, RecebidoG = g, RecebidoEm = em };
        if (o.Produtos.Count > 0 && r.Itens is not { Count: > 0 }) throw new RegraException("Pese cada produto da caixa separado.", campo: "itens");
        if (r.Itens?.Count > 30) throw new RegraException("São produtos demais para uma caixa.", campo: "itens");
        if (r.Itens?.Any(x => x is null) == true) throw new RegraException("Há um produto da caixa em branco.", campo: "itens");
        // Na caixa, cada produto vira um lote: a triagem e o destino de um não dependem do outro.
        List<Lote> lotes = r.Itens is { Count: > 0 } itens
            ? [.. itens.Select((x, n) => Novo(Regras.Texto(x.Alimento, $"itens.{n}.alimento", "Produto", 80), Regras.Peso(x.RecebidoG, $"itens.{n}.recebidoG", x.Alimento ?? "Produto")))]
            : [Novo(o.Alimento, Regras.Peso(r.RecebidoG, "recebidoG", "Peso recebido"))];
        if (lotes.GroupBy(l => Regras.ChaveNome(l.Alimento)).FirstOrDefault(g => g.Count() > 1) is { } repetido)
            throw new RegraException($"{repetido.First().Alimento} aparece duas vezes. Some os pesos em uma linha só.", campo: "itens");
        foreach (var l in lotes)
        {
            db.Lotes.Add(l);
            await db.SaveChangesAsync(ct); // Um de cada vez, para a numeração seguir a ordem da caixa.
        }
        o.Situacao = SituacaoOferta.Recebida;
        o.Ofertante = de;
        o.ApagarContato(); // O contato passa a existir só no cadastro restrito do ofertante.
        await db.SaveChangesAsync(ct);
        var codigos = string.Join(", ", lotes.Select(l => l.Codigo));
        db.Auditar(quem, relogio, lotes.Count == 1 ? "recebeu lote" : "recebeu caixa", codigos);
        return new(lotes[0].Id, codigos);
    }

    public async Task CorrigirOfertaAsync(int ofertaId, CorrigirOfertaRequest r, CancellationToken ct)
    {
        var o = await NovaAsync(ofertaId, ct);
        var (nome, contato, local) = (Regras.Texto(r.Nome, "nome", "Nome", 120), Regras.Contato(r.Contato), Regras.Texto(r.Local, "local", "Local de retirada"));
        if (o.Ofertante is { } de && de.Nome != Regras.DadosApagados)
        {
            // O cadastro nasceu desta oferta, com o mesmo erro. O que alguém já corrigiu em Parceiros fica como está, e o que foi apagado não volta.
            if (de.Nome == o.Nome) de.Nome = nome;
            if (de.Contato == o.Contato) de.Contato = contato;
            if (de.Local == o.Local) de.Local = local;
        }
        (o.Nome, o.Contato, o.Local) = (nome, contato, local);
        db.Auditar(quem, relogio, "corrigiu dados da oferta", Protocolo(o.Id));
    }

    public async Task<OfertaRecusadaResponse> RecusarOfertaAsync(int ofertaId, string? motivo, CancellationToken ct)
    {
        var o = await NovaAsync(ofertaId, ct);
        o.Motivo = Regras.Texto(motivo, "motivo", "Motivo", 300);
        o.Situacao = SituacaoOferta.Recusada;
        o.ApagarContato();
        db.ApagouDados = true;
        db.Auditar(quem, relogio, "recusou oferta", Protocolo(o.Id));
        if (o.Ofertante is not { } de) return new(false);
        // Cadastro criado só para esta oferta perde a finalidade junto com ela.
        if (de.AnuenciaEm is not null || await db.Lotes.AnyAsync(l => l.OfertanteId == de.Id, ct) || await db.Ofertas.AnyAsync(x => x.OfertanteId == de.Id && x.Id != o.Id && x.Situacao == SituacaoOferta.Nova, ct)) return new(true);
        foreach (var x in await db.Ofertas.Where(x => x.OfertanteId == de.Id).ToListAsync(ct)) (x.Ofertante, x.OfertanteId) = (null, null);
        await db.ApagarAnexosAsync(TipoAnexo.Ofertante, de.Id, ct);
        db.Ofertantes.Remove(de);
        db.Auditar(quem, relogio, "apagou dados pessoais", de.Codigo);
        return new(false);
    }

    private async Task<Oferta> NovaAsync(int id, CancellationToken ct)
    {
        var o = await db.Ofertas.Include(x => x.Ofertante).Where(x => x.Id == id && x.Simulado == quem.Simulado).AcharAsync("Oferta não encontrada.", ct);
        return o.Situacao == SituacaoOferta.Nova ? o : throw new RegraException("Esta oferta já foi tratada.", 409);
    }

    // ---------- Livro de lotes ----------

    private IQueryable<Lote> Lotes => db.Lotes.Include(l => l.Ofertante).Include(l => l.Receptor).Include(l => l.TriadoPor).Include(l => l.Usos).ThenInclude(u => u.Ensaio);

    public async Task<LivroResponse> LivroAsync(CancellationToken ct)
    {
        var lotes = await Lotes.AsNoTracking().Where(l => l.Simulado == quem.Simulado).OrderByDescending(l => l.Id).ToListAsync(ct);
        var receptores = await db.Receptores.AsNoTracking().Where(r => r.Ativo && r.Simulado == quem.Simulado).ToListAsync(ct);
        return new([.. lotes.Select(Ver)], (await indicadores.CalcularAsync(quem.Simulado, ct)).Massa,
            [.. receptores.Where(r => r.Apto).Select(r => new OpcaoResponse(r.Id, r.Codigo))]);
    }

    public async Task<LoteResponse> LoteAsync(int id, CancellationToken ct) => Ver(await AcharLoteAsync(id, ct));

    public async Task<IReadOnlyList<LoteResponse>> LotesDoPeriodoAsync(DateOnly de, DateOnly ate, CancellationToken ct) =>
        [.. (await Lotes.AsNoTracking().Where(l => l.Simulado == quem.Simulado && l.RecebidoEm >= de && l.RecebidoEm <= ate).OrderBy(l => l.Id).ToListAsync(ct)).Select(Ver)];

    private Task<Lote> AcharLoteAsync(int id, CancellationToken ct) => Lotes.Where(l => l.Id == id && l.Simulado == quem.Simulado).AcharAsync("Lote não encontrado.", ct);

    private LoteResponse Ver(Lote l)
    {
        var rotulo = l.Situacao switch
        {
            SituacaoLote.Anulado => "Anulado",
            _ when l.UsadoG > 0 => l.SaldoG <= 0 ? "Uso comprovado" : l.Situacao == SituacaoLote.SemDestino ? "Uso parcial, encerrado" : "Uso parcial",
            SituacaoLote.EmTriagem => "Em triagem",
            SituacaoLote.Recusado => "Recusado",
            SituacaoLote.Disponivel => "Aguardando receptor",
            SituacaoLote.Reservado => "Aguardando retirada",
            SituacaoLote.Confirmado => "Entrega confirmada",
            SituacaoLote.EmEnsaio => "Aguardando ensaio",
            _ => "Sem destino comprovado",
        };
        return new(l.Id, l.Codigo, l.Alimento, l.Ofertante!.Codigo, l.RecebidoEm, l.RecebidoG, l.Criterios, l.AprovadoG, l.RecusadoG, l.MotivoRecusa,
            l.DestinoRecusa, l.Destino, l.PontoRetirada, l.RetirarAte, Vencido(l), l.Situacao, rotulo, l.Receptor?.Codigo, l.EntregueG, l.Divergencia,
            l.Comprovante, l.ConfirmadoEm, l.Observacao, l.TriadoPor?.Nome, l.TriadoEm, l.UsadoG, l.Usos.Sum(u => u.BrutoG - u.LiquidoG), l.SaldoG, l.ContadoG,
            [.. l.Usos.Select(u => u.Ensaio!.Codigo).Distinct()]);
    }

    private bool Vencido(Lote l) => l.Situacao is SituacaoLote.Disponivel or SituacaoLote.Reservado && l.RetirarAte < relogio.Agora;

    public async Task<byte[]> PlanilhaAsync(CancellationToken ct)
    {
        static string N(int? g) => g is { } v ? (v / 1000m).ToString("0.###", Regras.PtBr) : "";
        var t = new StringBuilder();
        void Linha(params string?[] c) => t.AppendJoin(';', c.Select(Regras.CelulaCsv)).Append("\r\n");
        Linha("Lote", "Data", "Ofertante", "Alimento", "Recebido (kg)", "Aprovado (kg)", "Recusado (kg)", "Motivo da recusa", "Destino", "Receptor",
            "Entregue ou usado (kg)", "Perda de preparo (kg)", "Conta na meta (kg)", "Situação", "Responsável", "Comprovante", "Divergência");
        foreach (var l in await LotesDoPeriodoAsync(DateOnly.MinValue, DateOnly.MaxValue, ct))
            Linha(l.Codigo, l.RecebidoEm.ToString("dd/MM/yyyy", Regras.PtBr), l.OfertanteCodigo, l.Alimento, N(l.RecebidoG), N(l.AprovadoG), N(l.RecusadoG),
                l.MotivoRecusa, l.Destino switch { Destino.Doacao => "Doação in natura", Destino.Pedagogico => "Uso na cozinha", _ => "" }, l.ReceptorCodigo,
                l.Destino == Destino.Pedagogico ? N(l.UsadoG) : N(l.EntregueG), N(l.PerdaG), N(l.ContadoG), l.Rotulo, l.TriadoPor,
                l.Comprovante ?? string.Join(", ", l.Ensaios), l.Divergencia);
        await db.AuditarAgoraAsync(quem, relogio, "baixou a planilha de lotes", null, ct);
        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(t.ToString())];
    }

    public async Task<LoteResponse> TriarAsync(int id, TriagemRequest r, CancellationToken ct)
    {
        var l = await AcharLoteAsync(id, ct);
        if (l.Situacao != SituacaoLote.EmTriagem) throw new RegraException("Este lote já passou pela triagem.", 409);
        var aprovado = Regras.Peso(r.AprovadoG, "aprovadoG", "Peso aprovado", zero: true);
        var recusado = Regras.Peso(r.RecusadoG ?? 0, "recusadoG", "Peso recusado", zero: true);
        var motivo = Regras.Opcional(r.MotivoRecusa, "motivoRecusa", "Motivo da recusa", 300);
        HashSet<string> marcados = [.. r.Criterios ?? []];
        Regras.ValidarTriagem(l.RecebidoG, marcados, aprovado, recusado, motivo, r.Destino);
        l.Criterios = [.. Projeto.Criterios.Select(c => c.Id).Where(marcados.Contains)];
        (l.AprovadoG, l.RecusadoG) = (aprovado, recusado);
        (l.MotivoRecusa, l.DestinoRecusa) = recusado > 0 ? (motivo, Regras.Opcional(r.DestinoRecusa, "destinoRecusa", "Destino do que foi recusado", 100)) : (null, null);
        l.Destino = aprovado > 0 ? r.Destino : null;
        if (l.Destino == Destino.Doacao)
        {
            l.PontoRetirada = Regras.Texto(r.PontoRetirada, "pontoRetirada", "Ponto de retirada");
            l.RetirarAte = relogio.Futuro(r.RetirarAte, "retirarAte", "Retirar até");
        }
        l.Situacao = l.Destino switch { null => SituacaoLote.Recusado, Destino.Doacao => SituacaoLote.Disponivel, _ => SituacaoLote.EmEnsaio };
        (l.TriadoPorId, l.TriadoEm) = (quem.UsuarioId, relogio.Agora);
        return await SalvarLoteAsync(l, "registrou triagem", ct);
    }

    public async Task<LoteResponse> ReservarAsync(int id, int? receptorId, CancellationToken ct)
    {
        var l = await AcharLoteAsync(id, ct);
        var r = await db.Receptores.FirstOrDefaultAsync(x => x.Id == receptorId && x.Simulado == quem.Simulado, ct) ?? throw new RegraException("Escolha a instituição receptora.", campo: "receptorId");
        return await ReservarAsync(l, r, ct);
    }

    private async Task<LoteResponse> ReservarAsync(Lote l, Receptor r, CancellationToken ct)
    {
        if (l.Situacao != SituacaoLote.Disponivel) throw new RegraException("Este lote não está mais disponível.", 409);
        if (Vencido(l)) throw new RegraException("O prazo de retirada deste lote já passou.", 409);
        if (!r.Apto) throw new RegraException("Para receber doações, a instituição precisa de anuência e responsável técnico cadastrados (Lei nº 15.224/2025, art. 14).", 403);
        if (r.Simulado != l.Simulado) throw new RegraException("Lote e instituição precisam ser do mesmo caderno.");
        (l.Situacao, l.Receptor) = (SituacaoLote.Reservado, r);
        return await SalvarLoteAsync(l, $"reservou para {r.Codigo}", ct);
    }

    public async Task<LoteResponse> LiberarAsync(int id, CancellationToken ct) => await LiberarAsync(await AcharLoteAsync(id, ct), ct);

    private async Task<LoteResponse> LiberarAsync(Lote l, CancellationToken ct)
    {
        if (l.Situacao != SituacaoLote.Reservado) throw new RegraException("Este lote não está reservado.", 409);
        (l.Situacao, l.Receptor, l.ReceptorId) = (SituacaoLote.Disponivel, null, null);
        return await SalvarLoteAsync(l, "cancelou reserva", ct);
    }

    public async Task<LoteResponse> ConfirmarAsync(int id, ConfirmarRequest r, CancellationToken ct) =>
        await ConfirmarAsync(await AcharLoteAsync(id, ct), r, Regras.Texto(r.Comprovante, "comprovante", "Comprovante assinado pelo receptor", 500), ct);

    private async Task<LoteResponse> ConfirmarAsync(Lote l, ConfirmarRequest r, string comprovante, CancellationToken ct)
    {
        if (l.Situacao == SituacaoLote.Confirmado) throw new RegraException("O recebimento deste lote já foi confirmado. O peso conta uma única vez.", 409);
        if (l.Situacao != SituacaoLote.Reservado) throw new RegraException("Só é possível confirmar um lote reservado.", 409);
        var entregue = Regras.Peso(r.RecebidoG, "recebidoG", "Peso recebido");
        var aprovado = l.AprovadoG!.Value;
        if (entregue > aprovado)
            throw new RegraException($"O peso recebido não pode passar do aprovado na triagem ({Regras.Kg(aprovado)}). Confira a balança ou avise a equipe.", campo: "recebidoG");
        var divergencia = Regras.Opcional(r.Divergencia, "divergencia", "Motivo da diferença", 300);
        if (entregue != aprovado && divergencia is null)
            throw new RegraException($"O aprovado foi {Regras.Kg(aprovado)}. Explique a diferença de peso.", campo: "divergencia");
        l.Situacao = SituacaoLote.Confirmado;
        (l.EntregueG, l.Divergencia, l.Comprovante, l.ConfirmadoEm) = (entregue, entregue != aprovado ? divergencia : null, comprovante, relogio.Agora);
        return await SalvarLoteAsync(l, "confirmou recebimento", ct);
    }

    public async Task<LoteResponse> EncerrarAsync(int id, string? motivo, CancellationToken ct)
    {
        var l = await AcharLoteAsync(id, ct);
        if (l.Situacao is not (SituacaoLote.Disponivel or SituacaoLote.Reservado or SituacaoLote.EmEnsaio)) throw new RegraException("Este lote não pode ser encerrado agora.", 409);
        l.Observacao = Regras.Texto(motivo, "motivo", "Motivo", 300);
        (l.Situacao, l.Receptor, l.ReceptorId) = (SituacaoLote.SemDestino, null, null);
        return await SalvarLoteAsync(l, "encerrou lote sem destino comprovado", ct);
    }

    public async Task<LoteResponse> ReabrirAsync(int id, CancellationToken ct)
    {
        var l = await AcharLoteAsync(id, ct);
        if (l.Situacao is not (SituacaoLote.Disponivel or SituacaoLote.EmEnsaio or SituacaoLote.Recusado or SituacaoLote.SemDestino))
            throw new RegraException("A triagem deste lote não pode ser refeita agora.", 409);
        ExigirSemUso(l);
        l.Situacao = SituacaoLote.EmTriagem;
        l.Criterios = [];
        (l.AprovadoG, l.RecusadoG, l.MotivoRecusa, l.DestinoRecusa, l.Destino) = (null, null, null, null, null);
        (l.PontoRetirada, l.RetirarAte, l.Observacao, l.TriadoPor, l.TriadoPorId, l.TriadoEm) = (null, null, null, null, null, null);
        return await SalvarLoteAsync(l, "reabriu a triagem", ct);
    }

    public async Task<LoteResponse> AnularAsync(int id, string? motivo, CancellationToken ct)
    {
        var l = await AcharLoteAsync(id, ct);
        if (l.Situacao == SituacaoLote.Anulado) throw new RegraException("Este lote já está anulado.", 409);
        ExigirSemUso(l);
        l.Observacao = Regras.Texto(motivo, "motivo", "Motivo", 300);
        l.Situacao = SituacaoLote.Anulado;
        return await SalvarLoteAsync(l, "anulou lote", ct);
    }

    private static void ExigirSemUso(Lote l)
    {
        if (l.UsadoG > 0) throw new RegraException("Este lote já foi usado em ensaio. Corrija a ficha de ensaio primeiro.", 409);
    }

    private async Task<LoteResponse> SalvarLoteAsync(Lote l, string acao, CancellationToken ct)
    {
        db.Auditar(quem, relogio, acao, l.Codigo);
        await db.SaveChangesAsync(ct);
        if (l.TriadoPorId is not null && l.TriadoPor is null) await db.Entry(l).Reference(x => x.TriadoPor).LoadAsync(ct);
        return Ver(l);
    }

    // ---------- Área da instituição receptora ----------

    private Task<Receptor> MeuAsync(CancellationToken ct) => db.Receptores.Where(r => r.Id == quem.ReceptorId).AcharAsync("Instituição não encontrada.", ct);

    /// <summary>A instituição não escolhe caderno: só existe para ela o lote que reservou.</summary>
    private Task<Lote> MeuLoteAsync(int id, CancellationToken ct) => Lotes.Where(l => l.Id == id && l.ReceptorId != null && l.ReceptorId == quem.ReceptorId).AcharAsync("Lote não encontrado.", ct);

    public async Task<AreaReceptorResponse> AreaReceptorAsync(CancellationToken ct)
    {
        var r = await MeuAsync(ct);
        var meus = await db.Lotes.AsNoTracking().Where(l => l.ReceptorId == r.Id).ToListAsync(ct);
        var livres = r.Apto
            ? await db.Lotes.AsNoTracking().Where(l => l.Situacao == SituacaoLote.Disponivel && l.Simulado == r.Simulado && l.RetirarAte >= relogio.Agora).OrderBy(l => l.RetirarAte).ToListAsync(ct)
            : [];
        var recebidos = meus.Where(l => l.Situacao == SituacaoLote.Confirmado).OrderByDescending(l => l.ConfirmadoEm).ToList();
        LoteReceptorResponse V(Lote l) => new(l.Id, l.Codigo, l.Alimento, l.AprovadoG ?? 0, l.RetirarAte, Vencido(l), l.PontoRetirada, l.Situacao, l.EntregueG, l.ConfirmadoEm);
        return new(r.Nome, r.Apto, [.. livres.Select(V)], [.. meus.Where(l => l.Situacao == SituacaoLote.Reservado).OrderBy(l => l.RetirarAte).Select(V)],
            [.. recebidos.Select(V)], recebidos.Sum(l => l.EntregueG ?? 0));
    }

    public async Task ReceptorReservarAsync(int id, CancellationToken ct)
    {
        var r = await MeuAsync(ct);
        // Um lote de outro caderno não existe para esta instituição.
        await ReservarAsync(await Lotes.Where(l => l.Id == id && l.Simulado == r.Simulado).AcharAsync("Lote não encontrado.", ct), r, ct);
    }

    public async Task ReceptorConfirmarAsync(int id, ConfirmarRequest r, CancellationToken ct)
    {
        var l = await MeuLoteAsync(id, ct);
        await ConfirmarAsync(l, r, $"Confirmação eletrônica de {l.Receptor!.Codigo} em {relogio.Agora.ToString("dd/MM/yyyy HH:mm", Regras.PtBr)}", ct);
    }

    public async Task ReceptorCancelarAsync(int id, CancellationToken ct) => await LiberarAsync(await MeuLoteAsync(id, ct), ct);

    // ---------- Parceiros ----------
    // Nome e contato só para a coordenação; a equipe trabalha com os códigos.

    public async Task<ParceirosResponse> ParceirosAsync(CancellationToken ct)
    {
        T? So<T>(T? v) => quem.Coordenacao ? v : default;
        var lotes = await db.Lotes.Where(l => l.Situacao != SituacaoLote.Anulado).GroupBy(l => l.OfertanteId).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.N, ct);
        var ofertantes = await db.Ofertantes.AsNoTracking().Where(o => o.Simulado == quem.Simulado).OrderBy(o => o.Id).ToListAsync(ct);
        var receptores = await db.Receptores.AsNoTracking().Where(r => r.Simulado == quem.Simulado).OrderBy(r => r.Id).ToListAsync(ct);
        var acessos = await db.Usuarios.Where(u => u.Ativo && u.ReceptorId != null).GroupBy(u => u.ReceptorId!.Value).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.N, ct);
        var reservados = await db.Lotes.Where(l => l.Situacao == SituacaoLote.Reservado && l.ReceptorId != null).GroupBy(l => l.ReceptorId!.Value).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.N, ct);
        return new(
            [.. ofertantes.Select(o => new OfertanteResponse(o.Id, o.Codigo, o.Tipo, o.AnuenciaEm, o.Ativo, lotes.GetValueOrDefault(o.Id), So(o.Nome), So(o.Contato), So(o.Local), So(o.AnuenciaEvidencia)))],
            [.. receptores.Select(r => new ReceptorResponse(r.Id, r.Codigo, r.Capacidade, r.AnuenciaEm, r.Apto, r.Ativo, So(r.Nome), So(r.Contato), So(r.RtNome), So(r.RtRegistro), So(r.AnuenciaEvidencia), acessos.GetValueOrDefault(r.Id), reservados.GetValueOrDefault(r.Id)))]);
    }

    private (DateOnly?, string?) Anuencia(DateOnly? em, string? evidencia)
    {
        var onde = Regras.Opcional(evidencia, "anuenciaEvidencia", "Termo de anuência", 500);
        if (em is null) return (null, onde);
        relogio.AteHoje(em, "anuenciaEm", "Data da anuência");
        return onde is null ? throw new RegraException("Informe onde o termo de anuência está guardado.", campo: "anuenciaEvidencia") : (em, onde);
    }

    public async Task<CriadoResponse> SalvarOfertanteAsync(int? id, SalvarOfertanteRequest r, CancellationToken ct)
    {
        var o = id is null ? db.Ofertantes.Add(new Ofertante { Simulado = quem.Simulado }).Entity
            : await db.Ofertantes.Where(x => x.Id == id && x.Simulado == quem.Simulado).AcharAsync("Ofertante não encontrado.", ct);
        o.Nome = Regras.Texto(r.Nome, "nome", "Nome", 120);
        o.Contato = string.IsNullOrWhiteSpace(r.Contato) ? null : Regras.Contato(r.Contato);
        o.Tipo = Regras.Opcional(r.Tipo, "tipo", "Tipo", 60);
        o.Local = Regras.Opcional(r.Local, "local", "Local");
        (o.AnuenciaEm, o.AnuenciaEvidencia) = Anuencia(r.AnuenciaEm, r.AnuenciaEvidencia);
        o.Ativo = r.Ativo;
        await db.SaveChangesAsync(ct);
        db.Auditar(quem, relogio, "salvou ofertante", o.Codigo);
        return new(o.Id, o.Codigo);
    }

    public async Task<CriadoResponse> SalvarReceptorAsync(int? id, SalvarReceptorRequest r, CancellationToken ct)
    {
        var nome = Regras.Texto(r.Nome, "nome", "Nome da instituição", 120);
        var x = id is null ? db.Receptores.Add(new Receptor { Nome = nome, Simulado = quem.Simulado }).Entity
            : await db.Receptores.Where(y => y.Id == id && y.Simulado == quem.Simulado).AcharAsync("Instituição não encontrada.", ct);
        x.Nome = nome;
        x.Contato = string.IsNullOrWhiteSpace(r.Contato) ? null : Regras.Contato(r.Contato);
        x.Capacidade = Regras.Opcional(r.Capacidade, "capacidade", "Capacidade");
        x.RtNome = Regras.Opcional(r.RtNome, "rtNome", "Responsável técnico", 120);
        x.RtRegistro = Regras.Opcional(r.RtRegistro, "rtRegistro", "Registro profissional", 60);
        (x.AnuenciaEm, x.AnuenciaEvidencia) = Anuencia(r.AnuenciaEm, r.AnuenciaEvidencia);
        x.Ativo = r.Ativo;
        await db.SaveChangesAsync(ct);
        db.Auditar(quem, relogio, "salvou receptor", x.Codigo);
        // Parceria encerrada: ninguém da instituição continua entrando. Um lote já reservado a equipe confirma com o termo assinado.
        if (!x.Ativo)
            foreach (var u in await db.Usuarios.Where(u => u.ReceptorId == x.Id && u.Ativo).ToListAsync(ct))
            {
                (u.Ativo, u.Selo) = (false, AcessoService.NovoSelo());
                db.Auditar(quem, relogio, "desativou acesso", $"acesso {u.Id}, de {x.Codigo}");
            }
        return new(x.Id, x.Codigo);
    }

    /// <summary>Apaga as pessoas do cadastro: contato e responsável técnico. O nome da instituição e os pesos entregues continuam.</summary>
    public async Task ApagarDadosDoReceptorAsync(int receptorId, CancellationToken ct)
    {
        var x = await db.Receptores.Where(y => y.Id == receptorId && y.Simulado == quem.Simulado).AcharAsync("Instituição não encontrada.", ct);
        if (x.Ativo) throw new RegraException("Desligue a instituição antes de apagar os dados das pessoas dela.", 409);
        (x.Contato, x.RtNome, x.RtRegistro, x.AnuenciaEvidencia) = (null, null, null, null);
        await db.ApagarAnexosAsync(TipoAnexo.Receptor, x.Id, ct);
        db.Auditar(quem, relogio, "apagou dados pessoais", x.Codigo);
    }

    /// <summary>Revogação do consentimento (LGPD, art. 8º): apaga quem é, mantém os pesos já registrados.</summary>
    public async Task ApagarDadosAsync(int ofertanteId, CancellationToken ct)
    {
        var o = await db.Ofertantes.Where(x => x.Id == ofertanteId && x.Simulado == quem.Simulado).AcharAsync("Ofertante não encontrado.", ct);
        (o.Nome, o.Contato, o.Local, o.AnuenciaEvidencia, o.Ativo) = (Regras.DadosApagados, null, null, null, false);
        await db.ApagarAnexosAsync(TipoAnexo.Ofertante, o.Id, ct);
        foreach (var x in await db.Ofertas.Where(x => x.OfertanteId == o.Id).ToListAsync(ct)) x.ApagarContato();
        db.Auditar(quem, relogio, "apagou dados pessoais", o.Codigo);
    }
}
