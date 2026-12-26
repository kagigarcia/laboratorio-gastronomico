using System.Net.Http.Headers;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using RedeSolidaria.Contratos;
using RedeSolidaria.Middleware;
using RedeSolidaria.Servicos;

namespace RedeSolidaria.Endpoints;

/// <summary>Entrada com a conta do governo, pelo padrão OpenID Connect. Vale para o Acesso Cidadão e para o Gov.br, só muda a configuração.</summary>
internal static class LoginOficialEndpoints
{
    public const string Esquema = "oficial";
    private const string LigarA = "ligar", Selo = "selo";

    public static AuthenticationBuilder AddLoginOficial(this AuthenticationBuilder a, OpcoesLoginOficial opcoes) => a.AddOpenIdConnect(Esquema, o =>
    {
        (o.Authority, o.ClientId, o.ClientSecret) = (opcoes.Autoridade, opcoes.ClienteId, opcoes.Segredo);
        o.ResponseType = OpenIdConnectResponseType.Code;
        o.ResponseMode = OpenIdConnectResponseMode.Query;
        o.UsePkce = true;
        o.PushedAuthorizationBehavior = PushedAuthorizationBehavior.Disable;
        o.Scope.Clear();
        foreach (var e in opcoes.Escopos.Split(' ', StringSplitOptions.RemoveEmptyEntries)) o.Scope.Add(e);
        (o.CallbackPath, o.SignedOutCallbackPath, o.RemoteSignOutPath) = ("/api/oficial/retorno", "/api/oficial/saida", PathString.Empty);
        // Só interessa a identificação. Nome, e-mail, CPF e credenciais de acesso não são guardados.
        (o.MapInboundClaims, o.SaveTokens, o.GetClaimsFromUserInfoEndpoint) = (false, false, false);
        o.CorrelationCookie.SameSite = o.NonceCookie.SameSite = SameSiteMode.Lax; // A volta do governo é uma navegação comum.
        o.CorrelationCookie.SecurePolicy = o.NonceCookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        o.BackchannelHttpHandler = new SegredoNoCabecalho(opcoes);
        o.Events.OnAuthorizationCodeReceived = c => { c.TokenEndpointRequest!.ClientSecret = null; return Task.CompletedTask; };
        o.Events.OnTicketReceived = async c =>
        {
            c.HandleResponse();
            var itens = c.Properties!.Items;
            var (entrou, destino) = await c.HttpContext.RequestServices.GetRequiredService<ILoginOficialService>().ConcluirAsync(
                c.Principal!.FindFirst("sub"), int.TryParse(itens.TryGetValue(LigarA, out var id) ? id : null, out var n) ? n : null,
                itens.TryGetValue(Selo, out var selo) ? selo : null, c.HttpContext.RequestAborted);
            if (entrou is not null) await c.HttpContext.SignInAsync(AcessoService.Pessoa(entrou, pelaConta: true));
            c.Response.Redirect(destino);
        };
        o.Events.OnAccessDenied = c => { c.HandleResponse(); c.Response.Redirect("/entrar?oficial=cancelado"); return Task.CompletedTask; };
        o.Events.OnRemoteFailure = c =>
        {
            Registrar(c.HttpContext, c.Failure);
            c.HandleResponse();
            c.Response.Redirect("/entrar?oficial=falhou");
            return Task.CompletedTask;
        };
        o.Events.OnRedirectToIdentityProviderForSignOut = c =>
        {
            if (string.IsNullOrEmpty(c.ProtocolMessage.IssuerAddress)) { c.HandleResponse(); c.Response.Redirect("/"); }
            else c.ProtocolMessage.ClientId = opcoes.ClienteId;
            return Task.CompletedTask;
        };
    });

    public static void MapLoginOficial(this RouteGroupBuilder api)
    {
        var g = api.MapGroup("/oficial").WithTags("Login oficial");
        g.MapGet("/entrar", async (HttpContext http, Contexto quem, LimiteTentativas limite) =>
        {
            limite.Usar($"oficial:{quem.Origem}", 100, TimeSpan.FromMinutes(15));
            await IrAsync(http, new() { RedirectUri = "/" });
        }).WithSummary("Leva à página de entrada do governo");
        g.MapPost("/ligar", async (ConfirmarSenhaRequest r, HttpContext http, ILoginOficialService s, CancellationToken ct) =>
            TypedResults.Ok(new PasseResponse(await s.PedirLigacaoAsync(r.Senha, http.User.FindFirst(AcessoService.ClaimSelo)?.Value, ct))))
            .RequireAuthorization("SenhaPropria").WithMetadata(new TransacaoPropria()).WithSummary("Confere a senha e libera a ligação por dois minutos");
        g.MapGet("/ligar", async (string? passe, HttpContext http, Contexto quem, ILoginOficialService s) =>
        {
            var selo = http.User.FindFirst(AcessoService.ClaimSelo)?.Value;
            if (!s.PasseVale(passe, selo)) { http.Response.Redirect("/equipe/ajustes?oficial=falhou"); return; }
            AuthenticationProperties p = new() { RedirectUri = "/" };
            // Quem pediu viaja cifrado e assinado. Na volta, a conta só pode ser ligada a esta mesma pessoa.
            (p.Items[LigarA], p.Items[Selo]) = (quem.UsuarioId.ToString(), selo);
            await IrAsync(http, p);
        }).RequireAuthorization("SenhaPropria").WithSummary("Liga a conta do governo ao acesso de quem está no sistema");
        g.MapGet("/sair", async (HttpContext http, ILoginOficialService s, CancellationToken ct) =>
        {
            await s.SairAsync(ct);
            await http.SignOutAsync();
            try { await http.SignOutAsync(Esquema, new() { RedirectUri = "/" }); }
            catch (Exception e) when (e is InvalidOperationException or HttpRequestException) { Registrar(http, e); http.Response.Redirect("/"); }
        }).WithSummary("Sai daqui e da conta do governo");
        g.MapDelete("", async (ILoginOficialService s, CancellationToken ct) => { await s.DesligarAsync(ct); return TypedResults.NoContent(); })
            .RequireAuthorization().WithSummary("Desliga a conta do governo do próprio acesso");
    }

    private static async Task IrAsync(HttpContext http, AuthenticationProperties p)
    {
        try { await http.ChallengeAsync(Esquema, p); }
        catch (Exception e) when (e is InvalidOperationException or HttpRequestException)
        {
            Registrar(http, e); // O serviço do governo está fora do ar. Entrar com e-mail e senha continua funcionando.
            http.Response.Redirect("/entrar?oficial=fora");
        }
    }

    private static void Registrar(HttpContext http, Exception? e) =>
        http.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("RedeSolidaria.LoginOficial").LogWarning(e, "O login oficial não foi concluído.");

    /// <summary>O Gov.br só aceita o segredo no cabeçalho. A única chamada com POST é a troca do código.</summary>
    internal sealed class SegredoNoCabecalho(OpcoesLoginOficial o) : DelegatingHandler(new HttpClientHandler())
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage pedido, CancellationToken ct)
        {
            if (pedido.Method == HttpMethod.Post)
                pedido.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{Uri.EscapeDataString(o.ClienteId!)}:{Uri.EscapeDataString(o.Segredo!)}")));
            return base.SendAsync(pedido, ct);
        }
    }
}
