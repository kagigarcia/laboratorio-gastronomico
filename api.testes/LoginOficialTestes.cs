using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Web;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace RedeSolidaria.Testes;

/// <summary>Um serviço de login de mentira, com as mesmas regras do Acesso Cidadão e do Gov.br: código, PKCE, nonce e segredo no cabeçalho.</summary>
internal sealed class GovernoFalso : HttpMessageHandler
{
    public const string Endereco = "https://login.teste", Cliente = "rede", Segredo = "segredo de teste";
    private readonly RsaSecurityKey _chave = new(RSA.Create(2048)) { KeyId = "k1" };
    private readonly Dictionary<string, (string Cidadao, string Nonce, string Desafio, string Retorno)> _codigos = [];
    public bool ForaDoAr { get; set; }

    /// <summary>A pessoa se identifica no governo. Devolve o endereço para onde o navegador dela volta.</summary>
    public string Identificar(Uri pedido, string cidadao, string? nonce = null)
    {
        var q = HttpUtility.ParseQueryString(pedido.Query);
        Assert.Equal(("code", "S256", Cliente, "openid profile"), (q["response_type"], q["code_challenge_method"], q["client_id"], q["scope"]));
        var codigo = Guid.NewGuid().ToString("N");
        _codigos[codigo] = (cidadao, nonce ?? q["nonce"]!, q["code_challenge"]!, q["redirect_uri"]!);
        return $"{q["redirect_uri"]}?code={codigo}&state={Uri.EscapeDataString(q["state"]!)}";
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage p, CancellationToken ct)
    {
        if (ForaDoAr) throw new HttpRequestException("fora do ar");
        object resposta = p.RequestUri!.AbsolutePath switch
        {
            "/.well-known/openid-configuration" => new { issuer = Endereco, authorization_endpoint = $"{Endereco}/entrar", token_endpoint = $"{Endereco}/token", jwks_uri = $"{Endereco}/chaves", end_session_endpoint = $"{Endereco}/sair" },
            "/chaves" => new { keys = new[] { new { kty = "RSA", use = "sig", kid = "k1", alg = "RS256", n = Base64UrlEncoder.Encode(_chave.Rsa.ExportParameters(false).Modulus), e = Base64UrlEncoder.Encode(_chave.Rsa.ExportParameters(false).Exponent) } } },
            "/token" => Trocar(p.Headers.Authorization, HttpUtility.ParseQueryString(await p.Content!.ReadAsStringAsync(ct))),
            _ => throw new InvalidOperationException(p.RequestUri.ToString()),
        };
        return new(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(resposta), Encoding.UTF8, "application/json") };
    }

    private object Trocar(AuthenticationHeaderValue? quem, System.Collections.Specialized.NameValueCollection f)
    {
        Assert.Equal($"{Cliente}:{Uri.EscapeDataString(Segredo)}", Encoding.UTF8.GetString(Convert.FromBase64String(quem!.Parameter!)));
        Assert.Null(f["client_secret"]);
        Assert.True(_codigos.Remove(f["code"]!, out var c), "código usado duas vezes");
        Assert.Equal(c.Retorno, f["redirect_uri"]);
        Assert.Equal(c.Desafio, Base64UrlEncoder.Encode(SHA256.HashData(Encoding.ASCII.GetBytes(f["code_verifier"]!))));
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Endereco, Audience = Cliente, Expires = DateTime.UtcNow.AddMinutes(5), SigningCredentials = new(_chave, SecurityAlgorithms.RsaSha256),
            Claims = new Dictionary<string, object> { ["sub"] = c.Cidadao, ["nonce"] = c.Nonce, ["name"] = "Nome Que Não Pode Ficar" },
        });
        return new { access_token = "a", token_type = "Bearer", expires_in = 300, id_token = token };
    }
}

public class LoginOficialTestes
{
    private const string Cpf = "12345678909";
    private readonly GovernoFalso _governo = new();

    private Sistema Ligado() => new()
    {
        Mais = b => b.UseSetting("LoginOficial:Nome", "Acesso Cidadão").UseSetting("LoginOficial:Autoridade", GovernoFalso.Endereco).UseSetting("LoginOficial:ClienteId", GovernoFalso.Cliente).UseSetting("LoginOficial:Segredo", GovernoFalso.Segredo)
            .ConfigureTestServices(s => s.Configure<OpenIdConnectOptions>("oficial", o => ((DelegatingHandler)o.BackchannelHttpHandler!).InnerHandler = _governo)),
    };

    private static async Task<string> Para(Sistema s, string pessoa, string endereco)
    {
        var r = await s.Como(pessoa).GetAsync(endereco);
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        return r.Headers.Location!.OriginalString;
    }

    private async Task<string> Completar(Sistema s, string pessoa, string rota, string cidadao, string? nonce = null) =>
        await Para(s, pessoa, _governo.Identificar(new(await Para(s, pessoa, rota == "ligar" ? await ComPasse(s, pessoa) : $"/api/oficial/{rota}")), cidadao, nonce));

    /// <summary>Quem quer ligar a conta confirma a senha antes.</summary>
    private static async Task<string> ComPasse(Sistema s, string pessoa) =>
        $"/api/oficial/ligar?passe={Uri.EscapeDataString((await s.Ok(pessoa, "POST", "/oficial/ligar", new { senha = pessoa == "coord" ? Sistema.SenhaCoord : Sistema.SenhaEquipe })).GetProperty("passe").GetString()!)}";

    [Fact]
    public async Task Sem_credencial_nao_existe_botao_nem_rota()
    {
        await using var s = await new Sistema().Pronto(real: false);
        Assert.Equal(JsonValueKind.Null, (await s.Ok("publico", "GET", "/site")).GetProperty("loginOficial").ValueKind);
        Assert.Equal(HttpStatusCode.NotFound, (await s.Pedir("publico", "GET", "/oficial/entrar")).StatusCode);
    }

    [Fact]
    public async Task Liga_a_conta_uma_vez_e_depois_entra_sem_senha()
    {
        await using var s = await Ligado().Pronto(real: false);
        Assert.Equal("Acesso Cidadão", (await s.Ok("publico", "GET", "/site")).GetProperty("loginOficial").GetString());

        // Ninguém ganha acesso só por ter conta no governo.
        Assert.Equal("/entrar?oficial=sem-ligacao", await Completar(s, "navegador", "entrar", Cpf));
        Assert.Equal(HttpStatusCode.Unauthorized, (await s.Pedir("navegador", "GET", "/equipe/painel")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await s.Pedir("navegador", "GET", "/oficial/ligar")).StatusCode);

        // Num computador esquecido aberto, ninguém liga a própria conta no acesso de outra pessoa.
        await s.Falha(HttpStatusCode.BadRequest, "não confere", "equipe", "POST", "/oficial/ligar", new { senha = "outra coisa" });
        Assert.Equal("/equipe/ajustes?oficial=falhou", await Para(s, "equipe", "/api/oficial/ligar"));
        Assert.Equal("/equipe/ajustes?oficial=falhou", await Para(s, "coord", await ComPasse(s, "equipe")));

        Assert.Equal("/equipe/ajustes?oficial=ligado", await Completar(s, "equipe", "ligar", Cpf));
        Assert.True((await s.Ok("equipe", "GET", "/site")).GetProperty("usuario").GetProperty("pelaConta").GetBoolean());
        Assert.Equal("/equipe", await Completar(s, "navegador", "entrar", Cpf));
        var usuario = (await s.Ok("navegador", "GET", "/site")).GetProperty("usuario");
        Assert.Equal(("Equipe", true, true), (usuario.GetProperty("nome").GetString(), usuario.GetProperty("contaLigada").GetBoolean(), usuario.GetProperty("pelaConta").GetBoolean()));

        // A mesma conta não serve para duas pessoas.
        Assert.Equal("/equipe/ajustes?oficial=outra-conta", await Completar(s, "coord", "ligar", Cpf));

        // O CPF e o nome vindos do governo não ficam em lugar nenhum.
        var guardado = s.NoBanco(b => b.Usuarios.Single(u => u.Nome == "Equipe").ChaveOficial!);
        Assert.Equal(64, guardado.Length);
        Assert.NotEqual(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{GovernoFalso.Endereco}\n{Cpf}"))), guardado);
        var historico = JsonSerializer.Serialize(s.NoBanco(b => b.Auditoria.ToList()));
        Assert.DoesNotContain(Cpf, historico);
        Assert.DoesNotContain(guardado, historico);
        Assert.All(["ligou a conta oficial", "entrou pela conta oficial", "entrada recusada"], a => Assert.True(s.NoBanco(b => b.Auditoria.Any(x => x.Acao == a)), a));

        Assert.StartsWith($"{GovernoFalso.Endereco}/sair?", await Para(s, "navegador", "/api/oficial/sair"));
        Assert.Equal(HttpStatusCode.Unauthorized, (await s.Pedir("navegador", "GET", "/equipe/painel")).StatusCode);

        // Sair vale para todos os aparelhos.
        Assert.Equal(HttpStatusCode.Unauthorized, (await s.Pedir("equipe", "GET", "/equipe/painel")).StatusCode);
        await s.Ok("equipe", "POST", "/sessao", new { email = "e@t.test", senha = Sistema.SenhaEquipe });
        await s.Ok("equipe", "DELETE", "/oficial");
        Assert.Equal("/entrar?oficial=sem-ligacao", await Completar(s, "navegador", "entrar", Cpf));
    }

    [Fact]
    public async Task Acesso_desligado_nao_entra_pela_conta()
    {
        await using var s = await Ligado().Pronto(real: false);
        await Completar(s, "equipe", "ligar", Cpf);
        var id = s.NoBanco(b => b.Usuarios.Single(u => u.Nome == "Equipe").Id);
        var pedidoAntigo = _governo.Identificar(new(await Para(s, "equipe", await ComPasse(s, "equipe"))), "outro");
        await s.Ok("coord", "PUT", $"/equipe/usuarios/{id}/ativo", new { ativo = false });
        Assert.Equal("/entrar?oficial=sem-ligacao", await Completar(s, "navegador", "entrar", Cpf));
        Assert.Equal("/entrar?oficial=falhou", await Para(s, "equipe", pedidoAntigo));
    }

    [Fact]
    public async Task Volta_adulterada_ou_de_outro_navegador_nao_vale()
    {
        await using var s = await Ligado().Pronto(real: false);
        await Completar(s, "equipe", "ligar", Cpf);
        Assert.Equal("/entrar?oficial=falhou", await Completar(s, "navegador", "entrar", Cpf, nonce: "trocado"));

        var volta = _governo.Identificar(new(await Para(s, "navegador", "/api/oficial/entrar")), Cpf);
        Assert.Equal("/entrar?oficial=falhou", await Para(s, "outro", volta));
        Assert.Equal("/entrar?oficial=falhou", await Para(s, "outro", "/api/oficial/retorno?code=x&state=y"));
        Assert.Equal(HttpStatusCode.Unauthorized, (await s.Pedir("outro", "GET", "/equipe/painel")).StatusCode);

        var estado = HttpUtility.ParseQueryString(new Uri(await Para(s, "navegador", "/api/oficial/entrar")).Query)["state"];
        Assert.Equal("/entrar?oficial=cancelado", await Para(s, "navegador", $"/api/oficial/retorno?error=access_denied&state={Uri.EscapeDataString(estado!)}"));
    }

    [Fact]
    public async Task Governo_fora_do_ar_nao_derruba_a_entrada_com_senha()
    {
        _governo.ForaDoAr = true;
        await using var s = await Ligado().Pronto(real: false);
        Assert.Equal("/entrar?oficial=fora", await Para(s, "navegador", "/api/oficial/entrar"));
        await s.Ok("navegador", "POST", "/sessao", new { email = "e@t.test", senha = Sistema.SenhaEquipe });
    }
}
