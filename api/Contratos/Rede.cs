using RedeSolidaria.Dominio;

namespace RedeSolidaria.Contratos;

/// <summary>Oferta vista pela equipe. O contato só existe enquanto a oferta não foi tratada.</summary>
public sealed record OfertaResponse(
    int Id, string Protocolo, string Alimento, int QuantidadeG, Condicao Condicao, DateTimeOffset RetirarAte, bool Vencida, string? Local, string? Nome,
    string? Contato, SituacaoOferta Situacao, string? Motivo, DateTimeOffset CriadaEm, int? OfertanteId, string? OfertanteCodigo, bool OfertanteComAnuencia, string? LoteCodigo,
    IReadOnlyList<string> Produtos, bool EmPapel, string? VersaoAviso);

/// <summary>Pesagem na chegada do alimento.</summary>
public sealed record ReceberOfertaRequest
{
    public int? OfertanteId { get; init; }
    public int? RecebidoG { get; init; }
    public DateOnly? RecebidoEm { get; init; }
    /// <summary>Caixa com vários produtos: um peso para cada um. Substitui RecebidoG.</summary>
    public IReadOnlyList<ProdutoRecebidoRequest>? Itens { get; init; }
}

/// <summary>Um produto da caixa, pesado separado.</summary>
public sealed record ProdutoRecebidoRequest(string? Alimento, int? RecebidoG);

/// <summary>Nome, contato e local corrigidos de uma oferta que ainda não foi tratada.</summary>
public sealed record CorrigirOfertaRequest(string? Nome, string? Contato, string? Local);

/// <summary>O que aconteceu com os dados de quem ofereceu, depois da recusa.</summary>
/// <param name="CadastroContinua">Quem ofereceu já é um parceiro com termo, lote ou outra oferta aberta: o cadastro não foi apagado.</param>
public sealed record OfertaRecusadaResponse(bool CadastroContinua);

/// <summary>Motivo escrito pela equipe.</summary>
public sealed record MotivoRequest(string? Motivo);

/// <summary>Lote com seu caminho e o peso que conta na meta.</summary>
public sealed record LoteResponse(
    int Id, string Codigo, string Alimento, string OfertanteCodigo, DateOnly RecebidoEm, int RecebidoG, IReadOnlyList<string> Criterios,
    int? AprovadoG, int? RecusadoG, string? MotivoRecusa, string? DestinoRecusa, Destino? Destino, string? PontoRetirada, DateTimeOffset? RetirarAte,
    bool Vencido, SituacaoLote Situacao, string Rotulo, string? ReceptorCodigo, int? EntregueG, string? Divergencia, string? Comprovante,
    DateTimeOffset? ConfirmadoEm, string? Observacao, string? TriadoPor, DateTimeOffset? TriadoEm, int UsadoG, int PerdaG, int SaldoG, int ContadoG,
    IReadOnlyList<string> Ensaios);

/// <summary>Livro de lotes de um caderno, com o balanço de massa.</summary>
public sealed record LivroResponse(IReadOnlyList<LoteResponse> Lotes, MassaResponse Massa, IReadOnlyList<OpcaoResponse> Receptores);

/// <summary>Opção de uma lista de escolha.</summary>
public sealed record OpcaoResponse(int Id, string Codigo);

/// <summary>Resultado da triagem.</summary>
public sealed record TriagemRequest
{
    public IReadOnlyList<string> Criterios { get; init; } = [];
    public int? AprovadoG { get; init; }
    public int? RecusadoG { get; init; }
    public string? MotivoRecusa { get; init; }
    public string? DestinoRecusa { get; init; }
    public Destino? Destino { get; init; }
    public string? PontoRetirada { get; init; }
    public DateTimeOffset? RetirarAte { get; init; }
}

/// <summary>Reserva feita pela equipe em nome do receptor.</summary>
public sealed record ReservarRequest(int? ReceptorId);

/// <summary>Peso conferido na entrega.</summary>
public sealed record ConfirmarRequest
{
    public int? RecebidoG { get; init; }
    public string? Divergencia { get; init; }
    /// <summary>Obrigatório quando é a equipe que confirma, com termo assinado.</summary>
    public string? Comprovante { get; init; }
}

/// <summary>Lote visto pela instituição receptora, sem a origem.</summary>
public sealed record LoteReceptorResponse(
    int Id, string Codigo, string Alimento, int AprovadoG, DateTimeOffset? RetirarAte, bool Vencido, string? PontoRetirada, SituacaoLote Situacao,
    int? EntregueG, DateTimeOffset? ConfirmadoEm);

/// <summary>Área da instituição receptora.</summary>
public sealed record AreaReceptorResponse(
    string Nome, bool Apto, IReadOnlyList<LoteReceptorResponse> Disponiveis, IReadOnlyList<LoteReceptorResponse> Reservados,
    IReadOnlyList<LoteReceptorResponse> Recebidos, int TotalRecebidoG);

/// <summary>Quem doa. Nome, contato e termo só aparecem para a coordenação.</summary>
public sealed record OfertanteResponse(
    int Id, string Codigo, string? Tipo, DateOnly? AnuenciaEm, bool Ativo, int Lotes, string? Nome, string? Contato, string? Local, string? AnuenciaEvidencia);

/// <summary>Instituição receptora. Dados de identificação só aparecem para a coordenação.</summary>
/// <param name="Acessos">Pessoas da instituição que ainda conseguem entrar no sistema.</param>
/// <param name="Reservados">Lotes reservados, esperando retirada.</param>
public sealed record ReceptorResponse(
    int Id, string Codigo, string? Capacidade, DateOnly? AnuenciaEm, bool Apto, bool Ativo, string? Nome, string? Contato, string? RtNome,
    string? RtRegistro, string? AnuenciaEvidencia, int Acessos, int Reservados);

/// <summary>Parceiros do caderno atual.</summary>
public sealed record ParceirosResponse(IReadOnlyList<OfertanteResponse> Ofertantes, IReadOnlyList<ReceptorResponse> Receptores);

/// <summary>Cadastro de quem doa.</summary>
public sealed record SalvarOfertanteRequest
{
    public string? Nome { get; init; }
    public string? Contato { get; init; }
    public string? Tipo { get; init; }
    public string? Local { get; init; }
    public DateOnly? AnuenciaEm { get; init; }
    public string? AnuenciaEvidencia { get; init; }
    public bool Ativo { get; init; } = true;
}

/// <summary>Cadastro de instituição receptora.</summary>
public sealed record SalvarReceptorRequest
{
    public string? Nome { get; init; }
    public string? Contato { get; init; }
    public string? Capacidade { get; init; }
    public string? RtNome { get; init; }
    public string? RtRegistro { get; init; }
    public DateOnly? AnuenciaEm { get; init; }
    public string? AnuenciaEvidencia { get; init; }
    public bool Ativo { get; init; } = true;
}
