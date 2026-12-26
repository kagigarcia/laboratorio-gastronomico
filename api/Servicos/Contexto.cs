using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using RedeSolidaria.Dados;
using RedeSolidaria.Dominio;

namespace RedeSolidaria.Servicos;

/// <summary>Data e hora no fuso do projeto, em qualquer servidor.</summary>
public sealed class Relogio(TimeProvider tempo)
{
    private static readonly TimeZoneInfo Fuso = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
    public DateTimeOffset Agora => TimeZoneInfo.ConvertTime(tempo.GetUtcNow(), Fuso);
    public DateOnly Hoje => Dia(tempo.GetUtcNow());
    public static DateOnly Dia(DateTimeOffset instante) => DateOnly.FromDateTime(Local(instante).DateTime);
    public static DateTimeOffset Local(DateTimeOffset instante) => TimeZoneInfo.ConvertTime(instante, Fuso);

    public DateTimeOffset Futuro(DateTimeOffset? valor, string campo, string rotulo)
    {
        if (valor is not { } v) throw new RegraException($"{rotulo}: informe o dia e a hora.", campo: campo);
        return v > Agora ? Perto(v, campo, rotulo) : throw new RegraException($"{rotulo}: escolha um dia e hora no futuro.", campo: campo);
    }

    public DateOnly? Perto(DateOnly? v, string campo, string rotulo) =>
        v is null || Math.Abs(v.Value.Year - Hoje.Year) <= AnosDeFolga ? v : throw new RegraException($"{rotulo}: confira o ano.", campo: campo);

    /// <summary>Um ano digitado errado, como 9999, quebraria as contas de prazo.</summary>
    public DateTimeOffset Perto(DateTimeOffset v, string campo, string rotulo) =>
        Math.Abs(v.UtcDateTime.Year - Agora.Year) <= AnosDeFolga ? v : throw new RegraException($"{rotulo}: confira o ano.", campo: campo);

    private const int AnosDeFolga = 5;

    /// <summary>O papel pode ser impresso antes. Lançar no sistema, só do dia do encontro até 72 horas depois do horário dele.</summary>
    public void ConferirLancamento(DateTimeOffset? data, DateTimeOffset? lancarAte, string encontro = "da oficina")
    {
        if (data is not { } d || Dia(d) > Hoje) throw new RegraException($"O lançamento abre no dia {encontro}.", 409);
        ConferirFimDoPrazo(lancarAte, encontro);
    }

    public void ConferirFimDoPrazo(DateTimeOffset? lancarAte, string encontro = "da oficina")
    {
        if (lancarAte is { } fim && Agora > fim)
            throw new RegraException($"O prazo para lançar terminou em {Quando(fim)}, {Projeto.HorasParaLancar} horas depois {encontro}.", 409);
    }

    public static string Quando(DateTimeOffset d) => Local(d).ToString("dd/MM 'às' H'h'mm", Regras.PtBr).Replace("h00", "h");

    public DateOnly AteHoje(DateOnly? valor, string campo, string rotulo)
    {
        if (valor is not { } v) throw new RegraException($"{rotulo}: informe a data.", campo: campo);
        if (v.Year < Hoje.Year - AnosDeFolga) throw new RegraException($"{rotulo}: confira o ano.", campo: campo);
        return v <= Hoje ? v : throw new RegraException($"{rotulo}: a data não pode estar no futuro.", campo: campo);
    }
}

/// <summary>Demonstração (dados inventados, só neste computador) ou banco de verdade, mesmo que ainda em fase de teste.</summary>
public sealed record Ambiente(bool Demo);

/// <summary>Quem fez o pedido e em qual caderno está trabalhando.</summary>
public sealed class Contexto(IHttpContextAccessor http)
{
    private ClaimsPrincipal? Pessoa => http.HttpContext?.User is { Identity.IsAuthenticated: true } u ? u : null;
    public int? UsuarioId => Numero(ClaimTypes.NameIdentifier);
    public int? ReceptorId => Numero(AcessoService.ClaimReceptor);
    public bool Coordenacao => Pessoa?.IsInRole(nameof(Perfil.Coordenacao)) == true;
    public bool PelaConta => Pessoa?.HasClaim(c => c.Type == AcessoService.ClaimPelaConta) == true;
    public bool Provisoria => Pessoa?.HasClaim(c => c.Type == AcessoService.ClaimProvisoria) == true;
    public string Origem => Rede(http.HttpContext?.Connection.RemoteIpAddress);

    /// <summary>No IPv6, cada casa recebe uma faixa inteira de endereços (/64). Contar um por um deixaria a mesma pessoa tentar para sempre.</summary>
    internal static string Rede(IPAddress? ip)
    {
        if (ip is null) return "local";
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        if (ip.AddressFamily != AddressFamily.InterNetworkV6) return ip.ToString();
        var b = ip.GetAddressBytes();
        Array.Clear(b, 8, 8);
        return $"{new IPAddress(b)}/64";
    }

    /// <summary>Caderno de teste (true) ou oficial (false). Tudo o que é lido e gravado pela equipe respeita esta escolha.</summary>
    public bool Simulado { get => _simulado ?? false; set => _simulado = value; }
    private bool? _simulado;
    /// <summary>Caderno para o histórico. Vazio no site aberto e na área da instituição.</summary>
    public string? Caderno => _simulado is { } s ? s ? "teste" : "oficial" : null;

    private int? Numero(string tipo) => int.TryParse(Pessoa?.FindFirstValue(tipo), out var n) ? n : null;
}

public static class BancoExtensoes
{
    public const string ChaveModo = "modo";
    public const string ChaveContato = "contato";
    public const string ChaveResponsavel = "privacidade.responsavel";
    public const string ChaveBaseLegal = "privacidade.base";
    public const string ChavePrazo = "privacidade.prazo";
    public const string ChaveEncarregado = "privacidade.encarregado";
    public const string ChaveIdadeMinima = "privacidade.idade";
    public const string ChaveVersaoAviso = "privacidade.versao";
    /// <summary>Qual texto do site estava no ar quando o sistema abriu pela última vez (Projeto.VersaoAviso).</summary>
    public const string ChaveTextoDoSite = "privacidade.texto";
    public const string PrefixoPrivacidade = "privacidade.";
    public static string ChaveBaseDe(string publico) => $"{ChaveBaseLegal}.{publico}";
    public static string ChaveGuardaDe(string publico) => $"privacidade.guarda.{publico}";
    public const string ChaveInicio = "projeto.inicio";
    public const string PrefixoMeta = "meta.";

    public static async Task<Modo> ModoAsync(this Banco db, CancellationToken ct) =>
        await db.LerAjusteAsync(ChaveModo, ct) == nameof(Modo.Real) ? Modo.Real : Modo.Demonstracao;

    /// <summary>No banco de verdade, o site só recebe dados de pessoas depois que a escola publica com quem falar sobre eles.</summary>
    public static async Task<bool> RecebeEnviosAsync(this Banco db, Ambiente ambiente, CancellationToken ct) => ambiente.Demo || !string.IsNullOrEmpty(await db.LerAjusteAsync(ChaveContato, ct));

    public static async Task ExigirEnviosAsync(this Banco db, Ambiente ambiente, CancellationToken ct)
    {
        if (!await db.RecebeEnviosAsync(ambiente, ct)) throw new RegraException("O site ainda não está recebendo envios. Volte em breve.", 409);
    }

    /// <summary>Por quantos dias os contatos ficam guardados depois da oficina. Vazio enquanto a escola não decide.</summary>
    public static async Task<int?> PrazoContatosAsync(this Banco db, CancellationToken ct) => int.TryParse(await db.LerAjusteAsync(ChavePrazo, ct), CultureInfo.InvariantCulture, out var n) ? n : null;

    /// <summary>Idade para participar de oficina. Vazio enquanto a escola não decide.</summary>
    public static async Task<int?> IdadeMinimaAsync(this Banco db, CancellationToken ct) => int.TryParse(await db.LerAjusteAsync(ChaveIdadeMinima, ct), CultureInfo.InvariantCulture, out var n) ? n : null;

    /// <summary>Primeiro dia do primeiro mês do projeto.</summary>
    public static async Task<DateOnly> InicioAsync(this Banco db, CancellationToken ct) =>
        DateOnly.TryParseExact($"{await db.LerAjusteAsync(ChaveInicio, ct)}-01", "yyyy-MM-dd", out var d) ? d : Projeto.InicioPadrao;

    /// <summary>Só as metas que a equipe aumentou.</summary>
    public static async Task<Dictionary<string, int>> AlvosAsync(this Banco db, CancellationToken ct) =>
        (await db.Ajustes.AsNoTracking().Where(a => a.Chave.StartsWith(PrefixoMeta)).ToListAsync(ct))
            .Where(a => Projeto.Ajustaveis.ContainsKey(a.Chave[PrefixoMeta.Length..])).ToDictionary(a => a.Chave[PrefixoMeta.Length..], a => int.Parse(a.Valor, CultureInfo.InvariantCulture));

    public static Task<string?> LerAjusteAsync(this Banco db, string chave, CancellationToken ct) =>
        db.Ajustes.Where(a => a.Chave == chave).Select(a => a.Valor).FirstOrDefaultAsync(ct);

    public static async Task GravarAjusteAsync(this Banco db, string chave, string valor, CancellationToken ct)
    {
        var atual = await db.Ajustes.FindAsync([chave], ct);
        if (atual is null) db.Ajustes.Add(new Ajuste { Chave = chave, Valor = valor });
        else atual.Valor = valor;
    }

    public static async Task<T> AcharAsync<T>(this IQueryable<T> consulta, string mensagem, CancellationToken ct) where T : class =>
        await consulta.FirstOrDefaultAsync(ct) ?? throw new RegraException(mensagem, 404);

    public static void Auditar(this Banco db, Contexto quem, Relogio relogio, string acao, string? alvo = null, int? usuarioId = null) =>
        db.Anotar(Registro(quem, relogio, acao, alvo, usuarioId));

    public static Task GravarTrilhaAsync(this Banco db, Contexto quem, Relogio relogio, CancellationToken ct) =>
        db.GravarTrilhaAsync(Registro(quem, relogio, "alterou registros", null, null), ct);

    /// <summary>Registra uma ação que não grava mais nada: consulta a documento, planilha baixada, tentativa recusada.</summary>
    public static async Task AuditarAgoraAsync(this Banco db, Contexto quem, Relogio relogio, string acao, string? alvo, CancellationToken ct)
    {
        await using var t = await db.Database.BeginTransactionAsync(ct);
        db.Auditar(quem, relogio, acao, alvo);
        await db.GravarTrilhaAsync(quem, relogio, ct);
        await t.CommitAsync(ct);
    }

    private static RegistroAuditoria Registro(Contexto quem, Relogio relogio, string acao, string? alvo, int? usuarioId) =>
        new() { Quando = relogio.Agora, UsuarioId = usuarioId ?? quem.UsuarioId, Acao = acao, Alvo = alvo, Caderno = quem.Caderno };
}

/// <summary>Limite simples de tentativas, em memória.</summary>
public sealed class LimiteTentativas(TimeProvider tempo)
{
    private readonly ConcurrentDictionary<string, (int Usos, DateTimeOffset Ate)> _usos = new();

    /// <param name="tentativa">O que escrever no histórico quando o limite é atingido. Só uma vez por janela, para o próprio histórico não virar alvo.</param>
    public void Usar(string chave, int maximo, TimeSpan janela, string? tentativa = null)
    {
        var agora = tempo.GetUtcNow();
        if (_usos.Count > 5000)
            foreach (var (k, v) in _usos)
                if (v.Ate < agora) _usos.TryRemove(k, out _);
        var usos = Contar(chave, janela);
        if (usos > maximo) throw new RegraException("Muitas tentativas. Aguarde alguns minutos e tente de novo.", 429) { Tentativa = usos == maximo + 1 ? tentativa : null };
    }

    /// <summary>Soma mais um e diz quantos já foram, sem recusar.</summary>
    public int Contar(string chave, TimeSpan janela)
    {
        var agora = tempo.GetUtcNow();
        return _usos.AddOrUpdate(chave, (1, agora + janela), (_, v) => v.Ate < agora ? (1, agora + janela) : (v.Usos + 1, v.Ate)).Usos;
    }

    public int Quantos(string chave) => _usos.TryGetValue(chave, out var v) && v.Ate >= tempo.GetUtcNow() ? v.Usos : 0;

    /// <summary>Deu certo: não conta contra quem está na mesma rede.</summary>
    public void Devolver(string chave)
    {
        if (_usos.TryGetValue(chave, out var v) && v.Usos > 0) _usos.TryUpdate(chave, (v.Usos - 1, v.Ate), v);
    }

    public void Limpar(string chave) => _usos.TryRemove(chave, out _);

    /// <summary>Esquece as tentativas de entrar com um e-mail, de todas as redes.</summary>
    public void Esquecer(string email)
    {
        foreach (var chave in _usos.Keys.Where(c => c.EndsWith($":{email}", StringComparison.Ordinal))) Limpar(chave);
    }
}

/// <summary>Código de uso único para criar o primeiro acesso. Vazio quando o sistema já foi configurado.</summary>
public sealed class CodigoInicial { public string? Valor { get; set; } }
