using RedeSolidaria.Dominio;

namespace RedeSolidaria.Contratos;

/// <summary>De onde veio uma informação do roteiro.</summary>
public sealed record FonteResponse(string Nome, string? Link);

/// <summary>Parada do roteiro como aparece no site.</summary>
public sealed record ParadaPublicaResponse(
    int Id, string Ingrediente, string Regiao, string OndeProduz, string NaCozinha, Familia Familia, string Tecnica, string Cultura,
    IReadOnlyList<FonteResponse> Fontes, int? FotoId, string? CreditoFoto);

/// <summary>Parada vista pela equipe, com o que ainda falta conferir.</summary>
public sealed record ParadaResponse(int Id, int Ordem, bool Publicada, string? Pendencia, string? Fontes, string? CreditoFoto, ParadaPublicaResponse Conteudo);

/// <summary>Texto de uma parada.</summary>
public sealed record SalvarParadaRequest
{
    public string? Ingrediente { get; init; }
    public string? Regiao { get; init; }
    public string? OndeProduz { get; init; }
    public string? NaCozinha { get; init; }
    public Familia? Familia { get; init; }
    public string? Tecnica { get; init; }
    public string? Cultura { get; init; }
    /// <summary>Uma fonte por linha: nome | https://endereço.</summary>
    public string? Fontes { get; init; }
    public string? CreditoFoto { get; init; }
    public string? Pendencia { get; init; }
    public bool Publicar { get; init; }
}

/// <summary>Ordem das paradas, da primeira para a última.</summary>
public sealed record OrdenarParadasRequest(IReadOnlyList<int>? Ids);
