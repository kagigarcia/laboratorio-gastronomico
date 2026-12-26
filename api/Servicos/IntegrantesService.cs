using System.Globalization;
using Microsoft.EntityFrameworkCore;
using RedeSolidaria.Contratos;
using RedeSolidaria.Dados;
using RedeSolidaria.Dominio;

namespace RedeSolidaria.Servicos;

public interface IIntegrantesService
{
    Task<QuemFazResponse> PublicosAsync(CancellationToken ct);
    Task<AnexoArquivo> FotoAsync(int anexoId, CancellationToken ct);
    Task<IReadOnlyList<IntegranteResponse>> ListarAsync(CancellationToken ct);
    Task<int> SalvarAsync(int? id, SalvarIntegranteRequest r, CancellationToken ct);
    Task ExcluirAsync(int id, CancellationToken ct);
}

/// <summary>Página "Quem faz": pessoas do projeto e marcas das instituições. Vale para os dois cadernos.</summary>
public sealed class IntegrantesService(Banco db, Contexto quem, Relogio relogio) : IIntegrantesService
{
    public async Task<QuemFazResponse> PublicosAsync(CancellationToken ct)
    {
        var fotos = await FotosAsync(ct);
        // Quem assina a proposta, que é pública, pode aparecer pelo nome. Foto, texto e link só com autorização, como todo mundo.
        var l = (await db.Integrantes.AsNoTracking().Where(i => i.Publicado && (i.AutorizadoEm != null || i.Proponente)).ToListAsync(ct))
            .Select(i => i.AutorizadoEm is null ? new IntegrantePublicoResponse(i.Nome, i.Papel, i.Funcao, null, null, null)
                : new(i.Nome, i.Papel, i.Funcao, i.Sobre, i.Link, Foto(fotos, i.Id)));
        return new([.. l.OrderBy(i => i.Papel).ThenBy(i => i.Nome, StringComparer.Create(Regras.PtBr, true))],
            await db.Anexos.Where(a => a.Tipo == TipoAnexo.Marca && a.Formato != Regras.Pdf).OrderBy(a => a.Id).Select(a => a.Id).ToListAsync(ct));
    }

    /// <summary>Só saem as marcas e a foto de quem está publicado. O número de outro arquivo responde como inexistente.</summary>
    public async Task<AnexoArquivo> FotoAsync(int anexoId, CancellationToken ct)
    {
        var publicos = await PublicosAsync(ct);
        if (!publicos.Marcas.Contains(anexoId) && publicos.Integrantes.All(i => i.FotoId != anexoId)) throw new RegraException("Foto não encontrada.", 404);
        var a = await db.Anexos.AsNoTracking().Where(x => x.Id == anexoId).AcharAsync("Foto não encontrada.", ct);
        // O nome original do arquivo pode identificar alguém; para o site ele não importa.
        return new("foto", a.Formato, a.Conteudo);
    }

    public async Task<IReadOnlyList<IntegranteResponse>> ListarAsync(CancellationToken ct)
    {
        var fotos = await FotosAsync(ct);
        return [.. (await db.Integrantes.AsNoTracking().ToListAsync(ct)).OrderBy(i => i.Papel).ThenBy(i => i.Nome, StringComparer.Create(Regras.PtBr, true))
            .Select(i => new IntegranteResponse(i.Id, i.Nome, i.Papel, i.Funcao, i.Sobre, i.Link, i.AutorizadoEm, i.AutorizacaoOnde, i.Responsavel, i.Publicado, Foto(fotos, i.Id), i.Proponente))];
    }

    public async Task<int> SalvarAsync(int? id, SalvarIntegranteRequest r, CancellationToken ct)
    {
        var i = id is null ? db.Integrantes.Add(new Integrante { Nome = "" }).Entity : await db.Integrantes.Where(x => x.Id == id).AcharAsync("Pessoa não encontrada.", ct);
        i.Nome = Regras.Texto(r.Nome, "nome", "Nome", 120);
        i.Papel = Regras.Escolha(r.Papel, "papel", "Papel no projeto");
        i.Funcao = Regras.Opcional(r.Funcao, "funcao", "O que faz", 120);
        i.Sobre = Regras.Opcional(r.Sobre, "sobre", "Sobre a pessoa", 400);
        i.Link = Regras.Opcional(r.Link, "link", "Currículo", 300);
        if (i.Link is not null && !(Uri.TryCreate(i.Link, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps))
            throw new RegraException("O link precisa começar com https://.", campo: "link");
        if (r.Publicar && r.AutorizadoEm is null && !i.Proponente) throw new RegraException("Para mostrar no site, a pessoa precisa ter autorizado por escrito. Informe o dia da assinatura.", campo: "autorizadoEm");
        i.AutorizadoEm = r.AutorizadoEm is null ? null : relogio.AteHoje(r.AutorizadoEm, "autorizadoEm", "Data da assinatura");
        i.AutorizacaoOnde = Regras.Opcional(r.AutorizacaoOnde, "autorizacaoOnde", "Onde a folha está guardada", 300);
        if (i.AutorizadoEm is not null && i.AutorizacaoOnde is null) throw new RegraException("Informe onde a folha assinada está guardada.", campo: "autorizacaoOnde");
        i.Responsavel = Regras.Opcional(r.Responsavel, "responsavel", "Responsável que assinou", 120);
        i.Publicado = r.Publicar;
        await db.SaveChangesAsync(ct);
        db.Auditar(quem, relogio, r.Publicar ? "publicou integrante" : "salvou integrante", $"integrante {i.Id}");
        return i.Id;
    }

    public async Task ExcluirAsync(int id, CancellationToken ct)
    {
        db.Integrantes.Remove(await db.Integrantes.Where(x => x.Id == id).AcharAsync("Pessoa não encontrada.", ct));
        await db.ApagarAnexosAsync(TipoAnexo.Integrante, id, ct);
        db.Auditar(quem, relogio, "excluiu integrante", $"integrante {id}");
    }

    /// <summary>A foto enviada por último vale.</summary>
    private Task<Dictionary<string, int>> FotosAsync(CancellationToken ct) => db.Anexos.Where(a => a.Tipo == TipoAnexo.Integrante && a.Formato != Regras.Pdf)
        .GroupBy(a => a.Alvo).Select(g => new { g.Key, Id = g.Max(a => a.Id) }).ToDictionaryAsync(g => g.Key, g => g.Id, ct);

    private static int? Foto(Dictionary<string, int> fotos, int id) => fotos.TryGetValue(id.ToString(CultureInfo.InvariantCulture), out var f) ? f : null;
}
