using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using RedeSolidaria.Dados;
using RedeSolidaria.Servicos;

namespace RedeSolidaria.Testes;

/// <summary>O sistema inteiro, com um banco temporário só dele.</summary>
public sealed class Sistema : WebApplicationFactory<Program>
{
    public const string Codigo = "ABCD1234", SenhaCoord = "abacate-lilas-ponte-1", SenhaEquipe = "girafa-lilas-ponte-2", SenhaReceptor = "melancia-lilas-ponte-3";
    private readonly string _pasta = Directory.CreateTempSubdirectory("rede-").FullName;
    private readonly Dictionary<string, HttpClient> _pessoas = [];
    private int _n;

    public static readonly string[] Todos = ["origem", "integridade", "conservacao", "higiene", "transporte"];
    public static string Hoje => new Relogio(TimeProvider.System).Hoje.ToString("yyyy-MM-dd");
    public static DateTimeOffset Futuro => DateTimeOffset.UtcNow.AddDays(2);

    protected override void ConfigureWebHost(IWebHostBuilder b) => Mais(b.UseSetting("PastaDados", _pasta).UseSetting("CodigoInicial", Codigo));

    /// <summary>Configuração a mais, para testes que precisam dela.</summary>
    public Action<IWebHostBuilder> Mais { get; init; } = _ => { };

    /// <summary>Cada pessoa tem seu próprio navegador (cookies separados).</summary>
    public HttpClient Como(string pessoa) => _pessoas.TryGetValue(pessoa, out var c) ? c : _pessoas[pessoa] = CreateClient(new() { AllowAutoRedirect = false });

    public async Task<JsonElement> Ok(string pessoa, string metodo, string rota, object? corpo = null)
    {
        var r = await Pedir(pessoa, metodo, rota, corpo);
        var texto = await r.Content.ReadAsStringAsync();
        Assert.True(r.IsSuccessStatusCode, $"{metodo} {rota}: {(int)r.StatusCode} {texto}");
        return texto.StartsWith('{') || texto.StartsWith('[') ? JsonDocument.Parse(texto).RootElement : default;
    }

    public async Task Falha(HttpStatusCode status, string parte, string pessoa, string metodo, string rota, object? corpo = null)
    {
        var r = await Pedir(pessoa, metodo, rota, corpo);
        var texto = await r.Content.ReadAsStringAsync();
        Assert.True(r.StatusCode == status, $"{metodo} {rota}: esperado {status}, veio {(int)r.StatusCode} {texto}");
        Assert.Contains(parte, JsonDocument.Parse(texto).RootElement.GetProperty("detail").GetString());
    }

    public Task<HttpResponseMessage> Pedir(string pessoa, string metodo, string rota, object? corpo = null) =>
        Como(pessoa).SendAsync(new HttpRequestMessage(new(metodo), $"/api{rota}") { Content = metodo == "GET" ? null : JsonContent.Create(corpo ?? new { }) });

    /// <summary>Coordenação e equipe com acesso; operação real liberada quando pedido.</summary>
    public async Task<Sistema> Pronto(bool real, bool contato = true)
    {
        await Ok("coord", "POST", "/configuracao", new { codigo = Codigo, nome = "Coord", email = "c@t.test", senha = SenhaCoord });
        await Ok("coord", "POST", "/equipe/usuarios", new { nome = "Equipe", email = "e@t.test", senha = SenhaEquipe, perfil = "equipe" });
        await Ok("equipe", "POST", "/sessao", new { email = "E@t.test ", senha = SenhaEquipe });
        if (contato) await Ok("coord", "PUT", "/equipe/contato", new { contato = "privacidade@t.test" });
        if (!real) return this;
        foreach (var id in new[] { "autorizacao", "pop_triagem", "termo_dados", "teste_fluxo" })
            await Ok("coord", "PUT", $"/equipe/entregas/{id}", new { situacao = "concluida", evidencia = "pasta", concluidaEm = Hoje });
        await Ok("coord", "POST", "/equipe/pendencias", new { titulo = "Conferir a lista", situacao = "dispensada", decisao = "Só para os testes", resolvidaEm = Hoje });
        await Ok("coord", "PUT", "/equipe/modo", new { modo = "real" });
        return this;
    }

    public static object Oferta(string alimento = "Banana", int g = 14_000, string contato = "(27) 98888-7777") => new
    {
        alimento, quantidadeG = g, condicao = "maduro", retirarAte = Futuro, local = "Rua A", nome = "Fulana", contato, consentimento = true,
    };

    /// <summary>Oferta recebida, de um ofertante com anuência. Devolve o número do lote.</summary>
    public async Task<int> Lote(int g, string alimento = "Banana")
    {
        await Ok("publico", "POST", "/ofertas", Oferta(alimento, g, $"27 9{++_n:00000000}"));
        var oferta = (await Ok("equipe", "GET", "/equipe/ofertas")).EnumerateArray().First().GetProperty("id").GetInt32();
        var de = (await Ok("coord", "POST", "/equipe/ofertantes", new { nome = "Fulana", contato = "27988887777", anuenciaEm = Hoje, anuenciaEvidencia = "termo" })).GetProperty("id").GetInt32();
        return (await Ok("equipe", "POST", $"/equipe/ofertas/{oferta}/lote", new { ofertanteId = de, recebidoG = g, recebidoEm = Hoje })).GetProperty("id").GetInt32();
    }

    public async Task<int> LoteTriado(int g, string destino, int recusadoG = 0)
    {
        var id = await Lote(g);
        await Ok("equipe", "POST", $"/equipe/lotes/{id}/triagem", new
        {
            criterios = Todos, aprovadoG = g - recusadoG, recusadoG, motivoRecusa = recusadoG > 0 ? "mofo" : null, destino, pontoRetirada = "CEET", retirarAte = Futuro,
        });
        return id;
    }

    /// <summary>Instituição apta, com acesso próprio.</summary>
    public async Task<int> Receptor(string pessoa)
    {
        var id = (await Ok("coord", "POST", "/equipe/receptores", new { nome = $"Inst {pessoa}", rtNome = "Nutri", rtRegistro = "CRN 1", anuenciaEm = Hoje, anuenciaEvidencia = "termo" })).GetProperty("id").GetInt32();
        await Ok("coord", "POST", "/equipe/usuarios", new { nome = pessoa, email = $"{pessoa}@t.test", senha = SenhaReceptor, perfil = "receptor", receptorId = id });
        await Ok(pessoa, "POST", "/sessao", new { email = $"{pessoa}@t.test", senha = SenhaReceptor });
        return id;
    }

    public async Task<JsonElement> Massa(string caderno = "oficial") => (await Ok("equipe", "GET", $"/equipe/painel?caderno={caderno}")).GetProperty("massa");
    public async Task<int> Total(string caderno = "oficial") => (await Massa(caderno)).GetProperty("totalG").GetInt32();

    public async Task<double> Indicador(string id) => (await Ok("equipe", "GET", "/equipe/painel?caderno=oficial")).GetProperty("indicadores").EnumerateArray()
        .Single(i => i.GetProperty("id").GetString() == id).GetProperty("realizado").GetDouble();

    /// <summary>Uma pessoa na lista da oficina, incluída pela equipe. Devolve o número da inscrição.</summary>
    public async Task<int> Incluir(int oficina, string nome) =>
        (await Ok("equipe", "POST", $"/equipe/oficinas/{oficina}/inscricoes", new { nome, menor = false, consentimento = true })).GetProperty("id").GetInt32();

    /// <summary>Tudo o que está gravado no disco, para procurar o que deveria ter sumido.</summary>
    public string NoDisco()
    {
        // O banco junta e apaga o arquivo -wal quando a última conexão fecha. Se isso acontecer no meio da leitura, lê tudo de novo.
        for (var vez = 1; ; vez++)
        {
            try { return LerDisco(); }
            catch (FileNotFoundException) when (vez < 5) { }
        }
    }

    private string LerDisco()
    {
        var t = new System.Text.StringBuilder();
        foreach (var arquivo in Directory.GetFiles(_pasta, "*.db*"))
        {
            using var f = File.Open(arquivo, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var m = new MemoryStream();
            f.CopyTo(m);
            t.Append(System.Text.Encoding.Latin1.GetString(m.ToArray()));
        }
        return t.ToString();
    }

    public T NoBanco<T>(Func<Banco, T> f)
    {
        using var e = Services.CreateScope();
        return f(e.ServiceProvider.GetRequiredService<Banco>());
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        SqliteConnection.ClearAllPools();
        try { Directory.Delete(_pasta, true); } catch (IOException) { /* outro teste ainda fecha conexões; a pasta é temporária */ }
    }
}
