using RedeSolidaria.Dominio;

namespace RedeSolidaria.Contratos;

/// <summary>Quem está usando o sistema.</summary>
/// <param name="ContaLigada">Já ligou a conta do governo a este acesso.</param>
/// <param name="PelaConta">Entrou nesta sessão pela conta do governo.</param>
/// <param name="SenhaProvisoria">Entrou com a senha sorteada pelo sistema e precisa escolher a sua antes de continuar.</param>
public sealed record SessaoResponse(int Id, string Nome, string Email, Perfil Perfil, bool ContaLigada, bool PelaConta, bool SenhaProvisoria);

/// <summary>E-mail e senha.</summary>
public sealed record EntrarRequest
{
    public string? Email { get; init; }
    public string? Senha { get; init; }
}

/// <summary>Primeiro acesso da coordenação, com o código mostrado no servidor.</summary>
public sealed record ConfigurarRequest
{
    public string? Codigo { get; init; }
    public string? Nome { get; init; }
    public string? Email { get; init; }
    public string? Senha { get; init; }
}

/// <summary>Troca da própria senha.</summary>
public sealed record TrocarSenhaRequest
{
    public string? Atual { get; init; }
    public string? Nova { get; init; }
}

/// <summary>Passe curto para ligar a conta do governo, dado depois de conferir a senha.</summary>
public sealed record PasseResponse(string Passe);

/// <summary>Senha atual, pedida antes de uma mudança delicada.</summary>
public sealed record ConfirmarSenhaRequest(string? Senha);

/// <summary>Nome e e-mail corrigidos de um acesso.</summary>
public sealed record EditarUsuarioRequest(string? Nome, string? Email);

/// <summary>Acesso criado ou com senha nova. A senha provisória aparece só nesta resposta.</summary>
public sealed record AcessoCriadoResponse(int Id, string? SenhaProvisoria);

/// <summary>Novo acesso criado pela coordenação.</summary>
public sealed record CriarUsuarioRequest
{
    public string? Nome { get; init; }
    public string? Email { get; init; }
    /// <summary>Vazia, o sistema sorteia uma senha provisória.</summary>
    public string? Senha { get; init; }
    public Perfil? Perfil { get; init; }
    public int? ReceptorId { get; init; }
}

/// <summary>Liga ou desliga um acesso.</summary>
public sealed record AtivarRequest(bool Ativo);

/// <summary>Acesso cadastrado.</summary>
/// <param name="Apagado">Os dados da pessoa foram apagados. O número continua, porque o histórico aponta para ele.</param>
public sealed record UsuarioResponse(int Id, string Nome, string Email, Perfil Perfil, string? ReceptorCodigo, bool Ativo, bool SenhaProvisoria, bool Apagado);

/// <summary>Ação registrada no histórico. Sem nome em Quem, foi alguém no site aberto.</summary>
public sealed record AuditoriaResponse(int Numero, DateTimeOffset Quando, string? Quem, string Acao, string? Alvo, string? Detalhe, string? Caderno, string? Selo);

/// <summary>Uma página do histórico, da ação mais nova para a mais antiga.</summary>
public sealed record AuditoriaPaginaResponse(IReadOnlyList<AuditoriaResponse> Itens, int Total, int Pagina, int Paginas);

/// <summary>Resultado da conferência dos selos do histórico.</summary>
/// <param name="Problema">Número do primeiro registro em que a conta não fecha.</param>
/// <param name="SemSelo">Registros feitos antes de existir o selo.</param>
public sealed record ConferenciaResponse(bool Integro, int Registros, int? Problema, int SemSelo, SeloResponse? Ultimo);

/// <summary>Último registro do histórico em um momento. Impresso no relatório, permite provar depois que nada mudou.</summary>
public sealed record SeloResponse(int Numero, string? Selo);

/// <summary>Filtros do histórico.</summary>
public sealed record FiltroAuditoria(string? Busca, int? Quem, DateOnly? De, DateOnly? Ate, int? Pagina);

/// <summary>O que a escola informa no aviso de privacidade.</summary>
/// <param name="Contato">Telefone, e-mail ou setor para dúvidas.</param>
/// <param name="Responsavel">Quem responde pelos dados.</param>
/// <param name="BaseLegal">Por que a lei permite usar os dados, nas palavras decididas pela escola.</param>
/// <param name="PrazoDias">Dias em que os contatos ficam guardados depois da oficina.</param>
/// <param name="Encarregado">Nome ou setor e como falar com o encarregado de dados. O link da página da SECTI continua no aviso.</param>
/// <param name="IdadeMinima">Idade para participar de oficina. Com 18, só entra adulto.</param>
/// <param name="Usos">O que muda para cada público. As chaves são as partes do aviso, em Projeto.Publicos.</param>
/// <param name="Antes">O que a tela mostrava ao abrir. Com ele, só muda o que a pessoa alterou, e o que outra escreveu no meio tempo não se perde.</param>
public sealed record ContatoRequest(string? Contato, string? Responsavel, string? BaseLegal, int? PrazoDias, string? Encarregado = null, int? IdadeMinima = null, IReadOnlyDictionary<string, UsoDosDados>? Usos = null, ContatoRequest? Antes = null);

/// <summary>O que a escola decidiu para um público.</summary>
/// <param name="BaseLegal">Por que a lei permite. Vazio quando vale a resposta geral.</param>
/// <param name="Guarda">Até quando guardar depois do fim do projeto.</param>
public sealed record UsoDosDados(string? BaseLegal, string? Guarda);

/// <summary>Demonstração ou operação real.</summary>
public sealed record ModoRequest(Modo? Modo);

/// <summary>Resposta com o identificador do que foi criado.</summary>
public sealed record CriadoResponse(int Id, string Codigo);
