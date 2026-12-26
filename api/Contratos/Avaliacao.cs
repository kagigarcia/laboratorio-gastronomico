using RedeSolidaria.Dominio;

namespace RedeSolidaria.Contratos;

/// <summary>Uma pergunta do questionário, sem indicar a resposta certa.</summary>
public sealed record PerguntaResponse(string Id, string Texto, IReadOnlyList<string> Opcoes);

/// <summary>Questionário de uma oficina, aberto pelo código do QR Code.</summary>
public sealed record QuestionarioResponse(string Oficina, DateTimeOffset? Data, bool Simulado, IReadOnlyList<PerguntaResponse> Perguntas);

/// <summary>Respostas de uma pessoa. Não pede nome nem contato.</summary>
public sealed record ResponderRequest
{
    public Momento? Momento { get; init; }
    /// <summary>Posição da opção escolhida em cada pergunta, na ordem do questionário.</summary>
    public IReadOnlyList<int?>? Respostas { get; init; }
    public Preparo? Preparo { get; init; }
    public string? Comentario { get; init; }
}

/// <summary>Resultado de uma pergunta para quem respondeu.</summary>
public sealed record CorrecaoResponse(string Pergunta, bool Acertou, string Certa, string Porque);

/// <summary>Correção mostrada só depois da oficina. Antes dela, vem vazia para não entregar as respostas.</summary>
public sealed record RespondidaResponse(int? Acertos, int Total, IReadOnlyList<CorrecaoResponse> Correcao);

/// <summary>Resultado de um momento. Com menos de três respostas, ou com o questionário aberto, só a quantidade aparece.</summary>
public sealed record MomentoResponse(int Respostas, double? Media, int? Preparados, int? EmParte, int? AindaNao);

/// <summary>Quantas pessoas acertaram uma pergunta em cada momento.</summary>
public sealed record AcertosResponse(string Pergunta, int? Antes, int? Depois);

/// <summary>Avaliação de uma oficina vista pela equipe.</summary>
/// <param name="Encerrada">Não chegam mais respostas: passou o prazo ou a equipe encerrou.</param>
/// <param name="MomentoEncerrado">Com a avaliação aberta, o momento que já mostrou o resultado e não recebe mais respostas.</param>
public sealed record AvaliacaoResponse(
    string Codigo, int Total, bool Encerrada, Momento? MomentoEncerrado, MomentoResponse Antes, MomentoResponse Depois, IReadOnlyList<AcertosResponse> Perguntas, IReadOnlyList<string> Comentarios,
    IReadOnlyList<PerguntaResponse> Questionario);

/// <summary>Soma das avaliações das oficinas do período.</summary>
/// <param name="ForaDaSoma">Oficinas com respostas que não entraram: ainda abertas ou com menos de três respostas.</param>
public sealed record AvaliacaoPeriodoResponse(int Oficinas, int Total, MomentoResponse Antes, MomentoResponse Depois, int ForaDaSoma);
