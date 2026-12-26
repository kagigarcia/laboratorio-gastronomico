namespace RedeSolidaria.Contratos;

/// <summary>Um aviso de privacidade que já foi trocado, com o que a escola escreveu nele. Serve para mostrar o que valia quando alguém autorizou.</summary>
/// <param name="Versao">A mesma que fica guardada com cada autorização.</param>
/// <param name="TrocadoEm">Quando deixou de valer.</param>
public sealed record AvisoAnteriorResponse(string Versao, DateTimeOffset TrocadoEm, ConteudoDoAviso Conteudo);

/// <summary>O que a escola escreveu no aviso. Contato, quem responde e encarregado ficam de fora, porque podem ter o nome de alguém.</summary>
public sealed record ConteudoDoAviso(string? BaseLegal, int? PrazoDias, int? IdadeMinima, IReadOnlyDictionary<string, UsoDosDados> Usos, IReadOnlyList<DecisaoPublicaResponse> Decisoes);
