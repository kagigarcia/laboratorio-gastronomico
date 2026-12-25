using RedeSolidaria.Dominio;

namespace RedeSolidaria.Contratos;

/// <summary>Quem está usando o sistema.</summary>
public sealed record SessaoResponse(int Id, string Nome, string Email, Perfil Perfil);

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

/// <summary>Novo acesso criado pela coordenação.</summary>
public sealed record CriarUsuarioRequest
{
    public string? Nome { get; init; }
    public string? Email { get; init; }
    public string? Senha { get; init; }
    public Perfil? Perfil { get; init; }
    public int? ReceptorId { get; init; }
}

/// <summary>Liga ou desliga um acesso.</summary>
public sealed record AtivarRequest(bool Ativo);

/// <summary>Acesso cadastrado.</summary>
public sealed record UsuarioResponse(int Id, string Nome, string Email, Perfil Perfil, string? ReceptorCodigo, bool Ativo);

/// <summary>Ação registrada no histórico.</summary>
public sealed record AuditoriaResponse(DateTimeOffset Quando, string? Quem, string Acao, string? Alvo);

/// <summary>Contato mostrado no aviso de privacidade.</summary>
public sealed record ContatoRequest(string? Contato);

/// <summary>Demonstração ou operação real.</summary>
public sealed record ModoRequest(Modo? Modo);

/// <summary>Resposta com o identificador do que foi criado.</summary>
public sealed record CriadoResponse(int Id, string Codigo);
