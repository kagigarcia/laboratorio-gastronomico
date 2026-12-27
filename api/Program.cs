using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HostFiltering;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using RedeSolidaria.Dados;
using RedeSolidaria.Demo;
using RedeSolidaria.Dominio;
using RedeSolidaria.Endpoints;
using RedeSolidaria.Middleware;
using RedeSolidaria.Servicos;

// dotnet run                          sistema de verdade
// dotnet run -- demo                  demonstração, com banco separado e recriado a cada início. Só abre neste computador, a não ser com LinkDeTeste
// dotnet run -- copia [pasta]         cópia de segurança do banco
// dotnet run -- restaurar arquivo     volta para uma cópia, com o sistema fechado
// dotnet run -- nova-senha e-mail     senha provisória para quem esqueceu a sua e não tem outra pessoa da coordenação para pedir
Console.OutputEncoding = System.Text.Encoding.UTF8;
var comando = args.FirstOrDefault() ?? "";
var demo = comando == "demo";
var b = WebApplication.CreateBuilder(args);

var pasta = Path.GetFullPath(b.Configuration["PastaDados"] ?? Path.Combine("..", "dados"), b.Environment.ContentRootPath);
Directory.CreateDirectory(pasta);
var arquivo = Path.Combine(pasta, demo ? "demonstracao.db" : "rede-solidaria.db");
if (comando == "copia") return CopiaDeSeguranca.Fazer(arquivo, args.ElementAtOrDefault(1));
if (comando == "restaurar") return CopiaDeSeguranca.Restaurar(arquivo, args.ElementAtOrDefault(1));
if (b.Configuration["urls"] is null) b.WebHost.UseUrls($"http://localhost:{(demo ? 5081 : 5080)}");

// Endereço do sistema na internet, como https://rede.escola.gov.br. Vazio, ele só atende a este computador.
// A demonstração tem o dela, temporário e com outro nome: ligar um nunca abre o outro.
Uri? publico = null;
var chavePublica = demo ? "LinkDeTeste" : "EnderecoPublico";
if (b.Configuration[chavePublica] is { Length: > 0 } enderecoPublico
    && !(Uri.TryCreate(enderecoPublico, UriKind.Absolute, out publico) && publico.Scheme == Uri.UriSchemeHttps))
{
    Console.Error.WriteLine($"{chavePublica} precisa ser um endereço completo, começando com https://.");
    return 1;
}
string[] daqui = ["localhost", "127.0.0.1", "[::1]"];
b.Services.Configure<HostFilteringOptions>(o => o.AllowedHosts = publico is null ? daqui : [.. daqui, publico.Host]);

// As chaves que protegem o cookie de entrada ficam junto do banco, separadas das da demonstração.
var chaves = b.Services.AddDataProtection().SetApplicationName(demo ? "rede-solidaria-demo" : "rede-solidaria").PersistKeysToFileSystem(Directory.CreateDirectory(Path.Combine(pasta, demo ? "chaves-demo" : "chaves")));
if (OperatingSystem.IsWindows()) chaves.ProtectKeysWithDpapi();

b.Services.AddDbContext<Banco>(o => o.UseSqlite($"Data Source={arquivo}").AddInterceptors(new ApagarDeVerdade()));
b.Services.AddHttpContextAccessor().AddSingleton(new Ambiente(demo));
b.Services.AddSingleton(TimeProvider.System).AddSingleton<Relogio>().AddSingleton<LimiteTentativas>().AddSingleton<CodigoInicial>();
b.Services.AddScoped<Contexto>().AddScoped<IAcessoService, AcessoService>().AddScoped<IPublicoService, PublicoService>().AddScoped<IIndicadoresService, IndicadoresService>()
    .AddScoped<IRedeService, RedeService>().AddScoped<ILaboratorioService, LaboratorioService>().AddScoped<IGestaoService, GestaoService>()
    .AddScoped<IAvaliacaoService, AvaliacaoService>().AddScoped<IAnexosService, AnexosService>().AddScoped<IReceitasService, ReceitasService>().AddScoped<IAuditoriaService, AuditoriaService>().AddScoped<IIntegrantesService, IntegrantesService>()
    .AddScoped<IRoteiroService, RoteiroService>().AddScoped<ISaborService, SaborService>().AddScoped<IEncerramentoService, EncerramentoService>().AddScoped<IDadosPessoaisService, DadosPessoaisService>()
    .AddScoped<IPendenciasService, PendenciasService>().AddScoped<IAvisoService, AvisoService>();

b.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
    o.SerializerOptions.DictionaryKeyPolicy = JsonNamingPolicy.CamelCase;
    o.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
    o.SerializerOptions.AllowDuplicateProperties = false;
});
b.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = true); // Dados ilegíveis passam pela mesma mensagem amigável.
b.WebHost.ConfigureKestrel(k => (k.Limits.MaxRequestBodySize, k.AddServerHeader) = (200_000, false));
// Na hospedagem, o programa que cuida do HTTPS fica na mesma máquina e informa o endereço real de quem acessa. De qualquer outro lugar, essa informação é ignorada.
b.Services.Configure<ForwardedHeadersOptions>(o => o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);
b.Services.AddHsts(o => o.MaxAge = TimeSpan.FromDays(180));
b.Services.AddExceptionHandler<ErrosHandler>();
b.Services.AddProblemDetails(o => o.CustomizeProblemDetails = c => c.ProblemDetails.Detail ??= c.ProblemDetails.Status switch
{
    401 => "Entre com seu acesso para continuar.",
    403 => "Seu perfil não tem acesso a esta ação.",
    404 => "Endereço não encontrado.",
    _ => "Não foi possível atender ao pedido.",
});
b.Services.AddOpenApi();

var oficial = b.Configuration.GetSection("LoginOficial").Get<OpcoesLoginOficial>() ?? new();
b.Services.AddSingleton(oficial).AddSingleton(new ChaveLoginOficial(Path.Combine(pasta, "login-oficial.chave"))).AddScoped<ILoginOficialService, LoginOficialService>();
var autenticacao = b.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    o.Cookie.Name = demo ? "rede-demo" : "rede";
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Strict;
    // Computador da escola é de muita gente: duas horas sem uso encerram a sessão, e doze horas encerram de qualquer jeito.
    o.ExpireTimeSpan = TimeSpan.FromHours(2);
    o.Events.OnSigningIn = c => { c.Properties.Items["inicio"] = DateTimeOffset.UtcNow.ToString("O"); return Task.CompletedTask; };
    o.Events.OnRedirectToLogin = c => { c.Response.StatusCode = StatusCodes.Status401Unauthorized; return Task.CompletedTask; };
    o.Events.OnRedirectToAccessDenied = async c =>
    {
        c.Response.StatusCode = StatusCodes.Status403Forbidden;
        // As telas não oferecem o que o perfil não pode fazer. Se alguém pediu mesmo assim, fica no histórico.
        var s = c.HttpContext.RequestServices;
        s.GetRequiredService<LimiteTentativas>().Usar($"negado:{c.HttpContext.User.Identity?.Name}", 60, TimeSpan.FromHours(1));
        await s.GetRequiredService<Banco>().AuditarAgoraAsync(s.GetRequiredService<Contexto>(), s.GetRequiredService<Relogio>(), "tentou uma ação sem permissão", $"{c.Request.Method} {c.Request.Path}", c.HttpContext.RequestAborted);
    };
    // A tela da instituição se atualiza sozinha. Uma tela esquecida aberta não pode renovar a sessão de quem já foi embora.
    o.Events.OnCheckSlidingExpiration = c =>
    {
        if (HttpMethods.IsGet(c.Request.Method) && c.Request.Path == "/api/receptor") c.ShouldRenew = false;
        return Task.CompletedTask;
    };
    // Senha trocada ou acesso desligado derruba a sessão na hora.
    o.Events.OnValidatePrincipal = async c =>
    {
        var acesso = c.HttpContext.RequestServices.GetRequiredService<IAcessoService>();
        var longa = !(c.Properties.Items.TryGetValue("inicio", out var inicio) && DateTimeOffset.TryParse(inicio, out var desde) && DateTimeOffset.UtcNow - desde < TimeSpan.FromHours(12));
        if (longa || !await acesso.SessaoValidaAsync(c.Principal!, c.HttpContext.RequestAborted)) c.RejectPrincipal();
    };
});
if (oficial.Ligado) autenticacao.AddLoginOficial(oficial);
// Quem entrou com senha provisória só alcança a troca de senha e a saída.
static bool SenhaPropria(Microsoft.AspNetCore.Authorization.AuthorizationHandlerContext c) => !c.User.HasClaim(x => x.Type == AcessoService.ClaimProvisoria);
b.Services.AddAuthorizationBuilder()
    .AddPolicy("SenhaPropria", p => p.RequireAuthenticatedUser().RequireAssertion(SenhaPropria))
    .AddPolicy("Equipe", p => p.RequireRole(nameof(Perfil.Coordenacao), nameof(Perfil.Equipe)).RequireAssertion(SenhaPropria))
    .AddPolicy("Coordenacao", p => p.RequireRole(nameof(Perfil.Coordenacao)).RequireAssertion(SenhaPropria))
    .AddPolicy("Receptor", p => p.RequireRole(nameof(Perfil.Receptor)).RequireAssertion(SenhaPropria));

b.Services.Insert(0, ServiceDescriptor.Singleton<IStartupFilter>(new QuemAcessa()));
var app = b.Build();

app.UseForwardedHeaders();
// Escritos na hora do envio, para valerem também nas respostas de erro, que limpam os cabeçalhos.
app.Use((http, proximo) =>
{
    http.Response.OnStarting(() =>
    {
        var h = http.Response.Headers;
        h.ContentSecurityPolicy = "default-src 'self'; img-src 'self' data:; object-src 'none'; base-uri 'none'; frame-ancestors 'none'; form-action 'self'";
        h.XContentTypeOptions = "nosniff";
        h["Referrer-Policy"] = "same-origin";
        h["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=(), usb=()";
        h["Cross-Origin-Opener-Policy"] = "same-origin";
        h["Cross-Origin-Resource-Policy"] = "same-origin";
        if (http.Request.Path.StartsWithSegments("/api")) h.CacheControl = "no-store";
        if (demo) h["X-Robots-Tag"] = "noindex, nofollow"; // Dado inventado não é para aparecer em busca.
        return Task.CompletedTask;
    });
    return proximo(http);
});
app.UseExceptionHandler();
app.UseHsts();
var direto = b.Configuration.GetValue<bool>("SemServidorDeEntrada");
app.Use(async (http, proximo) =>
{
    var deFora = http.Connection.RemoteIpAddress is { } ip && !IPAddress.IsLoopback(ip);
    var pelaInternet = publico is not null && http.Request.Host.Host.Equals(publico.Host, StringComparison.OrdinalIgnoreCase);
    // O endereço de quem acessa é conhecido quando o servidor de entrada avisou ou quando não há um: a pessoa chega direto, como no IIS com o sistema dentro dele.
    // O segundo caso só vale se a instalação disser. Um balanceador em outra máquina parece igual e faria todo mundo dividir o mesmo limite de tentativas.
    var conhecido = QuemAcessa.Avisado(http) || (direto && deFora && !http.Request.Headers.ContainsKey(ForwardedHeadersDefaults.XForwardedForHeaderName));
    var recusa = (demo, deFora) switch
    {
        // Os acessos da demonstração estão escritos no projeto: ela só abre para outras pessoas pelo link de teste, que sorteia as senhas.
        (true, true) when publico is null => "A demonstração só abre no computador onde ela está ligada.",
        // Fora deste computador, senha e contato só viajam protegidos.
        (_, true) when !http.Request.IsHttps => "Por segurança, este sistema só abre pela internet com https:// no endereço.",
        // Sem estes dois avisos do servidor de entrada, todo mundo pareceria estar neste computador, e o cookie iria sem proteção.
        _ when pelaInternet && !(http.Request.IsHttps && conhecido) => "O servidor de entrada não está informando o endereço de quem acessa (X-Forwarded-For e X-Forwarded-Proto). Veja “Hospedar” no README.",
        _ => null,
    };
    if (recusa is not null)
    {
        http.Response.StatusCode = StatusCodes.Status400BadRequest;
        http.Response.ContentType = "text/plain; charset=utf-8";
        await http.Response.WriteAsync(recusa);
        return;
    }
    if (http.Request.Path.StartsWithSegments("/api"))
    {
        // Pedido de outro site não altera dados aqui (além do cookie SameSite=Strict).
        if (!HttpMethods.IsGet(http.Request.Method) && http.Request.Headers.Origin.ToString() is { Length: > 0 } origem
            && !(Uri.TryCreate(origem, UriKind.Absolute, out var u) && u.Authority == http.Request.Host.Value))
            throw new RegraException("Origem não autorizada.", 403);
    }
    await proximo();
});
app.UseWhen(c => c.Request.Path.StartsWithSegments("/api"), api => api.UseStatusCodePages());
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = c => c.Context.Response.Headers.CacheControl = c.Context.Request.Path.StartsWithSegments("/assets") ? "public, max-age=31536000, immutable" : "no-cache",
});
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment()) app.MapOpenApi();
var api = app.MapGroup("/api").AddEndpointFilter<GravacaoFilter>();
api.MapSite();
api.MapReceptor();
if (oficial.Ligado) api.MapLoginOficial();
var equipe = api.MapGroup("/equipe").RequireAuthorization("Equipe").AddEndpointFilter<CadernoFilter>();
equipe.MapRede();
equipe.MapLaboratorio();
equipe.MapGestao();
equipe.MapAnexos();
equipe.MapReceitas();
equipe.MapRoteiro();
equipe.MapSabor();
equipe.MapEncerramento();
equipe.MapCoordenacao();
app.MapFallback("/api/{**resto}", () => TypedResults.NotFound());
app.MapFallbackToFile("index.html", new StaticFileOptions { OnPrepareResponse = c => c.Context.Response.Headers.CacheControl = "no-cache" });

var acessos = Demonstracao.Acessos(sortear: publico is not null);
using (var escopo = app.Services.CreateScope())
{
    var db = escopo.ServiceProvider.GetRequiredService<Banco>();
    if (demo) await db.Database.EnsureDeletedAsync();
    await db.Database.MigrateAsync();
    if (!demo) await db.LimparRestosAntigosAsync(CancellationToken.None);
    await escopo.ServiceProvider.GetRequiredService<IAvisoService>().AcompanharTextoDoSiteAsync(Projeto.VersaoAviso, CancellationToken.None);
    if (comando == "nova-senha")
    {
        Console.WriteLine(await escopo.ServiceProvider.GetRequiredService<IAcessoService>().NovaSenhaPeloServidorAsync(args.ElementAtOrDefault(1), CancellationToken.None));
        return 0;
    }
    if (demo) await Demonstracao.SemearAsync(db, escopo.ServiceProvider.GetRequiredService<Relogio>(), acessos);
    else if (!await db.Usuarios.AnyAsync()) app.Services.GetRequiredService<CodigoInicial>().Valor = b.Configuration["CodigoInicial"] ?? RandomNumberGenerator.GetHexString(8);
}

app.Lifetime.ApplicationStarted.Register(() =>
{
    var endereco = demo && publico is not null ? publico.GetLeftPart(UriPartial.Authority) : app.Urls.First();
    Console.WriteLine($"\n  Rede Solidária aberta em {endereco}");
    if (demo)
    {
        Console.WriteLine("  Demonstração com dados inventados, apagados a cada início. Acessos de exemplo:");
        foreach (var (perfil, email, senha) in acessos) Console.WriteLine($"    {perfil,-12} {email,-24} {senha}");
    }
    if (app.Services.GetRequiredService<CodigoInicial>().Valor is { } codigo) Console.WriteLine($"  Primeiro acesso: abra {endereco}/configurar e use o código {codigo}");
    Console.WriteLine("  Para fechar, use Ctrl+C.\n");
});
await app.RunAsync();
return 0;

public partial class Program;
