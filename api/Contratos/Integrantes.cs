using RedeSolidaria.Dominio;

namespace RedeSolidaria.Contratos;

/// <summary>Pessoa mostrada na página do projeto. Só sai daqui o que ela autorizou.</summary>
public sealed record IntegrantePublicoResponse(string Nome, PapelIntegrante Papel, string? Funcao, string? Sobre, string? Link, int? FotoId);

/// <summary>Quem faz o projeto, para o site, e as imagens das marcas institucionais.</summary>
public sealed record QuemFazResponse(IReadOnlyList<IntegrantePublicoResponse> Integrantes, IReadOnlyList<int> Marcas);

/// <summary>Cadastro completo, para a coordenação.</summary>
public sealed record IntegranteResponse(
    int Id, string Nome, PapelIntegrante Papel, string? Funcao, string? Sobre, string? Link, DateOnly? AutorizadoEm, string? AutorizacaoOnde, string? Responsavel, bool Publicado, int? FotoId, bool Proponente);

/// <summary>Dados de uma pessoa da equipe.</summary>
public sealed record SalvarIntegranteRequest
{
    public string? Nome { get; init; }
    public PapelIntegrante? Papel { get; init; }
    public string? Funcao { get; init; }
    public string? Sobre { get; init; }
    public string? Link { get; init; }
    /// <summary>Dia em que a pessoa assinou a autorização para mostrar nome e foto. Vazio, ela ainda não autorizou.</summary>
    public DateOnly? AutorizadoEm { get; init; }
    /// <summary>Onde a folha assinada está guardada.</summary>
    public string? AutorizacaoOnde { get; init; }
    /// <summary>Quem assinou, quando a pessoa tem menos de 18 anos.</summary>
    public string? Responsavel { get; init; }
    public bool Publicar { get; init; }
}
