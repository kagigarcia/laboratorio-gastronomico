using RedeSolidaria.Dominio;

namespace RedeSolidaria.Contratos;

/// <summary>Gasto registrado, com o número de comprovantes guardados.</summary>
public sealed record CustoResponse(int Id, DateOnly Data, CategoriaCusto Categoria, string Descricao, int ValorCentavos, OrigemCusto Origem, int Comprovantes);

/// <summary>Soma de uma categoria de gasto.</summary>
public sealed record CustoCategoriaResponse(CategoriaCusto Categoria, long ValorCentavos);

/// <summary>Soma do que veio de uma mesma origem.</summary>
public sealed record CustoOrigemResponse(OrigemCusto Origem, long ValorCentavos);

/// <summary>Totais. A média mensal deixa de fora os equipamentos, que se compram uma vez só.</summary>
public sealed record ResumoCustosResponse(
    long TotalCentavos, long EquipamentoCentavos, int Meses, long? MediaMensalCentavos, IReadOnlyList<CustoCategoriaResponse> Categorias, IReadOnlyList<CustoOrigemResponse> Origens);

/// <summary>Gastos do caderno e os totais deles.</summary>
public sealed record CustosResponse(IReadOnlyList<CustoResponse> Custos, ResumoCustosResponse Resumo);

/// <summary>Gasto a registrar.</summary>
public sealed record SalvarCustoRequest
{
    public DateOnly? Data { get; init; }
    public CategoriaCusto? Categoria { get; init; }
    public string? Descricao { get; init; }
    public int? ValorCentavos { get; init; }
    public OrigemCusto? Origem { get; init; }
}

/// <summary>Item da matriz de riscos.</summary>
public sealed record RiscoResponse(int Id, string Descricao, NivelRisco Probabilidade, NivelRisco Impacto, string Resposta, SituacaoRisco Situacao, string? OQueFoiFeito);

/// <summary>Risco a registrar.</summary>
public sealed record SalvarRiscoRequest
{
    public string? Descricao { get; init; }
    public NivelRisco? Probabilidade { get; init; }
    public NivelRisco? Impacto { get; init; }
    public string? Resposta { get; init; }
    public SituacaoRisco? Situacao { get; init; }
    public string? OQueFoiFeito { get; init; }
}

/// <summary>O que só a equipe pode escrever no relatório final.</summary>
public sealed record TextosFinais
{
    public string? Resumo { get; init; }
    public string? Aprendizados { get; init; }
    public string? Falhas { get; init; }
    public string? Replicacao { get; init; }
    public string? Proximos { get; init; }
}

/// <summary>Relatório técnico final. As tabelas vêm dos registros; os textos, da equipe.</summary>
public sealed record RelatorioFinalResponse(
    TextosFinais Textos, bool Simulado, DateOnly GeradoEm, IReadOnlyList<IndicadorResponse> Indicadores, MassaResponse Massa, IReadOnlyList<EntregaResponse> Entregas,
    IReadOnlyList<EnsaioResponse> Ensaios, IReadOnlyList<PrototipoResponse> Prototipos, IReadOnlyList<ProvaResponse> Provas, AvaliacaoPeriodoResponse Oficinas,
    AprendizagemResponse Aprendizagem, int? SemMelhora, AutoavaliacaoResponse Autoavaliacao, ResumoCustosResponse Custos, IReadOnlyList<RiscoResponse> Riscos, SeloResponse? Historico);
