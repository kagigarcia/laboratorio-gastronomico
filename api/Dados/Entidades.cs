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
    /// <summary>Liga este acesso ao login oficial. É um resumo cifrado: o CPF ou o número do cidadão nunca é guardado.</summary>
    public string? ChaveOficial { get; set; }
    /// <summary>A senha foi sorteada pelo sistema. Quem entra com ela só consegue escolher outra.</summary>
    public bool SenhaProvisoria { get; set; }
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
    /// <summary>Produtos de uma caixa. Vazio quando a doação é de um alimento só.</summary>
    public List<string> Produtos { get; set; } = [];
    public int QuantidadeG { get; set; }
    public DateTimeOffset RetirarAte { get; set; }
    public Condicao Condicao { get; set; }
    public string? Local { get; set; }
    public string? Nome { get; set; }
    public string? Contato { get; set; }
    public DateTimeOffset ConsentimentoEm { get; set; }
    /// <summary>Qual texto do aviso de privacidade estava no ar. Vazio quando a autorização está na ficha em papel.</summary>
    public string? VersaoAviso { get; set; }
    public bool EmPapel { get; set; }
    public SituacaoOferta Situacao { get; set; }
    public string? Motivo { get; set; }
    public int? OfertanteId { get; set; }
    public Ofertante? Ofertante { get; set; }
    /// <summary>Um lote por produto: cada um tem peso, triagem e destino próprios.</summary>
    public List<Lote> Lotes { get; set; } = [];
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
    /// <summary>O que não deu certo e por quê, em palavras de quem estava na cozinha.</summary>
    public string? Licao { get; set; }
    public bool LicaoNoLivro { get; set; }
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
    /// <summary>Código aleatório do link do questionário, mostrado em QR Code no dia da oficina.</summary>
    public required string AvaliacaoCodigo { get; set; }
    /// <summary>A equipe encerrou o questionário antes do prazo. Depois disso não chegam mais respostas.</summary>
    public DateTimeOffset? AvaliacaoEncerradaEm { get; set; }
    /// <summary>O momento que já tinha mostrado o resultado quando a data foi corrigida. Ele não recebe mais respostas; o outro, sim.</summary>
    public Momento? MomentoEncerrado { get; set; }
    public List<Inscricao> Inscricoes { get; set; } = [];
    /// <summary>Fim do prazo para lançar chamada, participantes e respostas feitas no papel.</summary>
    public DateTimeOffset? LancarAte => Data?.AddHours(Projeto.HorasParaLancar);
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
    public string? ContatoResponsavel { get; set; }
    /// <summary>Dia em que a equipe recebeu a ficha assinada pelo responsável por um menor de idade.</summary>
    public DateOnly? AutorizacaoEm { get; set; }
    /// <summary>Só "sim" quando a pessoa, ou o responsável, marcou na ficha em papel.</summary>
    public bool ImagemAutorizada { get; set; }
    public bool PeloSite { get; set; }
    public DateTimeOffset ConsentimentoEm { get; set; }
    /// <summary>Qual texto do aviso de privacidade estava no ar.</summary>
    public string? VersaoAviso { get; set; }
    public bool Presente { get; set; }
}

/// <summary>Respostas de uma pessoa em um momento da oficina. Sem nome, contato nem horário.</summary>
public sealed class Avaliacao
{
    public int Id { get; set; }
    public int OficinaId { get; set; }
    public Oficina? Oficina { get; set; }
    public Momento Momento { get; set; }
    /// <summary>Id das perguntas acertadas.</summary>
    public List<string> Certas { get; set; } = [];
    public Preparo Preparo { get; set; }
    public string? Comentario { get; set; }
}

/// <summary>Receita ou dica escrita pela equipe ou enviada pelo site.</summary>
public sealed class Receita
{
    public int Id { get; set; }
    public TipoReceita Tipo { get; set; }
    public SituacaoReceita Situacao { get; set; }
    public required string Titulo { get; set; }
    public CategoriaReceita? Categoria { get; set; }
    public string? Alimento { get; set; }
    public int? Porcoes { get; set; }
    public int? Minutos { get; set; }
    public string? Ingredientes { get; set; }
    public required string Preparo { get; set; }
    public string? Aproveita { get; set; }
    public string? Alergenicos { get; set; }
    public string? Guardar { get; set; }
    public string? Autor { get; set; }
    /// <summary>Quando a pessoa autorizou publicar o nome: no envio pelo site ou por escrito, conferido pela equipe.</summary>
    public DateTimeOffset? AutorizadoEm { get; set; }
    /// <summary>Qual texto do aviso de privacidade estava no ar. Só no envio pelo site.</summary>
    public string? VersaoAviso { get; set; }
    public bool PeloSite { get; set; }
    public bool Simulado { get; set; }
    public DateTimeOffset CriadaEm { get; set; }
}

/// <summary>Foto ou documento de um registro. As listas nunca carregam o conteúdo.</summary>
public sealed class Anexo
{
    public int Id { get; set; }
    public TipoAnexo Tipo { get; set; }
    /// <summary>Número do registro ou, nas entregas, o seu Id de texto.</summary>
    public required string Alvo { get; set; }
    public required string Nome { get; set; }
    public required string Formato { get; set; }
    public int Tamanho { get; set; }
    public required byte[] Conteudo { get; set; }
    public DateTimeOffset EnviadoEm { get; set; }
    public int? EnviadoPorId { get; set; }
    public Usuario? EnviadoPor { get; set; }
}

/// <summary>Pessoa do projeto mostrada no site. Só aparece publicada e com autorização registrada.</summary>
public sealed class Integrante
{
    public int Id { get; set; }
    public required string Nome { get; set; }
    public PapelIntegrante Papel { get; set; }
    public string? Funcao { get; set; }
    public string? Sobre { get; set; }
    public string? Link { get; set; }
    /// <summary>Data da assinatura da autorização.</summary>
    public DateOnly? AutorizadoEm { get; set; }
    /// <summary>Onde a autorização assinada está guardada.</summary>
    public string? AutorizacaoOnde { get; set; }
    /// <summary>Quem assinou por uma pessoa menor de 18 anos.</summary>
    public string? Responsavel { get; set; }
    public bool Publicado { get; set; }
    /// <summary>Assina a proposta, que é pública: o nome pode aparecer antes da autorização. Foto, texto e link, não.</summary>
    public bool Proponente { get; set; }
}

/// <summary>Uma parada do roteiro capixaba: um ingrediente, o lugar de onde vem e a cultura em volta dele. Vale para os dois cadernos.</summary>
public sealed class Parada
{
    public int Id { get; set; }
    public int Ordem { get; set; }
    public required string Ingrediente { get; set; }
    public required string Regiao { get; set; }
    public required string OndeProduz { get; set; }
    public required string NaCozinha { get; set; }
    public Familia Familia { get; set; }
    public required string Tecnica { get; set; }
    public required string Cultura { get; set; }
    /// <summary>Uma fonte por linha: nome | endereço.</summary>
    public string? Fontes { get; set; }
    /// <summary>Quem fez e quem autorizou a foto. Sem isto, a foto não aparece no site.</summary>
    public string? CreditoFoto { get; set; }
    /// <summary>O que ainda falta conferir. Enquanto houver algo aqui, a parada não é publicada.</summary>
    public string? Pendencia { get; set; }
    public bool Publicada { get; set; }
}

/// <summary>Gasto do projeto, para o relatório final. O sistema só registra: não paga nem cobra nada.</summary>
public sealed class Custo
{
    public int Id { get; set; }
    public DateOnly Data { get; set; }
    public CategoriaCusto Categoria { get; set; }
    public required string Descricao { get; set; }
    public int ValorCentavos { get; set; }
    public OrigemCusto Origem { get; set; }
    public bool Simulado { get; set; }
}

/// <summary>Item da matriz de riscos. Vale para os dois cadernos.</summary>
public sealed class Risco
{
    public int Id { get; set; }
    public required string Descricao { get; set; }
    public NivelRisco Probabilidade { get; set; }
    public NivelRisco Impacto { get; set; }
    public required string Resposta { get; set; }
    public SituacaoRisco Situacao { get; set; }
    public string? OQueFoiFeito { get; set; }
}

/// <summary>O que a escola, a SECTI ou a equipe ainda precisa decidir ou providenciar. Vale para os dois cadernos.</summary>
public sealed class Pendencia
{
    public int Id { get; set; }
    public required string Titulo { get; set; }
    public string? Detalhe { get; set; }
    public string? QuemDecide { get; set; }
    public DateOnly? Prazo { get; set; }
    public SituacaoPendencia Situacao { get; set; }
    public string? Decisao { get; set; }
    public string? Evidencia { get; set; }
    public DateOnly? ResolvidaEm { get; set; }
    /// <summary>Em aberto, impede o começo das doações reais.</summary>
    public bool Trava { get; set; }
    /// <summary>Depois de resolvida, aparece no aviso de privacidade.</summary>
    public bool NoAviso { get; set; }
    /// <summary>Conta as gravações, para perceber quando duas pessoas mudam a mesma pendência.</summary>
    public int Revisao { get; set; } = 1;
    public bool EmAberto => Situacao is SituacaoPendencia.Aberta or SituacaoPendencia.Andamento;
}

/// <summary>O que a escola tinha escrito em um aviso de privacidade que já foi trocado. As autorizações apontam para a versão.</summary>
public sealed class AvisoAnterior
{
    public int Id { get; set; }
    public required string Versao { get; set; }
    public DateTimeOffset TrocadoEm { get; set; }
    /// <summary>ConteudoDoAviso, em JSON.</summary>
    public required string Conteudo { get; set; }
}

/// <summary>Prova de sabor de um protótipo, com nota de 1 a 9. Quem prova não se identifica.</summary>
public sealed class Prova
{
    public int Id { get; set; }
    public int PrototipoId { get; set; }
    public Prototipo? Prototipo { get; set; }
    public DateTimeOffset Data { get; set; }
    public TipoProva Tipo { get; set; }
    public required string Codigo { get; set; }
    /// <summary>Quantas pessoas vão provar. É também o limite de respostas.</summary>
    public int Pessoas { get; set; }
    /// <summary>Docente que conferiu a preparação e liberou para consumo.</summary>
    public required string LiberadoPor { get; set; }
    /// <summary>Número do parecer do comitê de ética, obrigatório quando há convidados.</summary>
    public string? AprovacaoCep { get; set; }
    /// <summary>A equipe encerrou antes do prazo. Depois disso não chegam mais notas.</summary>
    public DateTimeOffset? EncerradaEm { get; set; }
    public List<Nota> Notas { get; set; } = [];
    public DateTimeOffset LancarAte => Data.AddHours(Projeto.HorasParaLancar);
}

/// <summary>Notas de uma pessoa em uma prova. Sem nome, contato nem horário.</summary>
public sealed class Nota
{
    public int Id { get; set; }
    public int ProvaId { get; set; }
    public Prova? Prova { get; set; }
    public int Aparencia { get; set; }
    public int Aroma { get; set; }
    public int Sabor { get; set; }
    public int Textura { get; set; }
    public int Geral { get; set; }
    public string? Comentario { get; set; }
}

/// <summary>O que um estudante diz do próprio aprendizado. Sem nome nem horário.</summary>
public sealed class Autoavaliacao
{
    public int Id { get; set; }
    public Autonomia Rendimento { get; set; }
    public Autonomia BoasPraticas { get; set; }
    public Autonomia Registro { get; set; }
    public string? Aprendi { get; set; }
    public string? Falta { get; set; }
    public bool Simulado { get; set; }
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

/// <summary>Histórico de ações. O banco recusa alteração e exclusão (gatilhos criados na migração AuditoriaSelada).</summary>
public sealed class RegistroAuditoria
{
    public int Id { get; set; }
    public DateTimeOffset Quando { get; set; }
    public int? UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }
    public required string Acao { get; set; }
    public string? Alvo { get; set; }
    /// <summary>O que mudou, sem textos nem dados pessoais.</summary>
    public string? Detalhe { get; set; }
    /// <summary>"teste" ou "oficial" nas ações da equipe.</summary>
    public string? Caderno { get; set; }
    /// <summary>Liga este registro ao anterior. Vazio só nos registros feitos antes de existir o selo.</summary>
    public string Selo { get; set; } = "";
}
