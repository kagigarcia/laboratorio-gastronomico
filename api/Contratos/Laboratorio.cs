using RedeSolidaria.Dominio;

namespace RedeSolidaria.Contratos;

/// <summary>Ingrediente com fator de correção (bruto ÷ líquido) e índice de cocção (pronto ÷ líquido).</summary>
public sealed record IngredienteResponse(int? LoteId, string? LoteCodigo, string Nome, int BrutoG, int LiquidoG, int? ProntoG, double FatorCorrecao, double? IndiceCoccao);

/// <summary>Ficha de ensaio com rendimento e situação de segurança já calculados.</summary>
public sealed record EnsaioResponse(
    int Id, string Codigo, string Nome, Familia Familia, DateOnly Data, string Processo, IReadOnlyList<IngredienteResponse> Ingredientes, int EntradaG,
    int LiquidoG, int? PesoFinalG, double? Rendimento, double? Ph, double? Umidade, double? AtividadeAgua, Seguranca Seguranca, string? Sensorial,
    string? Ajustes, string? Alergenicos, string? Fotos, string Responsavel, ResultadoEnsaio Resultado, int? PrototipoId, string? PrototipoCodigo,
    string? Licao, bool LicaoNoLivro);

/// <summary>Lote liberado para a cozinha, com o saldo que ainda pode ser usado.</summary>
public sealed record LoteCozinhaResponse(int Id, string Codigo, string Alimento, int SaldoG);

/// <summary>Ensaios, protótipos e lotes liberados para a cozinha.</summary>
public sealed record LaboratorioResponse(
    IReadOnlyList<EnsaioResponse> Ensaios, IReadOnlyList<PrototipoResponse> Prototipos, IReadOnlyList<LoteCozinhaResponse> Lotes);

/// <summary>Ingrediente informado na ficha. Sem lote, é compra regular e não conta na meta.</summary>
public sealed record IngredienteRequest
{
    public int? LoteId { get; init; }
    public string? Nome { get; init; }
    public int? BrutoG { get; init; }
    public int? LiquidoG { get; init; }
    public int? ProntoG { get; init; }
}

/// <summary>Ficha de ensaio.</summary>
public sealed record SalvarEnsaioRequest
{
    public string? Nome { get; init; }
    public Familia? Familia { get; init; }
    public DateOnly? Data { get; init; }
    public string? Processo { get; init; }
    public IReadOnlyList<IngredienteRequest> Ingredientes { get; init; } = [];
    public int? PesoFinalG { get; init; }
    public double? Ph { get; init; }
    public double? Umidade { get; init; }
    public double? AtividadeAgua { get; init; }
    public string? Sensorial { get; init; }
    public string? Ajustes { get; init; }
    public string? Alergenicos { get; init; }
    public string? Fotos { get; init; }
    public string? Responsavel { get; init; }
    public ResultadoEnsaio? Resultado { get; init; }
    /// <summary>O que não deu certo e por quê.</summary>
    public string? Licao { get; init; }
    public bool LicaoNoLivro { get; init; }
}

/// <summary>Protótipo com ficha técnica e procedimento.</summary>
public sealed record PrototipoResponse(
    int Id, string Codigo, string Nome, int EnsaioId, Familia Familia, int? Porcoes, string? ModoPreparo, string? PontosControle, string? Alergenicos,
    string? Armazenamento, int? CustoCentavos, string? Procedimento, string? Limitacoes, string? Embalagem, UsoPrototipo Uso, string? Validacao,
    string? Responsavel, bool Publicado, bool FichaCompleta);

/// <summary>Escolhe um ensaio promissor para virar protótipo.</summary>
public sealed record CriarPrototipoRequest(int? EnsaioId);

/// <summary>Ficha técnica do protótipo.</summary>
public sealed record SalvarPrototipoRequest
{
    public string? Nome { get; init; }
    public int? Porcoes { get; init; }
    public string? ModoPreparo { get; init; }
    public string? PontosControle { get; init; }
    public string? Alergenicos { get; init; }
    public string? Armazenamento { get; init; }
    public int? CustoCentavos { get; init; }
    public string? Procedimento { get; init; }
    public string? Limitacoes { get; init; }
    public string? Embalagem { get; init; }
    public UsoPrototipo Uso { get; init; }
    public string? Validacao { get; init; }
    public string? Responsavel { get; init; }
    public bool Publicado { get; init; }
}
