using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using RedeSolidaria.Dados;
using RedeSolidaria.Demo;
using RedeSolidaria.Dominio;
using RedeSolidaria.Servicos;

namespace RedeSolidaria.Testes;

/// <summary>A demonstração aberta para outras pessoas por um endereço temporário (Compartilhar demonstracao).</summary>
public class LinkDeTesteTestes
{
    private const string Link = "https://exemplo-de-link.test";

    /// <summary>O programa de verdade, ligado como o atalho liga. Os pedidos chegam deste computador, como chegam pelo túnel.</summary>
    private sealed class Demo : IAsyncDisposable
    {
        private const string ChaveIis = "chave-do-iis";
        private readonly string _pasta = Directory.CreateTempSubdirectory("rede-link-").FullName;
        private readonly int _porta = PortaLivre();
        private readonly HttpClient _http = new(new HttpClientHandler { UseCookies = false });
        private Process _programa = null!;

        /// <summary>O que aparece na janela: perfil, e-mail e senha.</summary>
        public List<string[]> Acessos { get; } = [];
        public string Janela { get; private set; } = "";

        public static async Task<Demo> Ligar(string? link, bool noIis = false)
        {
            var d = new Demo();
            var inicio = new ProcessStartInfo("dotnet") { RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8, WorkingDirectory = d._pasta };
            foreach (var a in new[] { typeof(Program).Assembly.Location, "demo", "--urls", $"http://127.0.0.1:{d._porta}", "--PastaDados", d._pasta }) inicio.ArgumentList.Add(a);
            if (link is not null) { inicio.ArgumentList.Add("--LinkDeTeste"); inicio.ArgumentList.Add(link); }
            // O que o módulo do IIS informa ao programa quando fica na frente dele. Com isso, o ASP.NET Core ajusta os endereços sozinho, antes de Program.cs.
            if (noIis) (inicio.Environment["ASPNETCORE_PORT"], inicio.Environment["ASPNETCORE_APPL_PATH"], inicio.Environment["ASPNETCORE_TOKEN"]) = ($"{d._porta}", "/", ChaveIis);
            d._programa = Process.Start(inicio)!;
            using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(60));
            while (await d._programa.StandardOutput.ReadLineAsync(limite.Token) is { } linha && !linha.Contains("Para fechar"))
            {
                d.Janela += linha + "\n";
                if (linha.Contains("@demo.test")) d.Acessos.Add(linha.Split(' ', StringSplitOptions.RemoveEmptyEntries));
            }
            return d;
        }

        public Task<HttpResponseMessage> Pedir(string metodo, string rota, string host = "exemplo-de-link.test", string? de = "203.0.113.9", string? protocolo = "https", object? corpo = null, string? cookie = null)
        {
            var p = new HttpRequestMessage(new(metodo), $"http://127.0.0.1:{_porta}/api{rota}") { Content = corpo is null ? null : JsonContent.Create(corpo) };
            p.Headers.Host = host;
            p.Headers.Add("MS-ASPNETCORE-TOKEN", ChaveIis);
            if (de is not null) p.Headers.Add("X-Forwarded-For", de);
            if (protocolo is not null) p.Headers.Add("X-Forwarded-Proto", protocolo);
            if (cookie is not null) p.Headers.Add("Cookie", cookie);
            return _http.SendAsync(p);
        }

        private static int PortaLivre()
        {
            using var l = new TcpListener(IPAddress.Loopback, 0);
            l.Start();
            return ((IPEndPoint)l.LocalEndpoint).Port;
        }

        public async ValueTask DisposeAsync()
        {
            _programa.Kill(entireProcessTree: true);
            await _programa.WaitForExitAsync();
            _programa.Dispose();
            _http.Dispose();
            // O Windows ainda segura o arquivo do banco por um instante depois que o programa fecha.
            for (var i = 0; Directory.Exists(_pasta) && i < 20; i++)
                try { Directory.Delete(_pasta, recursive: true); } catch (IOException) { await Task.Delay(250); }
        }
    }

    [Fact]
    public async Task Pelo_link_a_demonstracao_abre_com_senhas_novas_e_so_do_jeito_seguro()
    {
        await using var d = await Demo.Ligar(Link);
        Assert.Contains($"aberta em {Link}", d.Janela);
        var r = await d.Pedir("GET", "/site");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Contains("noindex", r.Headers.GetValues("X-Robots-Tag").Single());

        // Sem cadeado, sem dizer quem é ou por outro endereço, não abre.
        Assert.Equal(HttpStatusCode.BadRequest, (await d.Pedir("GET", "/site", protocolo: "http")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await d.Pedir("GET", "/site", de: null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await d.Pedir("GET", "/site", host: "outro-link.test")).StatusCode);

        // Um caractere que não é letra não pode virar erro: cada erro escreve muitas linhas e apagaria as senhas da janela.
        Assert.Equal(HttpStatusCode.BadRequest, (await d.Pedir("POST", "/oficinas/2/inscricoes", corpo: new { nome = "\ufffe z", contato = "a@b.co", menor = false, consentimento = true })).StatusCode);

        // As senhas escritas no projeto são públicas: aqui não valem. As da janela, sim.
        foreach (var (_, email, senha) in Demonstracao.Acessos(sortear: false))
            Assert.Equal(HttpStatusCode.Unauthorized, (await d.Pedir("POST", "/sessao", corpo: new { email, senha })).StatusCode);
        Assert.Equal(3, d.Acessos.Count);
        foreach (var a in d.Acessos)
        {
            var entrada = await d.Pedir("POST", "/sessao", corpo: new { email = a[1], senha = a[2] });
            Assert.True(entrada.IsSuccessStatusCode, a[1]);
            Assert.Contains("secure", entrada.Headers.GetValues("Set-Cookie").Single());
        }
    }

    [Fact]
    public async Task Sem_link_a_demonstracao_continua_so_neste_computador()
    {
        await using var d = await Demo.Ligar(null);
        Assert.Equal(HttpStatusCode.OK, (await d.Pedir("GET", "/site", host: "localhost", de: null, protocolo: null)).StatusCode);
        Assert.Contains("só abre no computador", await (await d.Pedir("GET", "/site", host: "localhost")).Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.BadRequest, (await d.Pedir("GET", "/site")).StatusCode);
        Assert.Equal(Demonstracao.Acessos(sortear: false).Select(a => a.Senha), d.Acessos.Select(a => a[2]));
    }

    [Fact]
    public async Task Com_o_iis_na_frente_o_endereco_de_quem_acessa_tambem_precisa_vir()
    {
        await using var d = await Demo.Ligar(Link, noIis: true);
        Assert.Equal(HttpStatusCode.OK, (await d.Pedir("GET", "/site", de: "203.0.113.9:51234")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await d.Pedir("GET", "/site", de: null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await d.Pedir("GET", "/site", de: "desconhecido")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await d.Pedir("GET", "/site", protocolo: "http")).StatusCode);
    }

    [Theory]
    [InlineData(true, HttpStatusCode.Conflict)]
    [InlineData(false, HttpStatusCode.Created)] // O sistema de verdade não tem esse teto.
    public async Task Demonstracao_nao_enche_o_disco_de_quem_abriu(bool demo, HttpStatusCode esperado)
    {
        await using var s = await new Sistema { Mais = b => b.ConfigureTestServices(x => x.AddSingleton(new Ambiente(demo))) }.Pronto(real: false);
        var lote = await s.Lote(1000);
        using (var escopo = s.Services.CreateScope())
        {
            var db = escopo.ServiceProvider.GetRequiredService<Banco>();
            db.Anexos.Add(new Anexo { Tipo = TipoAnexo.Lote, Alvo = "999", Nome = "a.pdf", Formato = Regras.Pdf, Tamanho = (int)AnexosService.NaDemonstracao, Conteudo = [], EnviadoEm = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();
        }
        Assert.Equal(esperado, (await s.Anexar("equipe", $"lote/{lote}", Arquivos.Foto, "a.jpg")).Status);
    }

    [Fact]
    public async Task O_link_de_teste_nunca_abre_o_sistema_de_verdade()
    {
        await using var s = new Sistema { Mais = b => b.UseSetting("LinkDeTeste", Link) };
        var p = new HttpRequestMessage(HttpMethod.Get, $"{Link}/api/site");
        p.Headers.Add("X-Forwarded-For", "203.0.113.9");
        p.Headers.Add("X-Forwarded-Proto", "https");
        Assert.Equal(HttpStatusCode.BadRequest, (await s.Como("p").SendAsync(p)).StatusCode);
    }

    [Fact]
    public void Cada_abertura_tem_senhas_diferentes()
    {
        var todas = Demonstracao.Acessos(sortear: true).Concat(Demonstracao.Acessos(sortear: true)).Select(a => a.Senha).ToList();
        Assert.Equal(6, todas.Distinct().Count());
        Assert.All(todas, s => Assert.True(s.Length >= 14));
    }
}
