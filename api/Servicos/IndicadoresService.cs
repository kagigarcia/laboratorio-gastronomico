using Microsoft.EntityFrameworkCore;
using RedeSolidaria.Contratos;
using RedeSolidaria.Dados;
using RedeSolidaria.Dominio;

namespace RedeSolidaria.Servicos;

public sealed record Calculo(IReadOnlyList<IndicadorResponse> Indicadores, MassaResponse Massa, IReadOnlyList<MarcoResponse> Marcos)
{
    public int Realizado(string id) => (int)Indicadores.First(i => i.Id == id).Realizado;
}

public interface IIndicadoresService
{
    Task<Calculo> CalcularAsync(bool simulado, CancellationToken ct, DateOnly? de = null, DateOnly? ate = null);
    /// <summary>Caminho até a meta de quilos no caderno oficial, contado só até o dia informado.</summary>
    Task<IReadOnlyList<MarcoResponse>> MarcosAsync(DateOnly ate, CancellationToken ct);
    Task<IReadOnlyList<EntregaResponse>> EntregasAsync(CancellationToken ct);
}

/// <summary>
/// Calcula os 16 indicadores da proposta. Regra dos 100 kg: só conta peso apto com destino humano comprovado, uma vez por lote.
/// Doação conta o peso confirmado pelo receptor; uso na cozinha conta o peso líquido das fichas de ensaio.
/// Compra, recusa, perda de preparo e lote sem destino nunca entram.
/// </summary>
public sealed class IndicadoresService(Banco db) : IIndicadoresService
{
    public async Task<Calculo> CalcularAsync(bool simulado, CancellationToken ct, DateOnly? de = null, DateOnly? ate = null)
    {
        var inicio = de ?? DateOnly.MinValue;
        var fim = ate ?? DateOnly.MaxValue;
        bool No(DateOnly? d) => d >= inicio && d <= fim;
        bool NoInstante(DateTimeOffset? d) => d is { } v && No(Relogio.Dia(v));

        var lotes = await db.Lotes.AsNoTracking().Where(l => l.Simulado == simulado && l.Situacao != SituacaoLote.Anulado)
            .Include(l => l.Usos).ThenInclude(u => u.Ensaio).ToListAsync(ct);
        var entregues = lotes.Where(l => l.Situacao == SituacaoLote.Confirmado && NoInstante(l.ConfirmadoEm)).ToList();
        var doado = entregues.Sum(l => l.EntregueG ?? 0);
        var usos = lotes.SelectMany(l => l.Usos).Where(u => No(u.Ensaio!.Data)).ToList();
        var pedagogico = usos.Sum(u => u.LiquidoG);
        var triados = lotes.Where(l => NoInstante(l.TriadoEm)).ToList();
        var massa = new MassaResponse(doado + pedagogico, doado, pedagogico, usos.Sum(u => u.BrutoG - u.LiquidoG), triados.Count,
            triados.Sum(l => l.RecebidoG), triados.Sum(l => l.AprovadoG ?? 0), triados.Sum(l => l.RecusadoG ?? 0));

        // Quem já doou ou já recebeu continua na conta quando a parceria termina ou a pessoa pede para apagar os dados.
        var ofertantes = (await db.Ofertantes.AsNoTracking().Where(o => o.Simulado == simulado).ToListAsync(ct))
            .Where(o => (o.Ativo || lotes.Exists(l => l.OfertanteId == o.Id)) && No(o.AnuenciaEm)).Select(o => o.AnuenciaEm!.Value).ToList();
        var receptores = (await db.Receptores.AsNoTracking().Where(r => r.Simulado == simulado).ToListAsync(ct))
            .Where(r => (r.Apto || lotes.Exists(l => l.ReceptorId == r.Id && l.Situacao == SituacaoLote.Confirmado)) && No(r.AnuenciaEm)).Select(r => r.AnuenciaEm!.Value).ToList();
        var rodadas = await db.Ensaios.Where(e => e.Simulado == simulado && e.Data >= inicio && e.Data <= fim).Select(e => e.Data).ToListAsync(ct);
        var prototipos = await db.Prototipos.AsNoTracking().Where(p => p.Ensaio!.Simulado == simulado && p.CriadoEm >= inicio && p.CriadoEm <= fim).ToListAsync(ct);
        var fichas = prototipos.Count(p => p.FichaCompleta);
        var procedimentos = prototipos.Count(p => p.Procedimento is not null);
        var publicacoes = (await db.Publicacoes.AsNoTracking().Select(p => p.PublicadaEm).ToListAsync(ct)).Where(p => NoInstante(p)).Select(Relogio.Dia).ToList();
        var atividades = await db.Estudantes.Where(e => e.Simulado == simulado).SelectMany(e => e.Atividades, (e, a) => new { e.Id, a.Data }).Where(x => x.Data >= inicio && x.Data <= fim).ToListAsync(ct);
        var estudantes = atividades.GroupBy(a => a.Id).Select(g => g.Min(a => a.Data)).ToList();
        var oficinas = (await db.Oficinas.AsNoTracking().Include(o => o.Inscricoes)
            .Where(o => o.Simulado == simulado && o.Situacao == SituacaoOficina.Realizada).ToListAsync(ct)).Where(o => NoInstante(o.Data)).ToList();
        var pessoas = oficinas.SelectMany(o => o.Inscricoes.Where(i => i.Presente).Select(i => (i.ChaveNome, Dia: Relogio.Dia(o.Data!.Value)))).GroupBy(p => p.ChaveNome).Select(g => g.Min(p => p.Dia)).ToList();
        var operacoes = triados.GroupBy(l => l.OfertaId).Select(g => Relogio.Dia(g.Min(l => l.TriadoEm!.Value))).ToList(); // Uma caixa com vários produtos é uma operação só.

        var concluidas = (await db.Entregas.AsNoTracking().Where(e => e.Situacao == SituacaoEntrega.Concluida).ToListAsync(ct))
            .Where(e => No(e.ConcluidaEm)).ToDictionary(e => e.Id, e => e.ConcluidaEm!.Value);
        int Feito(string id) => concluidas.ContainsKey(id) ? 1 : 0;
        static int Proposta(string id) => Projeto.Ajustaveis[id].Proposta;

        List<IndicadorResponse> lista =
        [
            new("piloto", 1, "Piloto digital gratuito testado e documentado", 1, Feito("piloto_digital"), null, 5, null, "Guia de uso e registros de teste"),
            new("anuencias", 1, "Ofertante e receptor com anuência e condições verificadas", 2, Math.Min(1, ofertantes.Count) + Math.Min(1, receptores.Count), null, 3,
                $"Quem doa: {ofertantes.Count}. Quem recebe: {receptores.Count}", "Termos de anuência"),
            new("operacoes", 1, "Operações reais de triagem ou encaminhamento", Proposta("operacoes"), operacoes.Count, null, 10, null, "Livro de lotes"),
            new("massa", 1, "Hortifrúti apto aproveitado, sem dupla contagem", Proposta("massa"), massa.TotalG / 1000d, "kg", 10, null, "Pesagens e comprovantes"),
            new("rodadas", 2, "Rodadas experimentais registradas", Proposta("rodadas"), rodadas.Count, null, 8, null, "Fichas de ensaio e fotos"),
            new("prototipos", 2, "Protótipos selecionados e descritos", Proposta("prototipos"), prototipos.Count, null, 8, null, "Relatório de testes"),
            new("fichas", 2, "Fichas técnicas e procedimentos", 10, Math.Min(5, fichas) + Math.Min(5, procedimentos), null, 8,
                $"Fichas: {fichas}. Procedimentos: {procedimentos}", "Fichas e procedimentos"),
            new("viabilidade", 2, "Relatório de viabilidade e riscos", 1, Feito("relatorio_viabilidade"), null, 8, null, "Relatório"),
            new("ebook", 3, "E-book gratuito com QR Code", 1, Feito("ebook"), null, 11, null, "Link e QR Code"),
            new("roteiro", 3, "Roteiro gastronômico-cultural educativo", 1, Feito("roteiro"), null, 10, null, "Roteiro com fontes"),
            new("mostra", 3, "Mostra institucional dos resultados", 1, Feito("mostra"), null, 11, null, "Programação e fotos autorizadas"),
            new("atualizacoes", 3, "Atualizações agregadas dos indicadores", 3, publicacoes.Count, null, 12, null, "Versões do painel"),
            new("estudantes", 4, "Estudantes em atividades supervisionadas", Proposta("estudantes"), estudantes.Count, null, 11, null, "Registro de atividades"),
            new("oficinas", 4, "Oficinas práticas e gratuitas", Proposta("oficinas"), oficinas.Count, null, 11, null, "Listas de presença"),
            new("pessoas", 4, "Pessoas distintas capacitadas", Proposta("pessoas"), pessoas.Count, null, 11, null, "Listas de presença"),
            new("avaliacao", 4, "Avaliação de aprendizagem e relatório final", 2, Feito("avaliacao") + Feito("relatorio_final"), null, 12, null, "Questionários e relatório"),
        ];
        var alvos = await db.AlvosAsync(ct);
        List<(DateOnly Dia, int G)> pesagens = [.. entregues.Select(l => (Relogio.Dia(l.ConfirmadoEm!.Value), l.EntregueG ?? 0)), .. usos.Select(u => (u.Ensaio!.Data, u.LiquidoG))];
        // Um dia por unidade contada. Fichas e procedimentos ficam de fora: o sistema não guarda o dia em que cada um ficou completo.
        var dias = new Dictionary<string, List<DateOnly>>
        {
            ["anuencias"] = [.. ofertantes.Order().Take(1), .. receptores.Order().Take(1)], ["operacoes"] = operacoes, ["rodadas"] = rodadas, ["prototipos"] = [.. prototipos.Select(p => p.CriadoEm)],
            ["atualizacoes"] = publicacoes, ["estudantes"] = estudantes, ["oficinas"] = [.. oficinas.Select(o => Relogio.Dia(o.Data!.Value))], ["pessoas"] = pessoas,
        };
        foreach (var (id, partes) in new[] { ("piloto", new[] { "piloto_digital" }), ("viabilidade", ["relatorio_viabilidade"]), ("ebook", ["ebook"]), ("roteiro", ["roteiro"]), ("mostra", ["mostra"]), ("avaliacao", ["avaliacao", "relatorio_final"]) })
            dias[id] = [.. partes.Where(concluidas.ContainsKey).Select(p => concluidas[p])];
        DateOnly? Quando(string id, int quantos) => de is not null ? null // Um recorte do meio do projeto não sabe quando a soma total chegou lá.
            : id == "massa" ? DiaDe(pesagens, quantos * 1000) : DiaDe(dias.GetValueOrDefault(id, []).Select(d => (d, 1)), quantos);
        return new([.. lista.Select(i => i with
        {
            BatidaEm = Quando(i.Id, (int)i.Previsto), Alvo = alvos.TryGetValue(i.Id, out var a) ? a : null, AlvoEm = alvos.TryGetValue(i.Id, out var b) ? Quando(i.Id, b) : null,
        })], massa, Marcos(alvos, pesagens));
    }

    public async Task<IReadOnlyList<MarcoResponse>> MarcosAsync(DateOnly ate, CancellationToken ct)
    {
        var entregues = await db.Lotes.Where(l => !l.Simulado && l.Situacao == SituacaoLote.Confirmado && l.ConfirmadoEm != null).Select(l => new { Em = l.ConfirmadoEm!.Value, G = l.EntregueG ?? 0 }).ToListAsync(ct);
        var usos = await db.Ingredientes.Where(u => u.LoteId != null && !u.Lote!.Simulado && u.Lote.Situacao != SituacaoLote.Anulado).Select(u => new { u.Ensaio!.Data, u.LiquidoG }).ToListAsync(ct);
        List<(DateOnly Dia, int G)> pesagens = [.. entregues.Select(l => (Relogio.Dia(l.Em), l.G)), .. usos.Select(u => (u.Data, u.LiquidoG))];
        return Marcos(await db.AlvosAsync(ct), pesagens.Where(p => p.Dia <= ate));
    }

    private static IReadOnlyList<MarcoResponse> Marcos(Dictionary<string, int> alvos, IEnumerable<(DateOnly Dia, int G)> pesagens)
    {
        var todas = pesagens.ToList();
        return [.. Projeto.Marcos(alvos.GetValueOrDefault("massa", Projeto.MetaKg)).Select(kg => new MarcoResponse(kg, DiaDe(todas, kg * 1000)))];
    }

    /// <summary>Primeiro dia em que a soma chega à meta.</summary>
    private static DateOnly? DiaDe(IEnumerable<(DateOnly Dia, int Valor)> eventos, int meta)
    {
        var soma = 0L;
        foreach (var e in eventos.OrderBy(e => e.Dia)) if ((soma += e.Valor) >= meta) return e.Dia;
        return null;
    }

    public async Task<IReadOnlyList<EntregaResponse>> EntregasAsync(CancellationToken ct)
    {
        var salvas = await db.Entregas.AsNoTracking().ToDictionaryAsync(e => e.Id, ct);
        var anexos = await db.Anexos.Where(a => a.Tipo == TipoAnexo.Entrega).GroupBy(a => a.Alvo).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.N, ct);
        return [.. Projeto.Entregas.Select(e =>
        {
            var s = salvas.GetValueOrDefault(e.Id);
            return new EntregaResponse(e.Id, e.Titulo, e.Prazo, e.Libera, e.Publica, s?.Situacao ?? SituacaoEntrega.Pendente, s?.Evidencia, s?.Observacao, s?.ConcluidaEm, anexos.GetValueOrDefault(e.Id), e.Dica);
        })];
    }
}
