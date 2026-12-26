using Microsoft.EntityFrameworkCore;
using RedeSolidaria.Contratos;
using RedeSolidaria.Dados;
using RedeSolidaria.Dominio;

namespace RedeSolidaria.Servicos;

public interface IPendenciasService
{
    Task<IReadOnlyList<PendenciaResponse>> ListarAsync(CancellationToken ct);
    Task CriarSugeridasAsync(CancellationToken ct);
    Task<int> SalvarAsync(int? id, SalvarPendenciaRequest r, CancellationToken ct);
    Task ExcluirAsync(int id, CancellationToken ct);
}

/// <summary>O que falta decidir ou providenciar. A equipe acompanha; só a coordenação muda.</summary>
public sealed class PendenciasService(Banco db, Contexto quem, Relogio relogio, IAvisoService aviso) : IPendenciasService
{
    private const int Maximo = 200;

    public async Task<IReadOnlyList<PendenciaResponse>> ListarAsync(CancellationToken ct)
    {
        var arquivos = (await db.Anexos.AsNoTracking().Where(a => a.Tipo == TipoAnexo.Pendencia).Select(a => a.Alvo).ToListAsync(ct)).CountBy(a => a).ToDictionary();
        return [.. (await db.Pendencias.AsNoTracking().ToListAsync(ct)).OrderBy(p => !p.EmAberto).ThenBy(p => p.Prazo ?? DateOnly.MaxValue).ThenByDescending(p => p.Trava).ThenBy(p => p.Id)
            .Select(p => new PendenciaResponse(p.Id, p.Titulo, p.Detalhe, p.QuemDecide, p.Prazo, p.Situacao, p.Decisao, p.Evidencia, p.ResolvidaEm, p.Trava, p.NoAviso, arquivos.GetValueOrDefault($"{p.Id}"), p.Revisao))];
    }

    public async Task CriarSugeridasAsync(CancellationToken ct)
    {
        if (await db.Pendencias.AnyAsync(ct)) throw new RegraException("A lista já tem pendências.", 409);
        db.Pendencias.AddRange(PendenciasIniciais.Criar());
        db.Auditar(quem, relogio, "criou a lista de pendências sugerida");
    }

    public async Task<int> SalvarAsync(int? id, SalvarPendenciaRequest r, CancellationToken ct)
    {
        var titulo = Regras.Texto(r.Titulo, "titulo", "O que falta", 120);
        var p = id is null ? new Pendencia { Titulo = titulo } : await db.Pendencias.Where(x => x.Id == id).AcharAsync("Pendência não encontrada.", ct);
        if (id is null && await db.Pendencias.CountAsync(ct) >= Maximo) throw new RegraException($"A lista já tem {Maximo} pendências. Exclua as que não servem mais.", 409);
        if (id is not null && r.Revisao is { } lida && lida != p.Revisao) throw new RegraException("Outra pessoa mudou esta pendência depois que você abriu. Copie o que escreveu, feche e abra de novo.", 409);
        var antes = NoSite(p);
        (p.Titulo, p.Detalhe, p.QuemDecide) = (titulo, Regras.Opcional(r.Detalhe, "detalhe", "Explicação", 1000), Regras.Opcional(r.QuemDecide, "quemDecide", "Quem decide", 120));
        (p.Prazo, p.Trava, p.NoAviso) = (relogio.Perto(r.Prazo, "prazo", "Prazo"), r.Trava, r.NoAviso);
        p.Situacao = Regras.Escolha(r.Situacao, "situacao", "Como está");
        (p.Decisao, p.Evidencia) = (Regras.Opcional(r.Decisao, "decisao", "O que ficou decidido", 1000), Regras.Opcional(r.Evidencia, "evidencia", "Onde está o documento", 500));
        if (!p.EmAberto && p.Decisao is null)
            throw new RegraException(p.Situacao == SituacaoPendencia.Resolvida ? "Escreva o que ficou decidido." : "Escreva por que não se aplica.", campo: "decisao");
        p.ResolvidaEm = p.EmAberto ? null : relogio.AteHoje(r.ResolvidaEm, "resolvidaEm", "Data da decisão");
        if (id is null) db.Pendencias.Add(p);
        else p.Revisao++;
        if (antes != NoSite(p)) await aviso.TrocarVersaoAsync(ct);
        await db.SaveChangesAsync(ct);
        db.Auditar(quem, relogio, "salvou pendência", $"pendência {p.Id}");
        return p.Id;
    }

    public async Task ExcluirAsync(int id, CancellationToken ct)
    {
        var p = await db.Pendencias.Where(x => x.Id == id).AcharAsync("Pendência não encontrada.", ct);
        if (NoSite(p) is not null) await aviso.TrocarVersaoAsync(ct);
        db.Pendencias.Remove(p);
        await db.ApagarAnexosAsync(TipoAnexo.Pendencia, id, ct);
        db.Auditar(quem, relogio, "excluiu pendência", $"pendência {id}");
    }

    /// <summary>O que o aviso de privacidade mostra desta pendência. Vazio quando ela não está nele.</summary>
    private static DecisaoPublicaResponse? NoSite(Pendencia p) => p is { NoAviso: true, Situacao: SituacaoPendencia.Resolvida, Decisao: { } d } ? new(p.Titulo, d) : null;
}
