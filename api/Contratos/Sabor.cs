using RedeSolidaria.Dominio;

namespace RedeSolidaria.Contratos;

/// <summary>Média de cada característica, de 1 a 9.</summary>
public sealed record MediasResponse(double Aparencia, double Aroma, double Sabor, double Textura, double Geral);

/// <summary>Prova de sabor. As médias e os comentários só aparecem depois do encerramento e a partir de três respostas, para ninguém ser identificado.</summary>
/// <param name="Encerrada">Não chegam mais notas: passou o prazo, todos responderam ou a equipe encerrou.</param>
/// <param name="Notas">Quantas pessoas deram cada nota geral, de 1 a 9.</param>
public sealed record ProvaResponse(
    int Id, int PrototipoId, string PrototipoCodigo, string Prototipo, DateTimeOffset Data, TipoProva Tipo, string Codigo, int Pessoas, string LiberadoPor, string? AprovacaoCep,
    DateTimeOffset LancarAte, bool Encerrada, int Respostas, MediasResponse? Medias, IReadOnlyList<int> Notas, IReadOnlyList<string> Comentarios);

/// <summary>Prova a marcar.</summary>
public sealed record SalvarProvaRequest
{
    public int? PrototipoId { get; init; }
    public DateTimeOffset? Data { get; init; }
    public TipoProva? Tipo { get; init; }
    public int? Pessoas { get; init; }
    public string? LiberadoPor { get; init; }
    /// <summary>Número do parecer do comitê de ética, obrigatório com convidados.</summary>
    public string? AprovacaoCep { get; init; }
}

/// <summary>Correção do nome de quem liberou uma prova.</summary>
public sealed record CorrigirLiberacaoRequest
{
    public string? LiberadoPor { get; init; }
}

/// <summary>O que a pessoa precisa saber antes de provar.</summary>
public sealed record ProvaPublicaResponse(string Prototipo, bool Simulado, TipoProva Tipo, IReadOnlyList<string> Ingredientes, string Alergenicos);

/// <summary>Notas de uma pessoa. Não pede nome nem contato.</summary>
public sealed record ProvarRequest
{
    /// <summary>A pessoa leu os ingredientes e quer participar.</summary>
    public bool Aceite { get; init; }
    public int? Aparencia { get; init; }
    public int? Aroma { get; init; }
    public int? Sabor { get; init; }
    public int? Textura { get; init; }
    public int? Geral { get; init; }
    public string? Comentario { get; init; }
}

/// <summary>Quantos estudantes se veem em cada ponto.</summary>
public sealed record AutonomiaResponse(int Sozinho, int ComAjuda, int AindaNao);

/// <summary>Autoavaliação da turma, sem nomes. O resultado aparece depois de fechar o questionário, a partir de três respostas.</summary>
public sealed record AutoavaliacaoResponse(
    string? Codigo, int Estudantes, int Respostas, AutonomiaResponse? Rendimento, AutonomiaResponse? BoasPraticas, AutonomiaResponse? Registro,
    IReadOnlyList<string> Aprendi, IReadOnlyList<string> Falta);

/// <summary>Questionário de autoavaliação aberto.</summary>
public sealed record AutoavaliacaoAbertaResponse(bool Simulado);

/// <summary>Respostas de um estudante sobre o próprio aprendizado.</summary>
public sealed record AutoavaliarRequest
{
    public Autonomia? Rendimento { get; init; }
    public Autonomia? BoasPraticas { get; init; }
    public Autonomia? Registro { get; init; }
    public string? Aprendi { get; init; }
    public string? Falta { get; init; }
}
