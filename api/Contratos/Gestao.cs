using RedeSolidaria.Dominio;

namespace RedeSolidaria.Contratos;

/// <summary>Um dos 16 indicadores da proposta.</summary>
public sealed record IndicadorResponse(string Id, int Meta, string Nome, double Previsto, double Realizado, string? Unidade, int Prazo, string? Detalhe, string Evidencia);

/// <summary>Balanço de massa. O total é o que entra na meta de 100 kg.</summary>
public sealed record MassaResponse(int TotalG, int DoadoG, int PedagogicoG, int PerdaPreparoG, int Triados, int RecebidoG, int AprovadoG, int RecusadoG);

/// <summary>Próximo passo sugerido à equipe.</summary>
public sealed record TarefaResponse(TipoTarefa Tipo, string Titulo, string Detalhe, string Botao, string Link, bool Urgente);

/// <summary>Assunto de uma tarefa.</summary>
public enum TipoTarefa { Oferta, Triagem, Receptor, Retirada, Cozinha, Oficina, Receita, Entrega }

/// <summary>Entrega prevista na proposta, com a situação atual.</summary>
public sealed record EntregaResponse(
    string Id, string Titulo, int Prazo, bool Libera, bool Publica, SituacaoEntrega Situacao, string? Evidencia, string? Observacao, DateOnly? ConcluidaEm, int Anexos);

/// <summary>Tela inicial e painel da equipe.</summary>
public sealed record PainelResponse(
    int MesAtual, IReadOnlyList<TarefaResponse> Tarefas, IReadOnlyList<IndicadorResponse> Indicadores, MassaResponse Massa,
    IReadOnlyList<EntregaResponse> Entregas, PainelPublicoResponse Previa, IReadOnlyList<PainelPublicoResponse> Publicacoes);

/// <summary>Situação de uma entrega.</summary>
public sealed record SalvarEntregaRequest
{
    public SituacaoEntrega? Situacao { get; init; }
    public string? Evidencia { get; init; }
    public string? Observacao { get; init; }
    public DateOnly? ConcluidaEm { get; init; }
}

/// <summary>Pessoa inscrita em oficina.</summary>
public sealed record InscricaoResponse(int Id, string Nome, string? Contato, bool Menor, string? Responsavel, bool Presente, bool Apagado);

/// <summary>Oficina com inscritos.</summary>
public sealed record OficinaResponse(
    int Id, string Titulo, string? Descricao, DateTimeOffset? Data, string? Local, int? Vagas, SituacaoOficina Situacao, IReadOnlyList<InscricaoResponse> Inscricoes);

/// <summary>Estudante do projeto. As notas só aparecem para a coordenação.</summary>
public sealed record EstudanteResponse(int Id, string Nome, string? Turma, bool Bolsista, string? Autorizacao, double? NotaAntes, double? NotaDepois, int Atividades, bool Apagado);

/// <summary>Atividade supervisionada.</summary>
public sealed record AtividadeResponse(int Id, DateOnly Data, string Descricao, string Supervisao, IReadOnlyList<string> Estudantes);

/// <summary>Oficinas, estudantes e atividades.</summary>
public sealed record FormacaoResponse(
    IReadOnlyList<OficinaResponse> Oficinas, IReadOnlyList<EstudanteResponse> Estudantes, IReadOnlyList<AtividadeResponse> Atividades);

/// <summary>Dados da oficina.</summary>
public sealed record SalvarOficinaRequest
{
    public string? Titulo { get; init; }
    public string? Descricao { get; init; }
    public DateTimeOffset? Data { get; init; }
    public string? Local { get; init; }
    public int? Vagas { get; init; }
    public SituacaoOficina? Situacao { get; init; }
}

/// <summary>Quem esteve presente.</summary>
public sealed record PresencaRequest(IReadOnlyList<int>? Presentes);

/// <summary>Dados do estudante.</summary>
public sealed record SalvarEstudanteRequest
{
    public string? Nome { get; init; }
    public string? Turma { get; init; }
    public bool Bolsista { get; init; }
    public string? Autorizacao { get; init; }
    public double? NotaAntes { get; init; }
    public double? NotaDepois { get; init; }
}

/// <summary>Atividade supervisionada com participantes.</summary>
public sealed record CriarAtividadeRequest
{
    public DateOnly? Data { get; init; }
    public string? Descricao { get; init; }
    public string? Supervisao { get; init; }
    public IReadOnlyList<int> Estudantes { get; init; } = [];
}

/// <summary>Período e textos de um relatório.</summary>
public sealed record SalvarRelatorioRequest
{
    public DateOnly? De { get; init; }
    public DateOnly? Ate { get; init; }
    public string? Bolsista { get; init; }
    public string? Resumo { get; init; }
    public string? Dificuldades { get; init; }
    public string? Proximos { get; init; }
}

/// <summary>Relatório salvo.</summary>
public sealed record RelatorioResponse(int Id, DateOnly De, DateOnly Ate, string? Bolsista, string? Resumo, string? Dificuldades, string? Proximos);

/// <summary>Médias da avaliação de aprendizagem, sem nomes.</summary>
public sealed record AprendizagemResponse(int Estudantes, double? Antes, double? Depois);

/// <summary>Relatório com as tabelas preenchidas pelo sistema.</summary>
public sealed record RelatorioCompletoResponse(
    RelatorioResponse Relatorio, bool Simulado, IReadOnlyList<IndicadorResponse> Periodo, IReadOnlyList<IndicadorResponse> Acumulado, MassaResponse Massa,
    IReadOnlyList<EntregaResponse> Entregas, IReadOnlyList<LoteResponse> Lotes, IReadOnlyList<EnsaioResponse> Ensaios, AprendizagemResponse Aprendizagem,
    AvaliacaoPeriodoResponse Avaliacao);
