using RedeSolidaria.Dominio;

namespace RedeSolidaria.Contratos;

/// <summary>Receita ou dica como aparece no site e no livro.</summary>
public sealed record ReceitaPublicaResponse(
    int Id, TipoReceita Tipo, string Titulo, CategoriaReceita? Categoria, string? Alimento, int? Porcoes, int? Minutos, string? Ingredientes, string Preparo,
    string? Aproveita, string? Alergenicos, string? Guardar, string? Autor, int? FotoId);

/// <summary>Receita ou dica vista pela equipe.</summary>
public sealed record ReceitaResponse(int Id, SituacaoReceita Situacao, bool PeloSite, DateTimeOffset CriadaEm, ReceitaPublicaResponse Conteudo);

/// <summary>Texto de uma receita ou dica. Ingredientes e preparo vão um por linha.</summary>
public record EnviarReceitaRequest
{
    public TipoReceita? Tipo { get; init; }
    public string? Titulo { get; init; }
    public CategoriaReceita? Categoria { get; init; }
    public string? Alimento { get; init; }
    public int? Porcoes { get; init; }
    public int? Minutos { get; init; }
    public string? Ingredientes { get; init; }
    public string? Preparo { get; init; }
    public string? Aproveita { get; init; }
    public string? Alergenicos { get; init; }
    public string? Guardar { get; init; }
    public string? Autor { get; init; }
    /// <summary>Só no envio pelo site: autoriza publicar o texto e o nome informado.</summary>
    public bool Consentimento { get; init; }
}

/// <summary>Receita salva pela equipe.</summary>
public sealed record SalvarReceitaRequest : EnviarReceitaRequest
{
    public bool Publicar { get; init; }
}

/// <summary>Ingrediente de um protótipo, com o peso já limpo.</summary>
public sealed record IngredienteLivroResponse(string Nome, int LiquidoG);

/// <summary>Protótipo publicado, com os ingredientes do ensaio que lhe deu origem.</summary>
public sealed record FichaLivroResponse(
    int Id, string Codigo, string Nome, Familia Familia, int? Porcoes, int? PesoFinalG, IReadOnlyList<IngredienteLivroResponse> Ingredientes, string ModoPreparo,
    string PontosControle, string Alergenicos, string? Armazenamento, string? Limitacoes, UsoPrototipo Uso, int? FotoId);

/// <summary>Livro montado com tudo o que está publicado.</summary>
public sealed record LivroReceitasResponse(
    string Titulo, string Apresentacao, string? Agradecimentos, string? Referencias, bool Liberado, bool Simulado, int Ano,
    IReadOnlyList<ReceitaPublicaResponse> Receitas, IReadOnlyList<FichaLivroResponse> Fichas, IReadOnlyList<ReceitaPublicaResponse> Dicas);

/// <summary>Capa e textos do livro.</summary>
public sealed record SalvarLivroRequest
{
    public string? Titulo { get; init; }
    public string? Apresentacao { get; init; }
    public string? Agradecimentos { get; init; }
    /// <summary>Fontes além das que o livro já cita, uma por linha.</summary>
    public string? Referencias { get; init; }
    public bool Liberado { get; init; }
}
