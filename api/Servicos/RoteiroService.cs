using System.Globalization;
using Microsoft.EntityFrameworkCore;
using RedeSolidaria.Contratos;
using RedeSolidaria.Dados;
using RedeSolidaria.Dominio;

namespace RedeSolidaria.Servicos;

public interface IRoteiroService
{
    Task<IReadOnlyList<ParadaPublicaResponse>> PublicasAsync(CancellationToken ct);
    Task<AnexoArquivo> FotoAsync(int anexoId, CancellationToken ct);
    Task<IReadOnlyList<ParadaResponse>> ListarAsync(CancellationToken ct);
    Task CriarModeloAsync(CancellationToken ct);
    Task<int> SalvarAsync(int? id, SalvarParadaRequest r, CancellationToken ct);
    Task OrdenarAsync(IReadOnlyList<int> ids, CancellationToken ct);
    Task ExcluirAsync(int id, CancellationToken ct);
}

/// <summary>Roteiro gastronômico-cultural capixaba. Material para estudar, sem prometer visita nem serviço turístico.</summary>
public sealed class RoteiroService(Banco db, Contexto quem, Relogio relogio) : IRoteiroService
{
    private const int Maximo = 12;

    public async Task<IReadOnlyList<ParadaPublicaResponse>> PublicasAsync(CancellationToken ct)
    {
        var fotos = await FotosAsync(ct);
        return [.. (await db.Paradas.AsNoTracking().Where(p => p.Publicada).OrderBy(p => p.Ordem).ThenBy(p => p.Id).ToListAsync(ct)).Select(p => Ver(p, fotos))];
    }

    /// <summary>Só sai a foto escolhida de uma parada publicada e com crédito escrito.</summary>
    public async Task<AnexoArquivo> FotoAsync(int anexoId, CancellationToken ct)
    {
        if ((await PublicasAsync(ct)).All(p => p.FotoId != anexoId)) throw new RegraException("Foto não encontrada.", 404);
        var a = await db.Anexos.AsNoTracking().Where(x => x.Id == anexoId).AcharAsync("Foto não encontrada.", ct);
        return new("roteiro", a.Formato, a.Conteudo);
    }

    public async Task<IReadOnlyList<ParadaResponse>> ListarAsync(CancellationToken ct)
    {
        var fotos = await FotosAsync(ct);
        return [.. (await db.Paradas.AsNoTracking().OrderBy(p => p.Ordem).ThenBy(p => p.Id).ToListAsync(ct))
            .Select(p => new ParadaResponse(p.Id, p.Ordem, p.Publicada, p.Pendencia, p.Fontes, p.CreditoFoto, Ver(p, fotos)))];
    }

    public async Task CriarModeloAsync(CancellationToken ct)
    {
        if (await db.Paradas.AnyAsync(ct)) throw new RegraException("O roteiro já tem paradas.", 409);
        db.Paradas.AddRange(Modelo(publicar: false));
        db.Auditar(quem, relogio, "criou as paradas de partida do roteiro");
    }

    /// <summary>Paradas de partida. As que têm pendência nunca saem publicadas.</summary>
    public static IEnumerable<Parada> Modelo(bool publicar) => RoteiroInicial.Paradas.Select((p, i) => new Parada
    {
        Ordem = i + 1, Ingrediente = p.Ingrediente, Regiao = p.Regiao, OndeProduz = p.OndeProduz, NaCozinha = p.NaCozinha, Familia = p.Familia, Tecnica = p.Tecnica, Cultura = p.Cultura,
        Fontes = p.Fontes, Pendencia = p.Pendencia, Publicada = publicar && p.Pendencia is null,
    });

    public async Task<int> SalvarAsync(int? id, SalvarParadaRequest r, CancellationToken ct)
    {
        Parada p;
        if (id is null)
        {
            if (await db.Paradas.CountAsync(ct) >= Maximo) throw new RegraException($"O roteiro cabe em {Maximo} paradas. Exclua uma para incluir outra.", 409);
            p = new() { Ingrediente = "", Regiao = "", OndeProduz = "", NaCozinha = "", Tecnica = "", Cultura = "", Ordem = (await db.Paradas.MaxAsync(x => (int?)x.Ordem, ct) ?? 0) + 1 };
            db.Paradas.Add(p);
        }
        else p = await db.Paradas.Where(x => x.Id == id).AcharAsync("Parada não encontrada.", ct);
        p.Ingrediente = Regras.Texto(r.Ingrediente, "ingrediente", "Ingrediente", 60);
        p.Regiao = Regras.Texto(r.Regiao, "regiao", "Lugar", 120);
        p.OndeProduz = Regras.Texto(r.OndeProduz, "ondeProduz", "De onde vem", 900);
        p.NaCozinha = Regras.Texto(r.NaCozinha, "naCozinha", "Na panela", 900);
        p.Familia = Regras.Escolha(r.Familia, "familia", "Técnica");
        p.Tecnica = Regras.Texto(r.Tecnica, "tecnica", "No laboratório", 900);
        p.Cultura = Regras.Texto(r.Cultura, "cultura", "A história", 1500);
        p.Fontes = Regras.Opcional(r.Fontes, "fontes", "Fontes", 3000);
        p.CreditoFoto = Regras.Opcional(r.CreditoFoto, "creditoFoto", "Crédito da foto");
        p.Pendencia = Regras.Opcional(r.Pendencia, "pendencia", "O que falta conferir", 500);
        var fontes = Fontes(p.Fontes);
        if (fontes.Any(f => f.Link is null && f.Nome.Contains("://", StringComparison.Ordinal)))
            throw new RegraException("Escreva cada fonte assim: nome | https://endereço.", campo: "fontes");
        if (r.Publicar)
        {
            if (p.Pendencia is not null) throw new RegraException("Ainda há algo para conferir. Resolva e apague a anotação antes de publicar.", campo: "pendencia");
            if (fontes.Count == 0) throw new RegraException("Para publicar, diga de onde veio a informação.", campo: "fontes");
        }
        p.Publicada = r.Publicar;
        await db.SaveChangesAsync(ct);
        db.Auditar(quem, relogio, r.Publicar ? "publicou parada do roteiro" : "salvou parada do roteiro", p.Ingrediente);
        return p.Id;
    }

    public async Task OrdenarAsync(IReadOnlyList<int> ids, CancellationToken ct)
    {
        var l = await db.Paradas.ToListAsync(ct);
        if (ids.Count != l.Count || l.Any(p => !ids.Contains(p.Id))) throw new RegraException("A lista mudou enquanto você arrumava. Abra a página de novo.", 409);
        foreach (var p in l) p.Ordem = ids.Index().First(x => x.Item == p.Id).Index + 1;
        db.Auditar(quem, relogio, "mudou a ordem do roteiro");
    }

    public async Task ExcluirAsync(int id, CancellationToken ct)
    {
        var p = await db.Paradas.Where(x => x.Id == id).AcharAsync("Parada não encontrada.", ct);
        db.Paradas.Remove(p);
        await db.ApagarAnexosAsync(TipoAnexo.Parada, id, ct);
        db.Auditar(quem, relogio, "excluiu parada do roteiro", p.Ingrediente);
    }

    private static ParadaPublicaResponse Ver(Parada p, Dictionary<string, int> fotos) => new(p.Id, p.Ingrediente, p.Regiao, p.OndeProduz, p.NaCozinha, p.Familia, p.Tecnica, p.Cultura, Fontes(p.Fontes),
        p.CreditoFoto is not null && fotos.TryGetValue(p.Id.ToString(CultureInfo.InvariantCulture), out var f) ? f : null, p.CreditoFoto);

    /// <summary>"Nome | https://endereço" em cada linha. Só vira link o endereço da internet.</summary>
    private static List<FonteResponse> Fontes(string? texto) => [.. (texto ?? "").Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(l =>
    {
        var corte = l.LastIndexOf('|');
        var link = (corte < 0 ? l : l[(corte + 1)..]).Trim();
        var valido = Uri.TryCreate(link, UriKind.Absolute, out var u) && (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp);
        if (!valido) return new FonteResponse(l, null);
        var nome = corte > 0 ? l[..corte].Trim() : "";
        return new FonteResponse(nome.Length > 0 ? nome : u!.Host, link);
    })];

    /// <summary>A foto enviada por último vale.</summary>
    private Task<Dictionary<string, int>> FotosAsync(CancellationToken ct) => db.Anexos.Where(a => a.Tipo == TipoAnexo.Parada && a.Formato != Regras.Pdf)
        .GroupBy(a => a.Alvo).Select(g => new { g.Key, Id = g.Max(a => a.Id) }).ToDictionaryAsync(g => g.Key, g => g.Id, ct);
}
