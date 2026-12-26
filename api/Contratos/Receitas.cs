using RedeSolidaria.Dominio;

namespace RedeSolidaria.Contratos;

/// <summary>Receita ou dica como aparece no site e no livro.</summary>
public sealed record ReceitaPublicaResponse(
    int Id, TipoReceita Tipo, string Titulo, CategoriaReceita? Categoria, string? Alimento, int? Porcoes, int? Minutos, string? Ingredientes, string Preparo,
    string? Aproveita, string? Alergenicos, string? Guardar, string? Autor, int? FotoId);

/// <summary>Receita ou dica vista pela equipe.</summary>
/// <param name="AutorizadoEm">Quando a pessoa autorizou publicar o nome que aparece na receita.</param>
public sealed record ReceitaResponse(int Id, SituacaoReceita Situacao, bool PeloSite, DateTimeOffset CriadaEm, DateTimeOffset? AutorizadoEm, ReceitaPublicaResponse Conteudo, string? VersaoAviso);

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
    /// <summary>Versão do aviso de privacidade que estava na tela. Se ele mudou, o envio volta para a pessoa ler de novo.</summary>
    public string? VersaoAviso { get; init; }
}

/// <summary>Receita salva pela equipe.</summary>
public sealed record SalvarReceitaRequest : EnviarReceitaRequest
{
    public bool Publicar { get; init; }
    /// <summary>A pessoa autorizou por escrito publicar o nome, ou o nome é da turma ou da equipe.</summary>
    public bool Autorizado { get; init; }
}

/// <summary>Ingrediente de um protótipo, com o peso já limpo.</summary>
public sealed record IngredienteLivroResponse(string Nome, int LiquidoG);

/// <summary>Protótipo publicado, com os ingredientes do ensaio que lhe deu origem.</summary>
public sealed record FichaLivroResponse(
    int Id, string Codigo, string Nome, Familia Familia, int? Porcoes, int? PesoFinalG, IReadOnlyList<IngredienteLivroResponse> Ingredientes, string ModoPreparo,
    string PontosControle, string Alergenicos, string? Armazenamento, string? Limitacoes, UsoPrototipo Uso, int? FotoId);

/// <summary>O que não deu certo em um ensaio, por quê e o que mudar.</summary>
public sealed record LicaoLivroResponse(int Id, string Nome, Familia Familia, string Licao, string? Ajustes);

/// <summary>Licença aberta escolhida para o livro.</summary>
public sealed record LicencaResponse(LicencaLivro Id, string Nome, string Texto, string Link);

/// <summary>Livro montado com tudo o que está publicado.</summary>
public sealed record LivroReceitasResponse(
    string Titulo, string Apresentacao, string? Agradecimentos, string? Referencias, bool Liberado, bool Simulado, int Ano,
    IReadOnlyList<ReceitaPublicaResponse> Receitas, IReadOnlyList<FichaLivroResponse> Fichas, IReadOnlyList<ReceitaPublicaResponse> Dicas,
    IReadOnlyList<LicaoLivroResponse> Licoes, LicencaResponse? Licenca);

/// <summary>Capa e textos do livro.</summary>
public sealed record SalvarLivroRequest
{
    public string? Titulo { get; init; }
    public string? Apresentacao { get; init; }
    public string? Agradecimentos { get; init; }
    /// <summary>Sem licença, valem todos os direitos reservados.</summary>
    public LicencaLivro? Licenca { get; init; }
    /// <summary>Fontes além das que o livro já cita, uma por linha.</summary>
    public string? Referencias { get; init; }
    public bool Liberado { get; init; }
}
