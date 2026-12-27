using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace RedeSolidaria.Dominio;

public sealed record Seguranca(NivelSeguranca Nivel, string Texto);

/// <summary>Regras do projeto, sem acesso a banco nem a rede. Pesos sempre em gramas inteiros.</summary>
public static partial class Regras
{
    private const int PesoMaximo = 5_000_000;
    public static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    public static string Kg(int gramas) => $"{(gramas / 1000m).ToString("#,##0.0##", PtBr)} kg";

    // ---------- Leitura de campos ----------

    public static string Texto(string? valor, string campo, string rotulo, int max = 200) =>
        Opcional(valor, campo, rotulo, max) ?? throw new RegraException($"{rotulo}: preencha este campo.", campo: campo);

    public static string? Opcional(string? valor, string campo, string rotulo, int max = 200)
    {
        // Letras invisíveis permitiriam repetir um nome ou deixar um campo vazio parecendo preenchido.
        var t = valor is null ? null : string.Concat(valor.Where(c => c is '\n' or '\t' || !Invisivel(c))).Trim();
        if (string.IsNullOrEmpty(t)) return null;
        return t.Length <= max ? t : throw new RegraException($"{rotulo}: use no máximo {max} caracteres.", campo: campo);
    }

    private static bool Invisivel(char c) => char.IsControl(c) || char.GetUnicodeCategory(c) is UnicodeCategory.Format or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator || c is '\u3164' or '\ufffe' or '\uffff';

    public static T Escolha<T>(T? valor, string campo, string rotulo) where T : struct, Enum =>
        valor is { } v && Enum.IsDefined(v) ? v : throw new RegraException($"{rotulo}: escolha uma opção.", campo: campo);

    public static int Peso(int? gramas, string campo, string rotulo, bool zero = false)
    {
        if (gramas is not { } g) throw new RegraException($"{rotulo}: informe o peso.", campo: campo);
        if (g < 0 || (g == 0 && !zero)) throw new RegraException($"{rotulo}: o peso precisa ser maior que zero.", campo: campo);
        return g <= PesoMaximo ? g : throw new RegraException($"{rotulo}: peso acima do limite do piloto. Confira a unidade.", campo: campo);
    }

    public static double? Medida(double? valor, string campo, string rotulo, double max) => valor switch
    {
        null => null,
        >= 0 when valor <= max => valor,
        _ => throw new RegraException($"{rotulo}: use um valor entre 0 e {max.ToString(PtBr)}.", campo: campo),
    };

    public static int? Inteiro(int? valor, string campo, string rotulo) =>
        valor is null or > 0 ? valor : throw new RegraException($"{rotulo}: use um número maior que zero.", campo: campo);

    // ---------- Pessoas ----------

    /// <summary>Fica no lugar do nome de quem pediu para apagar os dados.</summary>
    public const string DadosApagados = "[dados apagados]";

    // Sem letras e números que se confundem quando alguém dita ou copia à mão.
    private const string Alfabeto = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
    /// <summary>Código aleatório para links públicos.</summary>
    public static string NovoCodigo(int tamanho) => RandomNumberGenerator.GetString(Alfabeto, tamanho);

    /// <summary>"  José da SILVA" e "Jose da Silva" são a mesma pessoa nas listas de presença.</summary>
    public static string ChaveNome(string nome)
    {
        // U+FFFE não é letra, e a separação dos acentos falha com ele.
        var semAcento = nome.Replace("\ufffe", "").Normalize(NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark);
        return Espacos().Replace(string.Concat(semAcento).ToLowerInvariant(), " ").Trim();
    }

    public static string ChaveContato(string contato)
    {
        var t = contato.Trim().ToLowerInvariant();
        if (t.Contains('@')) return t;
        var digitos = string.Concat(t.Where(char.IsAsciiDigit));
        return digitos.Length is 12 or 13 && digitos.StartsWith("55", StringComparison.Ordinal) ? digitos[2..] : digitos;
    }

    public static string Contato(string? valor, string campo = "contato", string rotulo = "Contato")
    {
        var t = Texto(valor, campo, rotulo, 120);
        var valido = t.Contains('@') ? Email().IsMatch(t) : ChaveContato(t).Length is 10 or 11;
        return valido ? t : throw new RegraException($"{rotulo}: informe um telefone com DDD ou um e-mail.", campo: campo);
    }

    public static bool EmailValido(string email) => Email().IsMatch(email);

    // ---------- Caixa com vários produtos ----------

    private const int ProdutosPorCaixa = 15;

    /// <summary>Produtos de uma caixa, sem repetição. Um só produto é uma doação comum e devolve lista vazia.</summary>
    public static List<string> Caixa(IReadOnlyList<string?>? produtos)
    {
        var l = (produtos ?? []).Select(p => Opcional(p, "produtos", "Produtos da caixa", 60)).OfType<string>().DistinctBy(ChaveNome).ToList();
        if (l.Count > ProdutosPorCaixa) throw new RegraException($"Coloque no máximo {ProdutosPorCaixa} produtos por caixa.", campo: "produtos");
        return l.Count > 1 ? l : [];
    }

    /// <summary>"Caixa com banana, tomate e cenoura" ou, se for longa, "Caixa com banana, tomate, cenoura e mais 4".</summary>
    public static string NomeDaCaixa(IReadOnlyList<string> produtos)
    {
        var nomes = produtos.Select(p => p.ToLower(PtBr)).ToList();
        return nomes.Count <= 4 ? $"Caixa com {string.Join(", ", nomes[..^1])} e {nomes[^1]}" : $"Caixa com {string.Join(", ", nomes[..3])} e mais {nomes.Count - 3}";
    }

    // ---------- Triagem ----------

    public static void ValidarTriagem(int recebidoG, IReadOnlyCollection<string> criterios, int aprovadoG, int recusadoG, string? motivo, Destino? destino)
    {
        if (aprovadoG + recusadoG != recebidoG)
            throw new RegraException($"Aprovado e recusado precisam somar o peso recebido ({Kg(recebidoG)}).", campo: "aprovadoG");
        var faltam = Projeto.Criterios.Where(c => !criterios.Contains(c.Id)).Select(c => c.Nome.ToLowerInvariant()).ToList();
        if (aprovadoG > 0 && faltam.Count > 0)
            throw new RegraException($"Não é possível aprovar peso sem todos os critérios de aceite. Falta: {string.Join(", ", faltam)}.", campo: "criterios");
        if (recusadoG > 0 && motivo is null) throw new RegraException("Informe o motivo da recusa.", campo: "motivoRecusa");
        if (aprovadoG > 0 && destino is null) throw new RegraException("Escolha o destino: doação ou uso na cozinha.", campo: "destino");
    }

    // ---------- Segurança dos ensaios ----------

    /// <summary>Situação pelas medições registradas, com os limites da documentação de embasamento.</summary>
    public static Seguranca AvaliarSeguranca(Familia familia, double? ph, double? umidade, double? atividadeAgua) => familia switch
    {
        Familia.Conservas or Familia.Fermentados => ph switch
        {
            null => new(NivelSeguranca.Atencao, "pH não medido: não é estável. Só consumo imediato ou geladeira, em aula."),
            > Projeto.PhMaximo => new(NivelSeguranca.NaoServir, "pH acima de 4,5: não servir nem armazenar."),
            _ => new(NivelSeguranca.Ok, "pH até 4,5. Uso alimentar público só com validação técnica."),
        },
        Familia.Farinhas or Familia.Snacks when umidade is null && atividadeAgua is null =>
            new(NivelSeguranca.Atencao, "Sem medição de umidade ou de atividade de água: estabilidade não comprovada."),
        Familia.Farinhas or Familia.Snacks when umidade > Projeto.UmidadeMaxima || atividadeAgua > Projeto.AtividadeAguaMaxima =>
            new(NivelSeguranca.NaoServir, "Umidade acima de 10% ou atividade de água acima de 0,60: não armazenar como seco."),
        Familia.Farinhas or Familia.Snacks => new(NivelSeguranca.Ok, "Secagem dentro do controle. Embalar seco e fechado."),
        _ => new(NivelSeguranca.Atencao, "Molho: consumo imediato ou refrigerado, salvo acidificação validada."),
    };

    /// <summary>Só avança o que tem controle medido e atingido. Molho depende só da validação técnica.</summary>
    public static void ExigirSeguranca(Familia familia, Seguranca s)
    {
        if (s.Nivel == NivelSeguranca.NaoServir || (s.Nivel == NivelSeguranca.Atencao && familia != Familia.Molhos))
            throw new RegraException($"Este protótipo só pode ser educativo. {s.Texto}", campo: "uso");
    }

    // ---------- Arquivos ----------

    public const string Pdf = "application/pdf";

    /// <summary>Reconhece o arquivo pelo conteúdo; o nome e o tipo informados pelo navegador não valem.</summary>
    public static (string Formato, string Extensao)? FormatoDoArquivo(ReadOnlySpan<byte> b) =>
        b.StartsWith("%PDF-"u8) ? (Pdf, ".pdf")
        : b.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]) ? ("image/jpeg", ".jpg")
        : b.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]) ? ("image/png", ".png")
        : b.Length > 12 && b.StartsWith("RIFF"u8) && b[8..12].SequenceEqual("WEBP"u8) ? ("image/webp", ".webp")
        : null;

    /// <summary>Nome só para mostrar e baixar, com a extensão do conteúdo real.</summary>
    public static string NomeDeArquivo(string? nome, string extensao)
    {
        var ultimo = (nome ?? "").Split('/', '\\')[^1];
        var ponto = ultimo.LastIndexOf('.');
        var limpo = string.Concat((ponto > 0 ? ultimo[..ponto] : ultimo).Where(c => !Invisivel(c) && !"<>:\"|?*".Contains(c))).Trim();
        if (limpo.Length > 80) limpo = limpo[..80].Trim();
        return (limpo.Length == 0 ? "arquivo" : limpo) + extensao;
    }

    // ---------- Planilha ----------

    /// <summary>Evita que o Excel interprete texto digitado como fórmula.</summary>
    public static string CelulaCsv(string? valor)
    {
        var t = valor ?? "";
        if (t.Length > 0 && "=+-@\t\r".Contains(t[0])) t = "'" + t;
        return t.IndexOfAny([';', '"', '\n', '\r']) >= 0 ? $"\"{t.Replace("\"", "\"\"")}\"" : t;
    }

    [GeneratedRegex(@"\s+")] private static partial Regex Espacos();
    // Sem ? & = , ; % e aspas: em um link de e-mail, eles acrescentariam destinatários ou texto.
    [GeneratedRegex(@"^[\p{L}\p{N}.!#$'*+/^_`{|}~-]+@[\p{L}\p{N}-]+(\.[\p{L}\p{N}-]+)+$")] private static partial Regex Email();
}
