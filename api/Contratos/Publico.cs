using RedeSolidaria.Dominio;

namespace RedeSolidaria.Contratos;

/// <summary>Tudo o que o site precisa para abrir, sem nenhum dado pessoal.</summary>
public sealed record SiteResponse(
    ProjetoResponse Projeto, Modo Modo, PrivacidadeResponse Privacidade, bool PrecisaConfigurar, SessaoResponse? Usuario,
    PainelPublicoResponse? Painel, IReadOnlyList<MarcoResponse> Marcos, IReadOnlyList<OficinaPublicaResponse> Oficinas,
    IReadOnlyList<FichaPublicaResponse> Fichas, IReadOnlyList<MaterialResponse> Materiais,
    IReadOnlyList<ReceitaPublicaResponse> Receitas, bool LivroLiberado, bool RoteiroAberto, string? LoginOficial);

/// <summary>O que a escola informou para o aviso de privacidade. Vazio enquanto ela não decide.</summary>
/// <param name="Versao">Data da última mudança no aviso, seja no texto do sistema, seja no que a escola escreveu. A segunda mudança do mesmo dia termina em -2.</param>
/// <param name="RecebeEnvios">Os formulários do site estão abertos. No banco de verdade, só depois de haver um contato publicado.</param>
/// <param name="Usos">Só os públicos em que a escola escreveu algo.</param>
/// <param name="Decisoes">Pendências resolvidas que a coordenação escolheu mostrar.</param>
public sealed record PrivacidadeResponse(string? Contato, string? Responsavel, string? BaseLegal, int? PrazoDias, string? Encarregado, int? IdadeMinima,
    IReadOnlyDictionary<string, UsoDosDados> Usos, IReadOnlyList<DecisaoPublicaResponse> Decisoes, string Versao, bool RecebeEnvios);

/// <summary>Textos e números da proposta. Em Alvos, a meta que vale hoje: a da equipe, quando for maior.</summary>
public sealed record ProjetoResponse(
    string Nome, string Instituicao, string Programa, IReadOnlyList<string> Equipe, int MetaKg, int MetaOperacoes, int MetaPessoas,
    IReadOnlyList<Mes> Meses, IReadOnlyList<LinhaCronograma> Cronograma, IReadOnlyList<Criterio> Criterios,
    IReadOnlyDictionary<Familia, FamiliaInfo> Familias, IReadOnlyDictionary<int, string> Metas,
    IReadOnlyDictionary<string, int> Alvos);

/// <summary>Última atualização publicada pela coordenação. Só totais.</summary>
public sealed record PainelPublicoResponse(
    string Mes, DateTimeOffset PublicadaEm, int MassaG, int Operacoes, int Pessoas, int Oficinas, int Rodadas, int Prototipos, int Estudantes);

/// <summary>Quanto ainda cabe em uma oficina, sem o número exato: ele mudaria a cada inscrição e contaria quem entrou.</summary>
public enum SituacaoVagas { Ha, Ultimas, Esgotadas }

/// <summary>Oficina divulgada no site. Sem limite de vagas, a situação vem vazia.</summary>
public sealed record OficinaPublicaResponse(int Id, string Titulo, string? Descricao, DateTimeOffset? Data, string? Local, SituacaoVagas? Vagas, bool Aberta, bool Teste);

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
    /// <summary>A equipe está passando uma ficha assinada. Precisa estar com a senha aberta, e a versão do aviso não é guardada: quem doou leu a do papel.</summary>
    public bool EmPapel { get; init; }
    public bool Consentimento { get; init; }
    /// <summary>Versão do aviso de privacidade que estava na tela. Se ele mudou, o envio volta para a pessoa ler de novo.</summary>
    public string? VersaoAviso { get; init; }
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
    /// <summary>A pessoa tem menos de 18 anos. Precisa ser respondida: nada vem marcado.</summary>
    public bool? Menor { get; init; }
    /// <summary>Mãe, pai ou responsável legal, quando a pessoa é menor de idade.</summary>
    public string? Responsavel { get; init; }
    public string? ContatoResponsavel { get; init; }
    /// <summary>Quando a escola definiu uma idade mínima, quem é menor confirma que já a tem. Vai o número que estava na tela, porque a regra pode ter mudado.</summary>
    public int? IdadeConfirmada { get; init; }
    public bool Consentimento { get; init; }
    /// <summary>Versão do aviso de privacidade que estava na tela. Se ele mudou, o envio volta para a pessoa ler de novo.</summary>
    public string? VersaoAviso { get; init; }
}

/// <summary>Confirmação da inscrição. No site, a resposta é igual para nome novo ou repetido: ninguém descobre por ali quem já se inscreveu.</summary>
public sealed record InscricaoCriadaResponse(int? Id, string Oficina);
