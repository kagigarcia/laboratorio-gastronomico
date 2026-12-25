using System.Collections.Concurrent;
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
        return v > Agora ? v : throw new RegraException($"{rotulo}: escolha um dia e hora no futuro.", campo: campo);
    }

    public DateOnly AteHoje(DateOnly? valor, string campo, string rotulo)
    {
        if (valor is not { } v) throw new RegraException($"{rotulo}: informe a data.", campo: campo);
        return v <= Hoje ? v : throw new RegraException($"{rotulo}: a data não pode estar no futuro.", campo: campo);
    }
}

/// <summary>Quem fez o pedido e em qual caderno está trabalhando.</summary>
public sealed class Contexto(IHttpContextAccessor http)
{
    private ClaimsPrincipal? Pessoa => http.HttpContext?.User is { Identity.IsAuthenticated: true } u ? u : null;
    public int? UsuarioId => Numero(ClaimTypes.NameIdentifier);
    public int? ReceptorId => Numero(AcessoService.ClaimReceptor);
    public bool Coordenacao => Pessoa?.IsInRole(nameof(Perfil.Coordenacao)) == true;
    public string Origem => http.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? "local";

    /// <summary>Caderno de teste (true) ou oficial (false). Tudo o que é lido e gravado pela equipe respeita esta escolha.</summary>
    public bool Simulado { get; set; }

    private int? Numero(string tipo) => int.TryParse(Pessoa?.FindFirstValue(tipo), out var n) ? n : null;
}

public static class BancoExtensoes
{
    public const string ChaveModo = "modo";
    public const string ChaveContato = "contato";

    public static async Task<Modo> ModoAsync(this Banco db, CancellationToken ct) =>
        await db.LerAjusteAsync(ChaveModo, ct) == nameof(Modo.Real) ? Modo.Real : Modo.Demonstracao;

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

    public static void Auditar(this Banco db, Contexto quem, Relogio relogio, string acao, string? alvo = null) =>
        db.Auditoria.Add(new RegistroAuditoria { Quando = relogio.Agora, UsuarioId = quem.UsuarioId, Acao = acao, Alvo = alvo });
}

/// <summary>Limite simples de tentativas, em memória.</summary>
public sealed class LimiteTentativas(TimeProvider tempo)
{
    private readonly ConcurrentDictionary<string, (int Usos, DateTimeOffset Ate)> _usos = new();

    public void Usar(string chave, int maximo, TimeSpan janela)
    {
        var agora = tempo.GetUtcNow();
        if (_usos.Count > 5000)
            foreach (var (k, v) in _usos)
                if (v.Ate < agora) _usos.TryRemove(k, out _);
        var atual = _usos.AddOrUpdate(chave, (1, agora + janela), (_, v) => v.Ate < agora ? (1, agora + janela) : (v.Usos + 1, v.Ate));
        if (atual.Usos > maximo) throw new RegraException("Muitas tentativas. Aguarde alguns minutos e tente de novo.", 429);
    }

    public void Limpar(string chave) => _usos.TryRemove(chave, out _);
}

/// <summary>Código de uso único para criar o primeiro acesso. Vazio quando o sistema já foi configurado.</summary>
public sealed class CodigoInicial { public string? Valor { get; set; } }
