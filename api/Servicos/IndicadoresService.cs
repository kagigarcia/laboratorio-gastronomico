using Microsoft.EntityFrameworkCore;
using RedeSolidaria.Contratos;
using RedeSolidaria.Dados;
using RedeSolidaria.Dominio;

namespace RedeSolidaria.Servicos;

public sealed record Calculo(IReadOnlyList<IndicadorResponse> Indicadores, MassaResponse Massa)
{
    public int Realizado(string id) => (int)Indicadores.First(i => i.Id == id).Realizado;
}

public interface IIndicadoresService
{
    Task<Calculo> CalcularAsync(bool simulado, CancellationToken ct, DateOnly? de = null, DateOnly? ate = null);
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
        var doado = lotes.Where(l => l.Situacao == SituacaoLote.Confirmado && NoInstante(l.ConfirmadoEm)).Sum(l => l.EntregueG ?? 0);
        var usos = lotes.SelectMany(l => l.Usos).Where(u => No(u.Ensaio!.Data)).ToList();
        var pedagogico = usos.Sum(u => u.LiquidoG);
        var triados = lotes.Where(l => NoInstante(l.TriadoEm)).ToList();
        var massa = new MassaResponse(doado + pedagogico, doado, pedagogico, usos.Sum(u => u.BrutoG - u.LiquidoG), triados.Count,
            triados.Sum(l => l.RecebidoG), triados.Sum(l => l.AprovadoG ?? 0), triados.Sum(l => l.RecusadoG ?? 0));

        var ofertantes = (await db.Ofertantes.AsNoTracking().Where(o => o.Ativo && o.Simulado == simulado).ToListAsync(ct)).Count(o => No(o.AnuenciaEm));
        var receptores = (await db.Receptores.AsNoTracking().Where(r => r.Simulado == simulado).ToListAsync(ct)).Count(r => r.Apto && No(r.AnuenciaEm));
        var rodadas = await db.Ensaios.CountAsync(e => e.Simulado == simulado && e.Data >= inicio && e.Data <= fim, ct);
        var prototipos = await db.Prototipos.AsNoTracking().Where(p => p.Ensaio!.Simulado == simulado && p.CriadoEm >= inicio && p.CriadoEm <= fim).ToListAsync(ct);
        var fichas = prototipos.Count(p => p.FichaCompleta);
        var procedimentos = prototipos.Count(p => p.Procedimento is not null);
        var publicacoes = (await db.Publicacoes.AsNoTracking().Select(p => p.PublicadaEm).ToListAsync(ct)).Count(p => NoInstante(p));
        var estudantes = await db.Estudantes.CountAsync(e => e.Simulado == simulado && e.Atividades.Any(a => a.Data >= inicio && a.Data <= fim), ct);
        var oficinas = (await db.Oficinas.AsNoTracking().Include(o => o.Inscricoes)
            .Where(o => o.Simulado == simulado && o.Situacao == SituacaoOficina.Realizada).ToListAsync(ct)).Where(o => NoInstante(o.Data)).ToList();
        var pessoas = oficinas.SelectMany(o => o.Inscricoes).Where(i => i.Presente).Select(i => i.ChaveNome).Distinct().Count();

        var concluidas = (await db.Entregas.AsNoTracking().Where(e => e.Situacao == SituacaoEntrega.Concluida).ToListAsync(ct))
            .Where(e => No(e.ConcluidaEm)).Select(e => e.Id).ToHashSet();
        int Feito(string id) => concluidas.Contains(id) ? 1 : 0;

        List<IndicadorResponse> lista =
        [
            new("piloto", 1, "Piloto digital gratuito testado e documentado", 1, Feito("piloto_digital"), null, 5, null, "Guia de uso e registros de teste"),
            new("anuencias", 1, "Ofertante e receptor com anuência e condições verificadas", 2, Math.Min(1, ofertantes) + Math.Min(1, receptores), null, 3,
                $"Quem doa: {ofertantes}. Quem recebe: {receptores}", "Termos de anuência"),
            new("operacoes", 1, "Operações reais de triagem ou encaminhamento", Projeto.MetaOperacoes,
                triados.Select(l => l.OfertaId).Distinct().Count(), null, 10, null, // Uma caixa com vários produtos é uma operação só.
                "Livro de lotes"),
            new("massa", 1, "Hortifrúti apto aproveitado, sem dupla contagem", Projeto.MetaKg, massa.TotalG / 1000d, "kg", 10, null, "Pesagens e comprovantes"),
            new("rodadas", 2, "Rodadas experimentais registradas", 10, rodadas, null, 8, null, "Fichas de ensaio e fotos"),
            new("prototipos", 2, "Protótipos selecionados e descritos", 5, prototipos.Count, null, 8, null, "Relatório de testes"),
            new("fichas", 2, "Fichas técnicas e procedimentos", 10, Math.Min(5, fichas) + Math.Min(5, procedimentos), null, 8,
                $"Fichas: {fichas}. Procedimentos: {procedimentos}", "Fichas e procedimentos"),
            new("viabilidade", 2, "Relatório de viabilidade e riscos", 1, Feito("relatorio_viabilidade"), null, 8, null, "Relatório"),
            new("ebook", 3, "E-book gratuito com QR Code", 1, Feito("ebook"), null, 11, null, "Link e QR Code"),
            new("roteiro", 3, "Roteiro gastronômico-cultural educativo", 1, Feito("roteiro"), null, 10, null, "Roteiro com fontes"),
            new("mostra", 3, "Mostra institucional dos resultados", 1, Feito("mostra"), null, 11, null, "Programação e fotos autorizadas"),
            new("atualizacoes", 3, "Atualizações agregadas dos indicadores", 3, publicacoes, null, 12, null, "Versões do painel"),
            new("estudantes", 4, "Estudantes em atividades supervisionadas", 6, estudantes, null, 11, null, "Registro de atividades"),
            new("oficinas", 4, "Oficinas práticas e gratuitas", 2, oficinas.Count, null, 11, null, "Listas de presença"),
            new("pessoas", 4, "Pessoas distintas capacitadas", Projeto.MetaPessoas, pessoas, null, 11, null, "Listas de presença"),
            new("avaliacao", 4, "Avaliação de aprendizagem e relatório final", 2, Feito("avaliacao") + Feito("relatorio_final"), null, 12, null, "Questionários e relatório"),
        ];
        return new(lista, massa);
    }

    public async Task<IReadOnlyList<EntregaResponse>> EntregasAsync(CancellationToken ct)
    {
        var salvas = await db.Entregas.AsNoTracking().ToDictionaryAsync(e => e.Id, ct);
        var anexos = await db.Anexos.Where(a => a.Tipo == TipoAnexo.Entrega).GroupBy(a => a.Alvo).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.N, ct);
        return [.. Projeto.Entregas.Select(e =>
        {
            var s = salvas.GetValueOrDefault(e.Id);
            return new EntregaResponse(e.Id, e.Titulo, e.Prazo, e.Libera, e.Publica, s?.Situacao ?? SituacaoEntrega.Pendente, s?.Evidencia, s?.Observacao, s?.ConcluidaEm, anexos.GetValueOrDefault(e.Id));
        })];
    }
}
