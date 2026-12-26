using System.Text;
using Microsoft.EntityFrameworkCore;
using RedeSolidaria.Contratos;
using RedeSolidaria.Dados;
using RedeSolidaria.Dominio;

namespace RedeSolidaria.Servicos;

public interface IAuditoriaService
{
    Task<AuditoriaPaginaResponse> ListarAsync(FiltroAuditoria f, CancellationToken ct);
    Task<byte[]> PlanilhaAsync(FiltroAuditoria f, CancellationToken ct);
    Task<ConferenciaResponse> ConferirAsync(CancellationToken ct);
    Task<SeloResponse?> UltimoAsync(CancellationToken ct);
}

/// <summary>Consulta do histórico. Só lê: os registros são criados junto com cada gravação, em <see cref="Banco.GravarTrilhaAsync"/>.</summary>
public sealed class AuditoriaService(Banco db, Contexto quem, Relogio relogio) : IAuditoriaService
{
    private const int PorPagina = 50;

    public async Task<AuditoriaPaginaResponse> ListarAsync(FiltroAuditoria f, CancellationToken ct)
    {
        var q = Filtrar(f);
        var total = await q.CountAsync(ct);
        var paginas = Math.Max(1, (total + PorPagina - 1) / PorPagina);
        var pagina = Math.Clamp(f.Pagina ?? 1, 1, paginas);
        return new(await LerAsync(q.Skip((pagina - 1) * PorPagina).Take(PorPagina), ct), total, pagina, paginas);
    }

    public async Task<byte[]> PlanilhaAsync(FiltroAuditoria f, CancellationToken ct)
    {
        await db.AuditarAgoraAsync(quem, relogio, "baixou o histórico", null, ct);
        var t = new StringBuilder();
        void Linha(params string?[] c) => t.AppendJoin(';', c.Select(Regras.CelulaCsv)).Append("\r\n");
        Linha("Número", "Data", "Hora", "Quem", "O quê", "Registro", "O que mudou", "Caderno", "Selo");
        foreach (var a in await LerAsync(Filtrar(f), ct))
        {
            var quando = Relogio.Local(a.Quando);
            Linha($"{a.Numero}", quando.ToString("dd/MM/yyyy", Regras.PtBr), quando.ToString("HH:mm:ss", Regras.PtBr), a.Quem ?? SemAcesso(a.Acao), a.Acao, a.Alvo, a.Detalhe, a.Caderno, a.Selo);
        }
        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(t.ToString())];
    }

    /// <summary>De onde veio uma ação sem acesso. As telas usam a mesma regra, em Historico.tsx.</summary>
    private static string SemAcesso(string acao) =>
        acao.StartsWith("gerou senha", StringComparison.Ordinal) ? "No servidor"
        : acao.StartsWith("entrada", StringComparison.Ordinal) || acao.StartsWith("configuração", StringComparison.Ordinal) ? "Sem identificação" : "Pelo site";

    public async Task<SeloResponse?> UltimoAsync(CancellationToken ct) =>
        await db.Auditoria.AsNoTracking().OrderByDescending(a => a.Id).Select(a => new { a.Id, a.Selo }).FirstOrDefaultAsync(ct) is { } u ? new(u.Id, Trilha.Curto(u.Selo)) : null;

    /// <summary>Refaz a conta de todos os selos, em ordem, e confere se o fim do histórico não foi cortado.</summary>
    public async Task<ConferenciaResponse> ConferirAsync(CancellationToken ct)
    {
        // O SQLite lembra o maior número já usado, mesmo depois de uma exclusão. Lido antes: um registro que entre durante a conferência não vira alarme falso.
        var maior = (await db.Database.SqlQueryRaw<int>("SELECT seq AS Value FROM sqlite_sequence WHERE name = 'Auditoria'").ToListAsync(ct)).FirstOrDefault();
        var (registros, semSelo, anterior, selo) = (0, 0, 0, "");
        int? problema = null;
        await foreach (var a in db.Auditoria.AsNoTracking().OrderBy(a => a.Id).AsAsyncEnumerable().WithCancellation(ct))
        {
            registros++;
            if (a.Selo == "" && selo == "") semSelo++;
            else if (a.Selo != Trilha.Selar(a, selo) || a.Id != anterior + 1) problema ??= a.Id;
            (anterior, selo) = (a.Id, a.Selo);
        }
        if (maior > anterior) problema ??= anterior + 1;
        return new(problema is null, registros, problema, semSelo, await UltimoAsync(ct));
    }

    private IQueryable<RegistroAuditoria> Filtrar(FiltroAuditoria f)
    {
        var q = db.Auditoria.AsNoTracking();
        if (f.Quem is { } pessoa) q = pessoa == 0 ? q.Where(a => a.UsuarioId == null) : q.Where(a => a.UsuarioId == pessoa);
        if (f.De is { } de && de.Year > 2000) { var inicio = Inicio(de); q = q.Where(a => a.Quando >= inicio); }
        if (f.Ate is { } ate && ate < relogio.Hoje.AddYears(5)) { var fim = Inicio(ate.AddDays(1)); q = q.Where(a => a.Quando < fim); }
        if (f.Busca?.Trim() is { Length: > 0 } texto)
        {
            var padrao = $"%{texto.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            var numero = int.TryParse(texto, out var n) ? n : 0;
            q = q.Where(a => a.Id == numero || EF.Functions.Like(a.Acao, padrao, "\\") || EF.Functions.Like(a.Alvo!, padrao, "\\") || EF.Functions.Like(a.Detalhe!, padrao, "\\") || EF.Functions.Like(a.Usuario!.Nome, padrao, "\\"));
        }
        return q.OrderByDescending(a => a.Id);
    }

    private DateTimeOffset Inicio(DateOnly dia) => new(dia, TimeOnly.MinValue, relogio.Agora.Offset);

    private static async Task<List<AuditoriaResponse>> LerAsync(IQueryable<RegistroAuditoria> q, CancellationToken ct) =>
        [.. (await q.Select(a => new { a.Id, a.Quando, a.Usuario!.Nome, a.Acao, a.Alvo, a.Detalhe, a.Caderno, a.Selo }).ToListAsync(ct))
            .Select(a => new AuditoriaResponse(a.Id, a.Quando, a.Nome, a.Acao, a.Alvo, a.Detalhe, a.Caderno, Trilha.Curto(a.Selo)))];
}
