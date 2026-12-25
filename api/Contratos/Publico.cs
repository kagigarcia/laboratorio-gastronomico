using RedeSolidaria.Dominio;

namespace RedeSolidaria.Contratos;

/// <summary>Tudo o que o site precisa para abrir, sem nenhum dado pessoal.</summary>
public sealed record SiteResponse(
    ProjetoResponse Projeto, Modo Modo, string? Contato, bool PrecisaConfigurar, SessaoResponse? Usuario,
    PainelPublicoResponse? Painel, IReadOnlyList<OficinaPublicaResponse> Oficinas,
    IReadOnlyList<FichaPublicaResponse> Fichas, IReadOnlyList<MaterialResponse> Materiais,
    IReadOnlyList<ReceitaPublicaResponse> Receitas, bool LivroLiberado);

/// <summary>Textos e números fixos da proposta.</summary>
public sealed record ProjetoResponse(
    string Nome, string Instituicao, string Programa, IReadOnlyList<string> Equipe, int MetaKg, int MetaOperacoes, int MetaPessoas,
    IReadOnlyList<Mes> Meses, IReadOnlyList<LinhaCronograma> Cronograma, IReadOnlyList<Criterio> Criterios,
    IReadOnlyDictionary<Familia, FamiliaInfo> Familias, IReadOnlyDictionary<int, string> Metas);

/// <summary>Última atualização publicada pela coordenação. Só totais.</summary>
public sealed record PainelPublicoResponse(
    string Mes, DateTimeOffset PublicadaEm, int MassaG, int Operacoes, int Pessoas, int Oficinas, int Rodadas, int Prototipos, int Estudantes);

/// <summary>Oficina divulgada no site.</summary>
public sealed record OficinaPublicaResponse(int Id, string Titulo, string? Descricao, DateTimeOffset? Data, string? Local, int? VagasLivres, bool Aberta);

/// <summary>Ficha de receita publicada em Aprender.</summary>
public sealed record FichaPublicaResponse(
    int Id, string Codigo, string Nome, Familia Familia, int? Porcoes, int? PesoFinalG, string ModoPreparo, string PontosControle,
    string Alergenicos, string? Limitacoes, UsoPrototipo Uso);

/// <summary>Material do projeto com link público.</summary>
public sealed record MaterialResponse(string Titulo, string Link);

/// <summary>Oferta de alimento feita por quem doa.</summary>
public sealed record CriarOfertaRequest
{
    /// <summary>Um alimento só. Em caixa com vários, use Produtos.</summary>
    public string? Alimento { get; init; }
    public IReadOnlyList<string?>? Produtos { get; init; }
    public int? QuantidadeG { get; init; }
    public Condicao? Condicao { get; init; }
    public DateTimeOffset? RetirarAte { get; init; }
    public string? Local { get; init; }
    public string? Nome { get; init; }
    public string? Contato { get; init; }
    public bool Consentimento { get; init; }
}

/// <summary>Protocolo e código do link de acompanhamento.</summary>
public sealed record OfertaCriadaResponse(string Protocolo, string Acompanhamento, bool Simulado);

/// <summary>Caminho do alimento visto por quem doou. Não mostra pessoas nem instituições.</summary>
public sealed record AcompanhamentoResponse(
    string Protocolo, string Alimento, int QuantidadeG, bool Simulado, bool Encerrado, string Resumo, IReadOnlyList<EtapaResponse> Etapas,
    IReadOnlyList<ProdutoAcompanhadoResponse> Caixa);

/// <summary>Caminho de um produto da caixa. Vazio quando a doação é de um alimento só.</summary>
public sealed record ProdutoAcompanhadoResponse(string Alimento, int RecebidoG, bool Encerrado, string Resumo, IReadOnlyList<EtapaResponse> Etapas);

/// <summary>Uma etapa do caminho do alimento.</summary>
public sealed record EtapaResponse(string Titulo, string Texto, EstadoEtapa Estado, DateTimeOffset? Em);

/// <summary>Situação de uma etapa do caminho.</summary>
public enum EstadoEtapa { Feita, Atual, Futura, Interrompida }

/// <summary>Inscrição em oficina, feita pela pessoa ou pela equipe.</summary>
public sealed record InscreverRequest
{
    public string? Nome { get; init; }
    public string? Contato { get; init; }
    public bool Menor { get; init; }
    public string? Responsavel { get; init; }
    public bool Consentimento { get; init; }
}

/// <summary>Confirmação da inscrição.</summary>
public sealed record InscricaoCriadaResponse(int Id, string Oficina);
