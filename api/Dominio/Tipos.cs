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
public enum TipoAnexo { Entrega, Ensaio, Lote, Oficina, Ofertante, Receptor, Receita, Prototipo }
public enum TipoReceita { Receita, Dica }
public enum CategoriaReceita { Entradas, Principais, Acompanhamentos, Paes, Molhos, Doces, Bebidas }
public enum SituacaoReceita { Enviada, Rascunho, Publicada }
public enum Momento { Antes, Depois }
public enum Preparo { Sim, EmParte, AindaNao }
public enum NivelSeguranca { Ok, Atencao, NaoServir }

/// <summary>Regra do projeto não atendida. A mensagem é escrita para a pessoa que está usando o sistema.</summary>
public sealed class RegraException(string mensagem, int status = 400, string? campo = null) : Exception(mensagem)
{
    public int Status { get; } = status;
    /// <summary>Campo do formulário a que a mensagem se refere, quando houver.</summary>
    public string? Campo { get; } = campo;
}
