namespace RedeSolidaria.Dominio;

public enum Perfil { Coordenacao, Equipe, Receptor }
public enum Modo { Demonstracao, Real }
public enum Condicao { ForaPadrao, Maduro, Excedente }
public enum SituacaoOferta { Nova, Recebida, Recusada }
public enum Destino { Doacao, Pedagogico }
public enum SituacaoLote { EmTriagem, Recusado, Disponivel, Reservado, Confirmado, EmEnsaio, SemDestino, Anulado }
public enum Familia { Farinhas, Conservas, Fermentados, Molhos, Snacks }
public enum ResultadoEnsaio { Ajustar, Promissor, Descartado }
public enum UsoPrototipo { Educativo, PodeAvancar }
public enum SituacaoOficina { Planejada, Aberta, Realizada, Cancelada }
public enum SituacaoEntrega { Pendente, Andamento, Concluida }
public enum TipoAnexo { Entrega, Ensaio, Lote, Oficina, Ofertante, Receptor, Receita, Prototipo, Integrante, Marca, Parada, Custo, Pendencia }
/// <summary>Dispensada: a escola concluiu que não se aplica ao projeto.</summary>
public enum SituacaoPendencia { Aberta, Andamento, Resolvida, Dispensada }
public enum PapelIntegrante { Coordenacao, Docente, Estagiario, Estudante, Apoio }
public enum TipoReceita { Receita, Dica }
public enum CategoriaReceita { Entradas, Principais, Acompanhamentos, Paes, Molhos, Doces, Bebidas }
public enum SituacaoReceita { Enviada, Rascunho, Publicada }
public enum Momento { Antes, Depois }
public enum Preparo { Sim, EmParte, AindaNao }
public enum NivelSeguranca { Ok, Atencao, NaoServir }
public enum CategoriaCusto { Ingredientes, Embalagens, Material, Equipamento, Transporte, Impressao, Servicos, Outros }
public enum OrigemCusto { Escola, Programa, Doacao, Equipe }
public enum NivelRisco { Baixo, Medio, Alto }
public enum SituacaoRisco { Acompanhando, Aconteceu, Superado }
public enum TipoProva { Aula, Convidados }
/// <summary>Licenças abertas que combinam com o projeto: todas exigem crédito e proíbem venda.</summary>
public enum LicencaLivro { ByNc, ByNcSa, ByNcNd }
public enum Autonomia { Sozinho, ComAjuda, AindaNao }

/// <summary>Regra do projeto não atendida. A mensagem é escrita para a pessoa que está usando o sistema.</summary>
public sealed class RegraException(string mensagem, int status = 400, string? campo = null) : Exception(mensagem)
{
    public int Status { get; } = status;
    /// <summary>Campo do formulário a que a mensagem se refere, quando houver.</summary>
    public string? Campo { get; } = campo;
    /// <summary>Tentativa que precisa ficar no histórico, mesmo com o pedido recusado.</summary>
    public string? Tentativa { get; init; }
    public string? TentativaAlvo { get; init; }
}
