using RedeSolidaria.Dominio;

namespace RedeSolidaria.Contratos;

/// <summary>Algo que a escola, a SECTI ou a equipe ainda precisa decidir ou providenciar.</summary>
/// <param name="Trava">Enquanto estiver em aberto, as doações reais não começam.</param>
/// <param name="NoAviso">Depois de resolvida, aparece no aviso de privacidade.</param>
/// <param name="Revisao">Muda a cada gravação. Volta no pedido de alteração, para uma pessoa não apagar o que outra escreveu.</param>
public sealed record PendenciaResponse(
    int Id, string Titulo, string? Detalhe, string? QuemDecide, DateOnly? Prazo, SituacaoPendencia Situacao, string? Decisao, string? Evidencia, DateOnly? ResolvidaEm,
    bool Trava, bool NoAviso, int Anexos, int Revisao);

/// <summary>Pendência a incluir ou alterar.</summary>
public sealed record SalvarPendenciaRequest
{
    public string? Titulo { get; init; }
    public string? Detalhe { get; init; }
    public string? QuemDecide { get; init; }
    public DateOnly? Prazo { get; init; }
    public SituacaoPendencia? Situacao { get; init; }
    /// <summary>O que ficou decidido, ou por que não se aplica.</summary>
    public string? Decisao { get; init; }
    public string? Evidencia { get; init; }
    public DateOnly? ResolvidaEm { get; init; }
    public bool Trava { get; init; }
    public bool NoAviso { get; init; }
    /// <summary>A que veio na leitura. Sem ela, a gravação vale do mesmo jeito.</summary>
    public int? Revisao { get; init; }
}

/// <summary>Decisão da escola mostrada no aviso de privacidade.</summary>
public sealed record DecisaoPublicaResponse(string Titulo, string Decisao);
