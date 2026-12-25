using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using RedeSolidaria.Dados;
using RedeSolidaria.Demo;
using RedeSolidaria.Dominio;
using RedeSolidaria.Endpoints;
using RedeSolidaria.Middleware;
using RedeSolidaria.Servicos;

// dotnet run            sistema de verdade
// dotnet run -- demo    demonstração, com banco separado e recriado a cada início
// dotnet run -- copia   cópia de segurança do banco
Console.OutputEncoding = System.Text.Encoding.UTF8;
var comando = args.FirstOrDefault() ?? "";
var demo = comando == "demo";
var b = WebApplication.CreateBuilder(args);

var pasta = Path.GetFullPath(b.Configuration["PastaDados"] ?? Path.Combine("..", "dados"), b.Environment.ContentRootPath);
Directory.CreateDirectory(pasta);
var arquivo = Path.Combine(pasta, demo ? "demonstracao.db" : "rede-solidaria.db");
if (comando == "copia") return CopiaDeSeguranca.Fazer(arquivo);
if (b.Configuration["urls"] is null) b.WebHost.UseUrls($"http://localhost:{(demo ? 5081 : 5080)}");

b.Services.AddDbContext<Banco>(o => o.UseSqlite($"Data Source={arquivo}"));
b.Services.AddHttpContextAccessor();
b.Services.AddSingleton(TimeProvider.System).AddSingleton<Relogio>().AddSingleton<LimiteTentativas>().AddSingleton<CodigoInicial>();
b.Services.AddScoped<Contexto>().AddScoped<IAcessoService, AcessoService>().AddScoped<IPublicoService, PublicoService>().AddScoped<IIndicadoresService, IndicadoresService>()
    .AddScoped<IRedeService, RedeService>().AddScoped<ILaboratorioService, LaboratorioService>().AddScoped<IGestaoService, GestaoService>()
    .AddScoped<IAvaliacaoService, AvaliacaoService>().AddScoped<IAnexosService, AnexosService>().AddScoped<IReceitasService, ReceitasService>();

b.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
    o.SerializerOptions.DictionaryKeyPolicy = JsonNamingPolicy.CamelCase;
    o.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
    o.SerializerOptions.AllowDuplicateProperties = false;
});
b.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = true); // Dados ilegíveis passam pela mesma mensagem amigável.
b.WebHost.ConfigureKestrel(k => k.Limits.MaxRequestBodySize = 200_000);
b.Services.AddExceptionHandler<ErrosHandler>();
b.Services.AddProblemDetails(o => o.CustomizeProblemDetails = c => c.ProblemDetails.Detail ??= c.ProblemDetails.Status switch
{
    401 => "Entre com seu acesso para continuar.",
    403 => "Seu perfil não tem acesso a esta ação.",
    404 => "Endereço não encontrado.",
    _ => "Não foi possível atender ao pedido.",
});
b.Services.AddOpenApi();

b.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    o.Cookie.Name = demo ? "rede-demo" : "rede";
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Strict;
    o.ExpireTimeSpan = TimeSpan.FromHours(12);
    o.Events.OnRedirectToLogin = c => { c.Response.StatusCode = StatusCodes.Status401Unauthorized; return Task.CompletedTask; };
    o.Events.OnRedirectToAccessDenied = c => { c.Response.StatusCode = StatusCodes.Status403Forbidden; return Task.CompletedTask; };
    // Senha trocada ou acesso desligado derruba a sessão na hora.
    o.Events.OnValidatePrincipal = async c =>
    {
        var acesso = c.HttpContext.RequestServices.GetRequiredService<IAcessoService>();
        if (!await acesso.SessaoValidaAsync(c.Principal!, c.HttpContext.RequestAborted)) c.RejectPrincipal();
    };
});
b.Services.AddAuthorizationBuilder()
    .AddPolicy("Equipe", p => p.RequireRole(nameof(Perfil.Coordenacao), nameof(Perfil.Equipe)))
    .AddPolicy("Coordenacao", p => p.RequireRole(nameof(Perfil.Coordenacao)))
    .AddPolicy("Receptor", p => p.RequireRole(nameof(Perfil.Receptor)));

var app = b.Build();

app.UseExceptionHandler();
app.Use(async (http, proximo) =>
{
    var h = http.Response.Headers;
    h.ContentSecurityPolicy = "default-src 'self'; img-src 'self' data:; object-src 'none'; base-uri 'none'; frame-ancestors 'none'; form-action 'self'";
    h.XContentTypeOptions = "nosniff";
    h["Referrer-Policy"] = "same-origin";
    if (http.Request.Path.StartsWithSegments("/api"))
    {
        h.CacheControl = "no-store";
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
var equipe = api.MapGroup("/equipe").RequireAuthorization("Equipe").AddEndpointFilter<CadernoFilter>();
equipe.MapRede();
equipe.MapLaboratorio();
equipe.MapGestao();
equipe.MapAnexos();
equipe.MapReceitas();
equipe.MapCoordenacao();
app.MapFallback("/api/{**resto}", () => TypedResults.NotFound());
app.MapFallbackToFile("index.html", new StaticFileOptions { OnPrepareResponse = c => c.Context.Response.Headers.CacheControl = "no-cache" });

using (var escopo = app.Services.CreateScope())
{
    var db = escopo.ServiceProvider.GetRequiredService<Banco>();
    if (demo) await db.Database.EnsureDeletedAsync();
    await db.Database.MigrateAsync();
    if (demo) await Demonstracao.SemearAsync(db, escopo.ServiceProvider.GetRequiredService<Relogio>());
    else if (!await db.Usuarios.AnyAsync()) app.Services.GetRequiredService<CodigoInicial>().Valor = b.Configuration["CodigoInicial"] ?? RandomNumberGenerator.GetHexString(8);
}

app.Lifetime.ApplicationStarted.Register(() =>
{
    var endereco = app.Urls.First();
    Console.WriteLine($"\n  Rede Solidária aberta em {endereco}");
    if (demo)
    {
        Console.WriteLine("  Demonstração com dados inventados, apagados a cada início. Acessos de exemplo:");
        foreach (var (perfil, email, senha) in Demonstracao.Acessos) Console.WriteLine($"    {perfil,-12} {email,-24} {senha}");
    }
    if (app.Services.GetRequiredService<CodigoInicial>().Valor is { } codigo) Console.WriteLine($"  Primeiro acesso: abra {endereco}/configurar e use o código {codigo}");
    Console.WriteLine("  Para fechar, use Ctrl+C.\n");
});
await app.RunAsync();
return 0;

public partial class Program;
