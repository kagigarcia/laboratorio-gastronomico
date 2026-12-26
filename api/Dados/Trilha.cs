using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using RedeSolidaria.Dominio;
using RedeSolidaria.Servicos;

namespace RedeSolidaria.Dados;

/// <summary>
/// Descreve o que mudou em cada gravação, para o histórico. Números, datas e escolhas aparecem com o valor antigo e o novo.
/// Textos, contatos e dados de participantes aparecem só pelo nome do campo: o histórico não pode guardar o que alguém pediu para apagar.
/// As respostas anônimas (avaliação da oficina, notas de sabor e autoavaliação) ficam de fora, porque a hora do registro ajudaria a descobrir quem respondeu.
/// </summary>
internal static partial class Trilha
{
    private const int Limite = 1500;

    private static readonly Dictionary<Type, string> Nomes = new()
    {
        [typeof(Oferta)] = "oferta", [typeof(Lote)] = "lote", [typeof(Ofertante)] = "ofertante", [typeof(Receptor)] = "instituição", [typeof(Ensaio)] = "ensaio",
        [typeof(Ingrediente)] = "ingrediente", [typeof(Prototipo)] = "protótipo", [typeof(Oficina)] = "oficina", [typeof(Inscricao)] = "inscrição", [typeof(Receita)] = "receita",
        [typeof(Anexo)] = "arquivo", [typeof(Estudante)] = "estudante", [typeof(Atividade)] = "atividade", [typeof(EntregaRegistro)] = "entrega", [typeof(Publicacao)] = "publicação",
        [typeof(Relatorio)] = "relatório", [typeof(Usuario)] = "acesso", [typeof(Ajuste)] = "ajuste", [typeof(Integrante)] = "integrante",
        [typeof(Parada)] = "parada do roteiro", [typeof(Custo)] = "custo", [typeof(Risco)] = "risco", [typeof(Pendencia)] = "pendência", [typeof(AvisoAnterior)] = "versão anterior do aviso", [typeof(Prova)] = "prova de sabor",
    };

    private static readonly HashSet<Type> SoNomeDoCampo = [typeof(Inscricao), typeof(Estudante), typeof(Integrante)];

    /// <summary>Detalhes internos e horários que o próprio registro já mostra.</summary>
    private static readonly HashSet<string> Ignorados =
    [
        "Id", "Simulado", "Selo", "ChaveNome", "Conteudo", "Tamanho", "Formato", "Acompanhamento", "AvaliacaoCodigo", "OfertaId", "EnsaioId", "OficinaId", "TriadoPorId", "EnviadoPorId",
        "PrototipoId", "Codigo", "TriadoEm", "ConfirmadoEm", "CriadaEm", "CriadoEm", "ConsentimentoEm", "EnviadoEm", "PublicadaEm", "PeloSite", "VersaoAviso", "TrocadoEm", "Revisao", "EncerradaEm",
    ];

    private static readonly Dictionary<string, string> Campos = new()
    {
        ["QuantidadeG"] = "quantidade", ["RecebidoG"] = "peso recebido", ["AprovadoG"] = "peso aprovado", ["RecusadoG"] = "peso recusado", ["EntregueG"] = "peso entregue", ["BrutoG"] = "peso bruto",
        ["LiquidoG"] = "peso líquido", ["ProntoG"] = "peso pronto", ["PesoFinalG"] = "peso final", ["MassaG"] = "peso na meta", ["CustoCentavos"] = "custo por porção", ["Situacao"] = "situação",
        ["Condicao"] = "condição", ["RetirarAte"] = "retirar até", ["RecebidoEm"] = "dia do recebimento", ["ReceptorId"] = "instituição", ["OfertanteId"] = "ofertante", ["LoteId"] = "lote",
        ["Criterios"] = "critérios da triagem", ["MotivoRecusa"] = "motivo da recusa", ["DestinoRecusa"] = "destino do que foi recusado", ["PontoRetirada"] = "ponto de retirada", ["Divergencia"] = "divergência",
        ["Observacao"] = "observação", ["AnuenciaEm"] = "data da anuência", ["AnuenciaEvidencia"] = "evidência da anuência", ["RtNome"] = "responsável técnico", ["RtRegistro"] = "registro do responsável técnico",
        ["Familia"] = "família", ["Ph"] = "pH", ["AtividadeAgua"] = "atividade de água", ["Alergenicos"] = "alergênicos", ["Responsavel"] = "responsável", ["Porcoes"] = "porções", ["ModoPreparo"] = "modo de preparo",
        ["PontosControle"] = "pontos de controle", ["Limitacoes"] = "limitações", ["Validacao"] = "validação", ["Titulo"] = "título", ["Descricao"] = "descrição", ["Menor"] = "menor de idade", ["Presente"] = "presença",
        ["AvaliacaoEncerradaEm"] = "avaliação encerrada em", ["MomentoEncerrado"] = "respostas que não mudam mais",
        ["SenhaHash"] = "senha", ["Email"] = "e-mail", ["Evidencia"] = "evidência", ["ConcluidaEm"] = "data de conclusão", ["Autorizacao"] = "autorização", ["NotaAntes"] = "nota antes", ["NotaDepois"] = "nota depois",
        ["Funcao"] = "função", ["AutorizadoEm"] = "autorização de uso do nome", ["AutorizacaoOnde"] = "onde está a autorização", ["ContatoResponsavel"] = "contato do responsável", ["AutorizacaoEm"] = "ficha assinada pelo responsável", ["ImagemAutorizada"] = "uso da imagem", ["SenhaProvisoria"] = "senha provisória", ["Proximos"] = "próximos passos", ["De"] = "início do período", ["Ate"] = "fim do período", ["Mes"] = "mês", ["Prototipos"] = "protótipos", ["Operacoes"] = "operações", ["Supervisao"] = "supervisão",
        ["EmPapel"] = "ficha em papel", ["Regiao"] = "região", ["OndeProduz"] = "onde produz", ["NaCozinha"] = "na cozinha", ["Tecnica"] = "técnica", ["CreditoFoto"] = "crédito da foto", ["Pendencia"] = "pendência", ["ValorCentavos"] = "valor",
        ["QuemDecide"] = "quem decide", ["Decisao"] = "decisão", ["ResolvidaEm"] = "data da decisão", ["Trava"] = "exigida antes das doações reais", ["NoAviso"] = "no aviso de privacidade",
        ["OQueFoiFeito"] = "o que foi feito", ["LiberadoPor"] = "quem liberou", ["AprovacaoCep"] = "parecer do comitê de ética", ["Licao"] = "o que não deu certo", ["LicaoNoLivro"] = "lição no livro", ["ChaveOficial"] = "login oficial",
    };

    private static readonly Dictionary<string, string> Escolhas = new()
    {
        ["Doacao"] = "doação", ["Pedagogico"] = "uso na cozinha", ["Concluida"] = "concluída", ["ForaPadrao"] = "fora do padrão", ["PodeAvancar"] = "pode avançar", ["Coordenacao"] = "coordenação", ["Paes"] = "pães", ["Disponivel"] = "disponível", ["NaoServir"] = "não servir", ["Demonstracao"] = "teste",
        ["Medio"] = "médio", ["Impressao"] = "impressão", ["Servicos"] = "serviços",
    };

    public static IEnumerable<string> Ler(ChangeTracker mudancas) =>
        mudancas.Entries().Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted && Nomes.ContainsKey(e.Metadata.ClrType)).Select(Descrever).OfType<string>();

    private static string? Descrever(EntityEntry e)
    {
        var nome = Nomes[e.Metadata.ClrType];
        if (e.Entity is Ajuste a) return $"{nome} {a.Chave}";
        var mostrarValor = !SoNomeDoCampo.Contains(e.Metadata.ClrType);
        List<string> valores = [], textos = [];
        foreach (var p in e.Properties.Where(p => !Ignorados.Contains(p.Metadata.Name)))
        {
            var rotulo = Campos.GetValueOrDefault(p.Metadata.Name) ?? Separar(p.Metadata.Name);
            var temValor = mostrarValor && p.Metadata.ClrType != typeof(string) && p.Metadata.ClrType != typeof(List<string>);
            if (e.State == EntityState.Modified)
            {
                if (!p.IsModified || p.Metadata.GetValueComparer().Equals(p.OriginalValue, p.CurrentValue)) continue;
                if (temValor) valores.Add($"{rotulo} de {Valor(p, p.OriginalValue)} para {Valor(p, p.CurrentValue)}");
                else textos.Add(rotulo);
            }
            else if (temValor && (e.State == EntityState.Deleted ? p.OriginalValue : p.CurrentValue) is { } v and not false) valores.Add($"{rotulo} {Valor(p, v)}");
        }
        if (textos.Count > 0) valores.Add($"alterou {string.Join(", ", textos)}");
        if (e.State == EntityState.Modified) return valores.Count == 0 ? null : $"{nome}: {string.Join(", ", valores)}";
        var verbo = e.State == EntityState.Added ? "incluiu" : "retirou";
        return valores.Count == 0 ? $"{verbo} {nome}" : $"{verbo} {nome}: {string.Join(", ", valores)}";
    }

    private static string Valor(PropertyEntry p, object? v) => (p.Metadata.Name, v) switch
    {
        (_, null) => "vazio",
        ("ReceptorId", int n) => $"RC-{n:00}",
        ("OfertanteId", int n) => $"OF-{n:00}",
        ("LoteId", int n) => $"LT-{n:000}",
        ("CustoCentavos" or "ValorCentavos", int n) => (n / 100m).ToString("C", Regras.PtBr),
        (var campo, int n) when campo.EndsWith('G') => Regras.Kg(n),
        (_, bool b) => b ? "sim" : "não",
        (_, DateTimeOffset d) => Relogio.Local(d).ToString("dd/MM/yyyy HH:mm", Regras.PtBr),
        (_, DateOnly d) => d.ToString("dd/MM/yyyy", Regras.PtBr),
        (_, Enum x) => Escolhas.GetValueOrDefault(x.ToString()) ?? Separar(x.ToString()),
        (_, IFormattable f) => f.ToString(null, Regras.PtBr),
        _ => "alterado",
    };

    private static string Separar(string nome) => Maiusculas().Replace(nome, " $0").ToLower(CultureInfo.InvariantCulture);

    /// <summary>Junta as mudanças de um pedido, contando as repetidas (trinta presenças viram uma linha).</summary>
    public static string? Juntar(IReadOnlyList<string> mudancas)
    {
        if (mudancas.Count == 0) return null;
        var t = string.Join("; ", mudancas.GroupBy(m => m).Select(g => g.Count() == 1 ? g.Key : $"{g.Count()} x {g.Key}"));
        return t.Length <= Limite ? t : t[..Limite] + "…";
    }

    /// <summary>
    /// Cada registro leva um selo calculado com o conteúdo dele e o selo do registro anterior.
    /// Mudar, apagar ou trocar a ordem de um registro antigo faz a conta deixar de fechar dali em diante.
    /// </summary>
    public static string Selar(RegistroAuditoria r, string anterior) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(
            new object?[] { anterior, r.Id, r.Quando.ToUnixTimeSeconds(), r.UsuarioId, r.Acao, r.Alvo, r.Detalhe, r.Caderno }))));

    /// <summary>Começo do selo, curto o bastante para copiar em papel.</summary>
    public static string? Curto(string selo) => selo.Length < 12 ? null : $"{selo[..4]}-{selo[4..8]}-{selo[8..12]}";

    [GeneratedRegex("(?<!^)[A-Z]")] private static partial Regex Maiusculas();
}
