using System.Globalization;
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
        var t = valor?.Trim();
        if (string.IsNullOrEmpty(t)) return null;
        return t.Length <= max ? t : throw new RegraException($"{rotulo}: use no máximo {max} caracteres.", campo: campo);
    }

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

    /// <summary>"  José da SILVA" e "Jose da Silva" são a mesma pessoa nas listas de presença.</summary>
    public static string ChaveNome(string nome)
    {
        var semAcento = nome.Normalize(NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark);
        return Espacos().Replace(string.Concat(semAcento).ToLowerInvariant(), " ").Trim();
    }

    public static string ChaveContato(string contato)
    {
        var t = contato.Trim().ToLowerInvariant();
        if (t.Contains('@')) return t;
        var digitos = string.Concat(t.Where(char.IsAsciiDigit));
        return digitos.Length is 12 or 13 && digitos.StartsWith("55", StringComparison.Ordinal) ? digitos[2..] : digitos;
    }

    public static string Contato(string? valor)
    {
        var t = Texto(valor, "contato", "Contato", 120);
        var valido = t.Contains('@') ? Email().IsMatch(t) : ChaveContato(t).Length is 10 or 11;
        return valido ? t : throw new RegraException("Informe um telefone com DDD ou um e-mail.", campo: "contato");
    }

    public static bool EmailValido(string email) => Email().IsMatch(email);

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

    // ---------- Planilha ----------

    /// <summary>Evita que o Excel interprete texto digitado como fórmula.</summary>
    public static string CelulaCsv(string? valor)
    {
        var t = valor ?? "";
        if (t.Length > 0 && "=+-@\t\r".Contains(t[0])) t = "'" + t;
        return t.IndexOfAny([';', '"', '\n', '\r']) >= 0 ? $"\"{t.Replace("\"", "\"\"")}\"" : t;
    }

    [GeneratedRegex(@"\s+")] private static partial Regex Espacos();
    [GeneratedRegex(@"^[^\s@]+@[^\s@]+\.[^\s@]+$")] private static partial Regex Email();
}
