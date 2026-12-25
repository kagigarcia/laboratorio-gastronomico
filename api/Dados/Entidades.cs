using RedeSolidaria.Dominio;

namespace RedeSolidaria.Dados;

public sealed class Ajuste { public required string Chave { get; set; } public required string Valor { get; set; } }

public sealed class Usuario
{
    public int Id { get; set; }
    public required string Nome { get; set; }
    public required string Email { get; set; }
    public string SenhaHash { get; set; } = "";
    public Perfil Perfil { get; set; }
    public int? ReceptorId { get; set; }
    public Receptor? Receptor { get; set; }
    public bool Ativo { get; set; } = true;
    /// <summary>Muda quando a senha ou o acesso muda, e derruba as sessões abertas.</summary>
    public required string Selo { get; set; }
}

public sealed class Ofertante
{
    public int Id { get; set; }
    public string? Nome { get; set; }
    public string? Contato { get; set; }
    public string? Tipo { get; set; }
    public string? Local { get; set; }
    public DateOnly? AnuenciaEm { get; set; }
    public string? AnuenciaEvidencia { get; set; }
    public bool Simulado { get; set; }
    public bool Ativo { get; set; } = true;
    public string Codigo => $"OF-{Id:00}";
}

public sealed class Receptor
{
    public int Id { get; set; }
    public required string Nome { get; set; }
    public string? Contato { get; set; }
    public string? Capacidade { get; set; }
    public string? RtNome { get; set; }
    public string? RtRegistro { get; set; }
    public DateOnly? AnuenciaEm { get; set; }
    public string? AnuenciaEvidencia { get; set; }
    public bool Simulado { get; set; }
    public bool Ativo { get; set; } = true;
    public string Codigo => $"RC-{Id:00}";
    /// <summary>Art. 14 da Lei 15.224/2025: só recebe doação quem tem anuência e responsável técnico.</summary>
    public bool Apto => Ativo && AnuenciaEm is not null && !string.IsNullOrEmpty(RtNome) && !string.IsNullOrEmpty(RtRegistro);
}

public sealed class Oferta
{
    public int Id { get; set; }
    /// <summary>Código aleatório do link de acompanhamento enviado a quem doa.</summary>
    public required string Acompanhamento { get; set; }
    public required string Alimento { get; set; }
    public int QuantidadeG { get; set; }
    public DateTimeOffset RetirarAte { get; set; }
    public Condicao Condicao { get; set; }
    public string? Local { get; set; }
    public string? Nome { get; set; }
    public string? Contato { get; set; }
    public DateTimeOffset ConsentimentoEm { get; set; }
    public SituacaoOferta Situacao { get; set; }
    public string? Motivo { get; set; }
    public int? OfertanteId { get; set; }
    public Ofertante? Ofertante { get; set; }
    public Lote? Lote { get; set; }
    public bool Simulado { get; set; }
    public DateTimeOffset CriadaEm { get; set; }

    public void ApagarContato() => (Nome, Contato, Local) = (null, null, null);
}

public sealed class Lote
{
    public int Id { get; set; }
    public int OfertaId { get; set; }
    public Oferta? Oferta { get; set; }
    public int OfertanteId { get; set; }
    public Ofertante? Ofertante { get; set; }
    public required string Alimento { get; set; }
    public DateOnly RecebidoEm { get; set; }
    public int RecebidoG { get; set; }
    public List<string> Criterios { get; set; } = [];
    public int? AprovadoG { get; set; }
    public int? RecusadoG { get; set; }
    public string? MotivoRecusa { get; set; }
    public string? DestinoRecusa { get; set; }
    public Destino? Destino { get; set; }
    public string? PontoRetirada { get; set; }
    public DateTimeOffset? RetirarAte { get; set; }
    public SituacaoLote Situacao { get; set; }
    public int? ReceptorId { get; set; }
    public Receptor? Receptor { get; set; }
    public int? EntregueG { get; set; }
    public string? Divergencia { get; set; }
    public string? Comprovante { get; set; }
    public DateTimeOffset? ConfirmadoEm { get; set; }
    public string? Observacao { get; set; }
    public int? TriadoPorId { get; set; }
    public Usuario? TriadoPor { get; set; }
    public DateTimeOffset? TriadoEm { get; set; }
    public bool Simulado { get; set; }
    public List<Ingrediente> Usos { get; set; } = [];

    public string Codigo => $"LT-{Id:000}";
    public int UsadoG => Usos.Sum(u => u.BrutoG);
    public int SaldoG => Destino == Dominio.Destino.Pedagogico ? (AprovadoG ?? 0) - UsadoG : 0;
    /// <summary>Peso que entra na meta: confirmado pelo receptor ou peso líquido usado em ensaio.</summary>
    public int ContadoG => Situacao switch
    {
        SituacaoLote.Anulado => 0,
        SituacaoLote.Confirmado => EntregueG ?? 0,
        _ => Usos.Sum(u => u.LiquidoG),
    };
}

public sealed class Ensaio
{
    public int Id { get; set; }
    public required string Nome { get; set; }
    public Familia Familia { get; set; }
    public DateOnly Data { get; set; }
    public required string Processo { get; set; }
    public int? PesoFinalG { get; set; }
    public double? Ph { get; set; }
    public double? Umidade { get; set; }
    public double? AtividadeAgua { get; set; }
    public string? Sensorial { get; set; }
    public string? Ajustes { get; set; }
    public string? Alergenicos { get; set; }
    public string? Fotos { get; set; }
    public required string Responsavel { get; set; }
    public ResultadoEnsaio Resultado { get; set; }
    public bool Simulado { get; set; }
    public List<Ingrediente> Ingredientes { get; set; } = [];
    public Prototipo? Prototipo { get; set; }
    public string Codigo => $"EN-{Id:00}";
}

public sealed class Ingrediente
{
    public int Id { get; set; }
    public int EnsaioId { get; set; }
    public Ensaio? Ensaio { get; set; }
    public int? LoteId { get; set; }
    public Lote? Lote { get; set; }
    public required string Nome { get; set; }
    public int BrutoG { get; set; }
    public int LiquidoG { get; set; }
    public int? ProntoG { get; set; }
}

public sealed class Prototipo
{
    public int Id { get; set; }
    public int EnsaioId { get; set; }
    public Ensaio? Ensaio { get; set; }
    public required string Nome { get; set; }
    public int? Porcoes { get; set; }
    public string? ModoPreparo { get; set; }
    public string? PontosControle { get; set; }
    public string? Alergenicos { get; set; }
    public string? Armazenamento { get; set; }
    public int? CustoCentavos { get; set; }
    public string? Procedimento { get; set; }
    public string? Limitacoes { get; set; }
    public string? Embalagem { get; set; }
    public UsoPrototipo Uso { get; set; }
    public string? Validacao { get; set; }
    public string? Responsavel { get; set; }
    public bool Publicado { get; set; }
    public DateOnly CriadoEm { get; set; }
    public string Codigo => $"PT-{Id:00}";
    public bool FichaCompleta => ModoPreparo is not null && PontosControle is not null && Alergenicos is not null;
}

public sealed class Oficina
{
    public int Id { get; set; }
    public required string Titulo { get; set; }
    public string? Descricao { get; set; }
    public DateTimeOffset? Data { get; set; }
    public string? Local { get; set; }
    public int? Vagas { get; set; }
    public SituacaoOficina Situacao { get; set; }
    public bool Simulado { get; set; }
    public List<Inscricao> Inscricoes { get; set; } = [];
}

public sealed class Inscricao
{
    public int Id { get; set; }
    public int OficinaId { get; set; }
    public required string Nome { get; set; }
    public required string ChaveNome { get; set; }
    public string? Contato { get; set; }
    public bool Menor { get; set; }
    public string? Responsavel { get; set; }
    public DateTimeOffset ConsentimentoEm { get; set; }
    public bool Presente { get; set; }
}

public sealed class Estudante
{
    public int Id { get; set; }
    public required string Nome { get; set; }
    public string? Turma { get; set; }
    public bool Bolsista { get; set; }
    public string? Autorizacao { get; set; }
    public double? NotaAntes { get; set; }
    public double? NotaDepois { get; set; }
    public bool Simulado { get; set; }
    public List<Atividade> Atividades { get; set; } = [];
}

public sealed class Atividade
{
    public int Id { get; set; }
    public DateOnly Data { get; set; }
    public required string Descricao { get; set; }
    public required string Supervisao { get; set; }
    public List<Estudante> Estudantes { get; set; } = [];
}

public sealed class EntregaRegistro
{
    public required string Id { get; set; }
    public SituacaoEntrega Situacao { get; set; }
    public string? Evidencia { get; set; }
    public string? Observacao { get; set; }
    public DateOnly? ConcluidaEm { get; set; }
}

/// <summary>Versão datada do painel público. Uma por mês, nunca alterada.</summary>
public sealed class Publicacao
{
    public int Id { get; set; }
    public required string Mes { get; set; }
    public DateTimeOffset PublicadaEm { get; set; }
    public int MassaG { get; set; }
    public int Operacoes { get; set; }
    public int Pessoas { get; set; }
    public int Oficinas { get; set; }
    public int Rodadas { get; set; }
    public int Prototipos { get; set; }
    public int Estudantes { get; set; }
}

public sealed class Relatorio
{
    public int Id { get; set; }
    public bool Simulado { get; set; }
    public DateOnly De { get; set; }
    public DateOnly Ate { get; set; }
    public string? Bolsista { get; set; }
    public string? Resumo { get; set; }
    public string? Dificuldades { get; set; }
    public string? Proximos { get; set; }
}

public sealed class RegistroAuditoria
{
    public int Id { get; set; }
    public DateTimeOffset Quando { get; set; }
    public int? UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }
    public required string Acao { get; set; }
    public string? Alvo { get; set; }
}
