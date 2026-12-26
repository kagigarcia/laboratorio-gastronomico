using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using RedeSolidaria.Dados;
using RedeSolidaria.Dominio;
using RedeSolidaria.Servicos;

namespace RedeSolidaria.Testes;

/// <summary>Uma prova para cada falha que a revisão de segurança e privacidade encontrou.</summary>
public class SenhaTestes
{
    [Theory]
    [InlineData("curta", Perfil.Equipe)]
    [InlineData("1234567890", Perfil.Equipe)]
    [InlineData("senha123456", Perfil.Equipe)]
    [InlineData("mariasouza2026", Perfil.Equipe)]
    [InlineData("redesolidaria1", Perfil.Equipe)]
    [InlineData("aaaaaaaaaaaaaaaa", Perfil.Coordenacao)]
    [InlineData("abacate-lilas", Perfil.Coordenacao)]
    public void Senha_facil_e_recusada(string senha, Perfil perfil) =>
        Assert.Throws<RegraException>(() => Senhas.Validar(senha, "Maria Souza", "maria.souza@t.test", perfil, "senha"));

    [Theory]
    [InlineData("girafa-lilas-ponte", Perfil.Equipe)]
    [InlineData("abacate-lilas-ponte", Perfil.Coordenacao)]
    [InlineData("tr3s-gatos-no-telhado", Perfil.Coordenacao)]
    public void Frase_com_palavras_soltas_e_aceita(string senha, Perfil perfil) =>
        Assert.Equal(senha, Senhas.Validar(senha, "Maria Souza", "maria.souza@t.test", perfil, "senha"));

    [Fact]
    public async Task Senha_provisoria_so_serve_para_escolher_outra()
    {
        await using var s = await new Sistema().Pronto(real: false);
        var criado = await s.Ok("coord", "POST", "/equipe/usuarios", new { nome = "Nova Pessoa", email = "nova@t.test", perfil = "equipe" });
        var senha = criado.GetProperty("senhaProvisoria").GetString()!;
        Assert.True((await s.Ok("nova", "POST", "/sessao", new { email = "nova@t.test", senha })).GetProperty("senhaProvisoria").GetBoolean());
        Assert.Equal(HttpStatusCode.Forbidden, (await s.Pedir("nova", "GET", "/equipe/painel")).StatusCode);
        await s.Falha(HttpStatusCode.BadRequest, "adivinhar", "nova", "PUT", "/sessao/senha", new { atual = senha, nova = "novapessoa123" });
        Assert.False((await s.Ok("nova", "PUT", "/sessao/senha", new { atual = senha, nova = "pipoca-azul-janela" })).GetProperty("senhaProvisoria").GetBoolean());
        await s.Ok("nova", "GET", "/equipe/painel");

        // Esqueceu: a coordenação gera outra, e a sessão antiga cai.
        var id = criado.GetProperty("id").GetInt32();
        await s.Falha(HttpStatusCode.Forbidden, "perfil", "equipe", "POST", $"/equipe/usuarios/{id}/senha");
        var outra = (await s.Ok("coord", "POST", $"/equipe/usuarios/{id}/senha")).GetProperty("senhaProvisoria").GetString()!;
        Assert.NotEqual(senha, outra);
        Assert.Equal(HttpStatusCode.Unauthorized, (await s.Pedir("nova", "GET", "/equipe/painel")).StatusCode);
        await s.Falha(HttpStatusCode.Unauthorized, "incorretos", "nova", "POST", "/sessao", new { email = "nova@t.test", senha = "pipoca-azul-janela" });
        await s.Ok("nova", "POST", "/sessao", new { email = "nova@t.test", senha = outra });
        var historico = (await s.Ok("coord", "GET", "/equipe/auditoria")).ToString();
        Assert.DoesNotContain(senha, historico);
        Assert.DoesNotContain(outra, historico);
    }

    [Fact]
    public async Task Sair_vale_para_todos_os_aparelhos()
    {
        await using var s = await new Sistema().Pronto(real: false);
        await s.Ok("celular", "POST", "/sessao", new { email = "e@t.test", senha = Sistema.SenhaEquipe });
        await s.Ok("celular", "GET", "/equipe/painel");
        await s.Ok("equipe", "DELETE", "/sessao");
        Assert.Equal(HttpStatusCode.Unauthorized, (await s.Pedir("celular", "GET", "/equipe/painel")).StatusCode);
    }

    [Fact]
    public async Task Acesso_se_corrige_e_se_apaga_sem_perder_o_historico()
    {
        await using var s = await new Sistema().Pronto(real: false);
        var id = (await s.Ok("coord", "POST", "/equipe/usuarios", new { nome = "Zenilda Rara", email = "zenilda@t.test", senha = Sistema.SenhaReceptor, perfil = "equipe" })).GetProperty("id").GetInt32();
        await s.Falha(HttpStatusCode.Conflict, "e-mail", "coord", "PUT", $"/equipe/usuarios/{id}", new { nome = "Zenilda", email = "e@t.test" });
        await s.Ok("coord", "PUT", $"/equipe/usuarios/{id}", new { nome = "Zenilda Rara Lima", email = "zenilda.lima@t.test" });
        await s.Ok("z", "POST", "/sessao", new { email = "zenilda.lima@t.test", senha = Sistema.SenhaReceptor });
        await s.Falha(HttpStatusCode.Conflict, "Desligue", "coord", "DELETE", $"/equipe/usuarios/{id}/dados");
        await s.Ok("coord", "PUT", $"/equipe/usuarios/{id}/ativo", new { ativo = false });
        await s.Ok("coord", "DELETE", $"/equipe/usuarios/{id}/dados");
        await s.Falha(HttpStatusCode.NotFound, "não encontrado", "coord", "PUT", $"/equipe/usuarios/{id}/ativo", new { ativo = true });
        Assert.DoesNotContain("enilda", (await s.Ok("coord", "GET", "/equipe/usuarios")).ToString() + await s.Ok("coord", "GET", "/equipe/auditoria"));
        Assert.DoesNotContain("enilda", s.NoDisco());
        Assert.Contains((await s.Ok("coord", "GET", "/equipe/auditoria")).GetProperty("itens").EnumerateArray(), a => a.GetProperty("quem").GetString() == $"Pessoa que saiu (acesso {id})");
    }

    [Fact]
    public async Task Conta_guardada_com_a_protecao_antiga_e_reforcada_ao_entrar()
    {
        await using var s = await new Sistema().Pronto(real: false);
        string Hash() => s.NoBanco(db => db.Usuarios.Single(u => u.Email == "e@t.test").SenhaHash);
        s.NoBanco(db =>
        {
            var u = db.Usuarios.Single(x => x.Email == "e@t.test");
            u.SenhaHash = new Microsoft.AspNetCore.Identity.PasswordHasher<Usuario>().HashPassword(u, Sistema.SenhaEquipe);
            return db.SaveChanges();
        });
        var antiga = Hash();
        await s.Ok("celular", "POST", "/sessao", new { email = "e@t.test", senha = Sistema.SenhaEquipe });
        Assert.NotEqual(antiga, Hash());
        await s.Ok("equipe", "GET", "/equipe/painel"); // Quem já estava dentro continua.
    }
}

public class ProtecaoTestes
{
    [Fact]
    public async Task Cada_registro_so_existe_no_proprio_caderno()
    {
        await using var s = await new Sistema().Pronto(real: true);
        async Task<int> Novo(string rota, object corpo) => (await s.Ok("coord", "POST", $"{rota}?caderno=teste", corpo)).GetProperty("id").GetInt32();
        var estudante = await Novo("/equipe/estudantes", new { nome = "Estudante Um", autorizacao = "termo" });
        var atividade = await Novo("/equipe/atividades", new { data = Sistema.Hoje, descricao = "A", supervisao = "P", estudantes = new[] { estudante } });
        var oficina = await Novo("/equipe/oficinas", new { titulo = "O", data = DateTimeOffset.UtcNow.AddMinutes(-1), situacao = "aberta" });
        var pessoa = await Novo($"/equipe/oficinas/{oficina}/inscricoes", new { nome = "Ana Souza", menor = false, consentimento = true });
        var ofertante = await Novo("/equipe/ofertantes", new { nome = "Fulana" });
        var receptor = await Novo("/equipe/receptores", new { nome = "Casa" });
        var receita = await Novo("/equipe/receitas", new { tipo = "dica", titulo = "T", preparo = "P" });
        var ensaio = await Novo("/equipe/ensaios", new { nome = "X", familia = "molhos", data = Sistema.Hoje, processo = "p", responsavel = "r", resultado = "promissor", ingredientes = new[] { new { nome = "Sal", brutoG = 10, liquidoG = 10 } } });
        var prototipo = await Novo("/equipe/prototipos", new { ensaioId = ensaio });
        (string Metodo, string Rota, object? Corpo)[] pedidos =
        [
            ("PUT", $"/equipe/estudantes/{estudante}", new { nome = "Outro Nome" }), ("DELETE", $"/equipe/estudantes/{estudante}/dados", null), ("DELETE", $"/equipe/atividades/{atividade}", null),
            ("PUT", $"/equipe/oficinas/{oficina}", new { titulo = "Z", situacao = "planejada" }), ("PUT", $"/equipe/oficinas/{oficina}/presenca", new { presentes = new[] { pessoa } }), ("DELETE", $"/equipe/oficinas/{oficina}/contatos", null),
            ("POST", $"/equipe/oficinas/{oficina}/inscricoes", new { nome = "Bia Lima", menor = false, consentimento = true }), ("GET", $"/equipe/oficinas/{oficina}/avaliacao", null), ("DELETE", $"/equipe/oficinas/{oficina}/avaliacao", null),
            ("POST", $"/equipe/oficinas/{oficina}/avaliacao/encerramento", null), ("PUT", $"/equipe/inscricoes/{pessoa}", new { nome = "Outra Pessoa", menor = false }), ("PUT", $"/equipe/inscricoes/{pessoa}/autorizacoes", new { responsavel = false, imagem = true }),
            ("DELETE", $"/equipe/inscricoes/{pessoa}", null), ("DELETE", $"/equipe/inscricoes/{pessoa}/dados", null), ("PUT", $"/equipe/ofertantes/{ofertante}", new { nome = "Z" }), ("DELETE", $"/equipe/ofertantes/{ofertante}/dados", null),
            ("PUT", $"/equipe/receptores/{receptor}", new { nome = "Z" }), ("DELETE", $"/equipe/receptores/{receptor}/dados", null), ("PUT", $"/equipe/receitas/{receita}", new { tipo = "dica", titulo = "Z", preparo = "P" }), ("DELETE", $"/equipe/receitas/{receita}", null),
            ("PUT", $"/equipe/ensaios/{ensaio}", new { nome = "Z", familia = "molhos", data = Sistema.Hoje, processo = "p", responsavel = "r", resultado = "ajustar", ingredientes = new[] { new { nome = "Sal", brutoG = 10, liquidoG = 10 } } }),
            ("DELETE", $"/equipe/ensaios/{ensaio}", null), ("PUT", $"/equipe/prototipos/{prototipo}", new { nome = "Z", uso = "educativo" }), ("POST", "/equipe/prototipos", new { ensaioId = ensaio }),
        ];
        foreach (var (metodo, rota, corpo) in pedidos)
        {
            var r = await s.Pedir("coord", metodo, $"{rota}?caderno=oficial", corpo);
            Assert.True(r.StatusCode == HttpStatusCode.NotFound, $"{metodo} {rota}: esperado 404, veio {(int)r.StatusCode} {await r.Content.ReadAsStringAsync()}");
        }
    }

    [Fact]
    public async Task Entradas_vazias_ou_absurdas_nunca_derrubam_o_sistema()
    {
        await using var s = await new Sistema().Pronto(real: true);
        var lote = await s.Lote(1_000);
        var oficina = (await s.Ok("equipe", "POST", "/equipe/oficinas", new { titulo = "O", data = Sistema.Futuro, situacao = "aberta" })).GetProperty("id").GetInt32();
        const string longe = "9999-12-31T23:59:59Z", antes = "0001-01-01T00:00:00Z";
        (string Quem, string Metodo, string Rota, object? Corpo)[] pedidos =
        [
            ("p", "POST", "/ofertas", new { alimento = "Banana", quantidadeG = 1000, condicao = "maduro", retirarAte = longe, local = "R", nome = "N", contato = "27988887777", consentimento = true }),
            ("p", "POST", "/ofertas", new { produtos = new string?[] { null, "Banana" }, quantidadeG = 1000, condicao = "maduro", retirarAte = Sistema.Futuro, local = "R", nome = "N", contato = "27988887777", consentimento = true }),
            ("p", "POST", $"/oficinas/{oficina}/inscricoes", new { }), ("equipe", "PUT", $"/equipe/oficinas/{oficina}/presenca", new { presentes = (int[]?)null }),
            ("equipe", "POST", $"/equipe/lotes/{lote}/triagem", new { criterios = (string[]?)null, aprovadoG = 1000, destino = "doacao" }), ("equipe", "POST", $"/equipe/lotes/{lote}/triagem", new { criterios = Sistema.Todos, aprovadoG = 1000, destino = "doacao", pontoRetirada = "C", retirarAte = longe }),
            ("equipe", "POST", "/equipe/ensaios", new { nome = "X", familia = "molhos", data = "0001-01-01", processo = "p", responsavel = "r", resultado = "ajustar", ingredientes = new object?[] { null } }),
            ("equipe", "POST", "/equipe/atividades", new { data = Sistema.Hoje, descricao = "A", supervisao = "P", estudantes = (int[]?)null }), ("coord", "PUT", "/equipe/metas", new { metas = (object?)null }),
            ("equipe", "PUT", "/equipe/roteiro/ordem", new { ids = (int[]?)null }),
            .. new[] { longe, antes }.SelectMany(d => new (string, string, string, object?)[] { ("equipe", "POST", "/equipe/oficinas", new { titulo = "O", data = d, situacao = "planejada" }), ("equipe", "POST", "/equipe/provas", new { prototipoId = 1, tipo = "aula", pessoas = 3, data = d, liberadoPor = "D" }) }),
            ("coord", "GET", "/equipe/auditoria?ate=9999-12-31", null), ("coord", "GET", "/equipe/auditoria?de=0001-01-01", null), ("coord", "POST", "/equipe/busca-que-nao-existe", null),
        ];
        foreach (var (quem, metodo, rota, corpo) in pedidos)
        {
            var r = await s.Pedir(quem, metodo, rota, corpo);
            Assert.True((int)r.StatusCode < 500, $"{metodo} {rota}: {(int)r.StatusCode} {await r.Content.ReadAsStringAsync()}");
        }
        Assert.Equal(0, s.NoBanco(db => db.Oficinas.AsEnumerable().Count(o => o.Data > DateTimeOffset.UtcNow.AddYears(10))));
    }

    [Fact]
    public async Task Foto_perde_o_lugar_e_o_que_a_camera_escondeu()
    {
        await using var s = await new Sistema().Pronto(real: false);
        Assert.Contains("GPS", Encoding.Latin1.GetString(Arquivos.FotoDoCelular));
        var id = (await s.Anexar("equipe", "entrega/diagnostico", Arquivos.FotoDoCelular, "foto.jpg")).Corpo.GetProperty("id").GetInt32();
        Assert.Equal(Arquivos.Foto, await (await s.Pedir("equipe", "GET", $"/equipe/anexos/{id}")).Content.ReadAsByteArrayAsync());
        foreach (var ruim in new byte[][] { [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3, 4], [.. Arquivos.Foto[..^2]], [0xFF, 0xD8, 0xFF, 0xD9], [0x89, .. "PNG\r\n\x1a\n"u8, 0, 0], [.. "RIFF\0\0\0\0WEBP"u8] })
            Assert.Equal(HttpStatusCode.UnsupportedMediaType, (await s.Anexar("equipe", "entrega/diagnostico", ruim, "foto.jpg")).Status);
    }

    [Fact]
    public async Task Instituicao_desligada_perde_os_acessos_e_pode_ter_os_dados_apagados()
    {
        await using var s = await new Sistema().Pronto(real: true);
        var id = await s.Receptor("casa");
        await s.Ok("casa", "GET", "/receptor");
        object Dados(bool ativo) => new { nome = "Casa", contato = "zenilda@t.test", rtNome = "Zenilda Rara", rtRegistro = "CRN 1", anuenciaEm = Sistema.Hoje, anuenciaEvidencia = "termo", ativo };
        await s.Ok("coord", "PUT", $"/equipe/receptores/{id}", Dados(true));
        await s.Falha(HttpStatusCode.Conflict, "Desligue", "coord", "DELETE", $"/equipe/receptores/{id}/dados");
        await s.Ok("coord", "PUT", $"/equipe/receptores/{id}", Dados(false));
        Assert.Equal(HttpStatusCode.Unauthorized, (await s.Pedir("casa", "GET", "/receptor")).StatusCode);
        await s.Falha(HttpStatusCode.Unauthorized, "incorretos", "casa", "POST", "/sessao", new { email = "casa@t.test", senha = Sistema.SenhaReceptor });
        await s.Ok("coord", "DELETE", $"/equipe/receptores/{id}/dados");
        Assert.DoesNotContain("enilda", s.NoDisco());
        Assert.Contains("Casa", (await s.Ok("coord", "GET", "/equipe/parceiros")).ToString());
    }

    [Fact]
    public async Task Recusar_a_oferta_apaga_o_cadastro_que_so_existia_por_ela()
    {
        await using var s = await new Sistema().Pronto(real: true);
        async Task<int> Oferecer(string nome)
        {
            await s.Ok("p", "POST", "/ofertas", new { alimento = "Banana", quantidadeG = 5000, condicao = "maduro", retirarAte = Sistema.Futuro, local = "Rua A", nome, contato = "27988887777", consentimento = true });
            var id = s.NoBanco(db => db.Ofertas.Max(o => o.Id));
            await s.Ok("equipe", "POST", $"/equipe/ofertas/{id}/ofertante");
            return id;
        }
        var id = await Oferecer("Zenilda Rara");
        Assert.False((await s.Ok("equipe", "POST", $"/equipe/ofertas/{id}/recusa", new { motivo = "Sem transporte" })).GetProperty("cadastroContinua").GetBoolean());
        Assert.Equal(0, s.NoBanco(db => db.Ofertantes.Count()));
        Assert.DoesNotContain("enilda", s.NoDisco());

        // Quem já tem termo assinado continua parceiro.
        id = await Oferecer("Beltrana Lima");
        var de = s.NoBanco(db => db.Ofertantes.Single().Id);
        await s.Ok("coord", "PUT", $"/equipe/ofertantes/{de}", new { nome = "Beltrana Lima", anuenciaEm = Sistema.Hoje, anuenciaEvidencia = "termo" });
        Assert.True((await s.Ok("equipe", "POST", $"/equipe/ofertas/{id}/recusa", new { motivo = "Sem transporte" })).GetProperty("cadastroContinua").GetBoolean());
        Assert.Equal(1, s.NoBanco(db => db.Ofertantes.Count()));
    }

    [Fact]
    public async Task Site_so_recebe_dados_depois_que_a_escola_publica_com_quem_falar()
    {
        await using var s = await new Sistema().Pronto(real: false, contato: false);
        async Task<JsonElement> Aviso() => (await s.Ok("p", "GET", "/site")).GetProperty("privacidade");
        Assert.False((await Aviso()).GetProperty("recebeEnvios").GetBoolean());
        await s.Falha(HttpStatusCode.Conflict, "ainda não", "p", "POST", "/ofertas", Sistema.Oferta());
        await s.Falha(HttpStatusCode.Conflict, "ainda não", "p", "POST", "/receitas", new { tipo = "dica", titulo = "T", preparo = "P", consentimento = true });
        await s.Falha(HttpStatusCode.BadRequest, "Prazo", "coord", "PUT", "/equipe/contato", new { contato = "privacidade@t.test", prazoDias = 0 });
        await s.Ok("coord", "PUT", "/equipe/contato", new { contato = "privacidade@t.test", responsavel = "Escola", prazoDias = 30 });
        var a = await Aviso();
        Assert.Equal((true, "Escola", 30, JsonValueKind.Null), (a.GetProperty("recebeEnvios").GetBoolean(), a.GetProperty("responsavel").GetString(), a.GetProperty("prazoDias").GetInt32(), a.GetProperty("baseLegal").ValueKind));
        await s.Ok("p", "POST", "/ofertas", Sistema.Oferta());
        Assert.Equal(a.GetProperty("versao").GetString(), s.NoBanco(db => db.Ofertas.Single().VersaoAviso));
    }

    [Fact]
    public async Task Tudo_o_que_e_da_equipe_exige_entrar_e_nada_fica_guardado_no_navegador()
    {
        await using var s = await new Sistema().Pronto(real: false);
        foreach (var rota in new[] { "/site", "/equipe/painel", "/nao-existe" })
        {
            var r = await s.Pedir("p", "GET", rota);
            Assert.Equal("no-store", r.Headers.CacheControl!.ToString());
            Assert.Contains("frame-ancestors 'none'", r.Headers.GetValues("Content-Security-Policy").Single());
        }
        // Um pedido com erro também sai protegido.
        var erro = await s.Pedir("p", "POST", "/ofertas", new { quantidadeG = "muito" });
        Assert.Equal((HttpStatusCode.BadRequest, "nosniff"), (erro.StatusCode, erro.Headers.GetValues("X-Content-Type-Options").Single()));
        var outroNome = new HttpRequestMessage(HttpMethod.Get, "/api/site");
        outroNome.Headers.Host = "outro.test";
        Assert.Equal(HttpStatusCode.BadRequest, (await s.Como("p").SendAsync(outroNome)).StatusCode);
    }

    [Fact]
    public async Task Na_internet_o_sistema_exige_o_endereco_certo_e_os_avisos_do_servidor_de_entrada()
    {
        await using var s = new Sistema { Mais = b => b.UseSetting("EnderecoPublico", "https://rede.escola.test") };
        async Task<HttpResponseMessage> Pedir(string host, string? de, string? protocolo)
        {
            var p = new HttpRequestMessage(HttpMethod.Get, "/api/site");
            p.Headers.Host = host;
            if (de is not null) p.Headers.Add("X-Forwarded-For", de);
            if (protocolo is not null) p.Headers.Add("X-Forwarded-Proto", protocolo);
            return await s.Como("p").SendAsync(p);
        }
        Assert.Equal(HttpStatusCode.BadRequest, (await Pedir("outro.test", "203.0.113.9", "https")).StatusCode);
        Assert.Contains("X-Forwarded-For", await (await Pedir("rede.escola.test", null, null)).Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, (await Pedir("localhost", null, null)).StatusCode);
    }
}

public class ParticipanteTestes
{
    private static async Task<int> Oficina(Sistema s, DateTimeOffset? data = null, int? vagas = null) =>
        (await s.Ok("equipe", "POST", "/equipe/oficinas", new { titulo = "Oficina", data = data ?? Sistema.Futuro, vagas, situacao = "aberta" })).GetProperty("id").GetInt32();

    private static object Pessoa(string nome, string? contato = "27988887777", bool? menor = false, string? responsavel = null, string? contatoResponsavel = null) => new { nome, contato, menor, responsavel, contatoResponsavel, consentimento = true };

    [Fact]
    public async Task Menor_de_idade_precisa_de_outra_pessoa_como_responsavel()
    {
        await using var s = await new Sistema().Pronto(real: true);
        var id = await Oficina(s);
        Task Falha(string parte, object corpo) => s.Falha(HttpStatusCode.BadRequest, parte, "p", "POST", $"/oficinas/{id}/inscricoes", corpo);
        await Falha("18 anos", Pessoa("Ana Souza", menor: null));
        await Falha("Responsável", Pessoa("Ana Souza", menor: true));
        await Falha("outra pessoa", Pessoa("Ana Souza", menor: true, responsavel: "ANA SOUZA", contatoResponsavel: "27988887777"));
        await Falha("Contato do responsável", Pessoa("Ana Souza", menor: true, responsavel: "Mãe Souza"));
        // Do adolescente não se pede contato: basta o do responsável.
        await s.Ok("p", "POST", $"/oficinas/{id}/inscricoes", Pessoa("Ana Souza", contato: null, menor: true, responsavel: "Mãe Souza", contatoResponsavel: "27988887777"));

        var i = (await s.Ok("equipe", "GET", "/equipe/formacao")).GetProperty("oficinas")[0].GetProperty("inscricoes")[0];
        var pessoa = i.GetProperty("id").GetInt32();
        Assert.Equal((true, "Mãe Souza", JsonValueKind.Null), (i.GetProperty("peloSite").GetBoolean(), i.GetProperty("responsavel").GetString(), i.GetProperty("autorizacaoEm").ValueKind));
        await s.Falha(HttpStatusCode.BadRequest, "ficha assinada", "equipe", "PUT", $"/equipe/inscricoes/{pessoa}/autorizacoes", new { responsavel = false, imagem = true });
        await s.Ok("equipe", "PUT", $"/equipe/inscricoes/{pessoa}/autorizacoes", new { responsavel = true, imagem = true });
        i = (await s.Ok("equipe", "GET", "/equipe/formacao")).GetProperty("oficinas")[0].GetProperty("inscricoes")[0];
        Assert.Equal((Sistema.Hoje, true), (i.GetProperty("autorizacaoEm").GetString(), i.GetProperty("imagemAutorizada").GetBoolean()));
    }

    [Fact]
    public async Task Um_contato_nao_enche_a_oficina_e_o_site_nao_conta_as_vagas()
    {
        await using var s = await new Sistema().Pronto(real: true);
        var id = await Oficina(s, vagas: 9);
        async Task<string?> Vagas() => (await s.Ok("p", "GET", "/site")).GetProperty("oficinas")[0].GetProperty("vagas").GetString();
        Assert.Equal("ha", await Vagas());
        foreach (var n in new[] { "Um", "Dois", "Tres" }) await s.Ok("p", "POST", $"/oficinas/{id}/inscricoes", Pessoa($"{n} Souza", contato: "(27) 98888-7777"));
        await s.Falha(HttpStatusCode.Conflict, "já enviou 3", "p", "POST", $"/oficinas/{id}/inscricoes", Pessoa("Quatro Souza", contato: "27 98888 7777"));
        Assert.Equal("ha", await Vagas());
        await s.Incluir(id, "Quatro Souza");
        Assert.Equal("ultimas", await Vagas());
        foreach (var n in new[] { "Cinco", "Seis", "Sete", "Oito", "Nove" }) await s.Incluir(id, $"{n} Souza");
        Assert.Equal("esgotadas", await Vagas());
        await s.Falha(HttpStatusCode.Conflict, "vagas", "p", "POST", $"/oficinas/{id}/inscricoes", Pessoa("Dez Souza", contato: "z@t.test"));

        // Quem desistiu ou se inscreveu com nome falso sai da lista, e a vaga volta.
        var retirada = s.NoBanco(db => db.Inscricoes.Single(i => i.Nome == "Um Souza").Id);
        await s.Ok("equipe", "DELETE", $"/equipe/inscricoes/{retirada}");
        Assert.Equal("ultimas", await Vagas());
    }

    [Fact]
    public async Task Depois_do_prazo_so_a_coordenacao_ve_contato_e_idade()
    {
        await using var s = await new Sistema().Pronto(real: true);
        var id = await Oficina(s);
        await s.Ok("p", "POST", $"/oficinas/{id}/inscricoes", Pessoa("Ana Souza", "27 97777-6666", true, "Mãe Souza", "27 96666-5555"));
        async Task<string> Lista(string quem) => (await s.Ok(quem, "GET", "/equipe/formacao")).GetProperty("oficinas")[0].GetProperty("inscricoes")[0].ToString();
        Assert.Contains("96666", await Lista("equipe"));
        await s.Falha(HttpStatusCode.BadRequest, "depois que a oficina", "coord", "DELETE", $"/equipe/oficinas/{id}/contatos");
        s.NoBanco(db => { db.Oficinas.Single().Data = DateTimeOffset.UtcNow.AddDays(-20); return db.SaveChanges(); });
        var daEquipe = await Lista("equipe");
        Assert.DoesNotContain("96666", daEquipe);
        Assert.DoesNotContain("97777", daEquipe);
        Assert.DoesNotContain("Mãe", daEquipe);
        Assert.Contains("\"menor\":null", daEquipe);
        Assert.Contains("96666", await Lista("coord"));

        // O sistema lembra a coordenação de apagar.
        async Task<List<string?>> Avisos(string quem) => [.. (await s.Ok(quem, "GET", "/equipe/painel")).GetProperty("tarefas").EnumerateArray().Where(t => t.GetProperty("tipo").GetString() == "privacidade").Select(t => t.GetProperty("botao").GetString())];
        Assert.Equal(["Definir prazo"], await Avisos("coord"));
        Assert.Empty(await Avisos("equipe"));
        await s.Ok("coord", "PUT", "/equipe/contato", new { contato = "privacidade@t.test", prazoDias = 30 });
        Assert.Empty(await Avisos("coord"));
        await s.Ok("coord", "PUT", "/equipe/contato", new { contato = "privacidade@t.test", prazoDias = 15 });
        Assert.Equal(["Apagar contatos"], await Avisos("coord"));
        await s.Ok("coord", "DELETE", $"/equipe/oficinas/{id}/contatos");
        Assert.Empty(await Avisos("coord"));
        var disco = s.NoDisco();
        Assert.DoesNotContain("96666", disco);
        Assert.DoesNotContain("97777", disco);
    }

    [Fact]
    public async Task Coordenacao_acha_corrige_e_apaga_os_dados_de_uma_pessoa()
    {
        await using var s = await new Sistema().Pronto(real: true);
        var id = await Oficina(s);
        await s.Ok("p", "POST", $"/oficinas/{id}/inscricoes", Pessoa("Zenilda Rara", "(27) 91234-5678"));
        await s.Ok("p", "POST", "/ofertas", Sistema.Oferta(contato: "27 91234-5678"));
        await s.Ok("coord", "POST", "/equipe/estudantes?caderno=teste", new { nome = "Zenilda Rara" });
        async Task<List<string?>> Buscar(string texto) => [.. (await s.Ok("coord", "POST", "/equipe/pessoas/busca", new { texto })).EnumerateArray().Select(x => x.GetProperty("onde").GetString())];
        await s.Falha(HttpStatusCode.Forbidden, "perfil", "equipe", "POST", "/equipe/pessoas/busca", new { texto = "zenilda" });
        await s.Falha(HttpStatusCode.BadRequest, "3 letras", "coord", "POST", "/equipe/pessoas/busca", new { texto = "ze" });
        Assert.Equal(["Inscrição em oficina", "Estudante"], await Buscar("ZENILDA"));
        Assert.Equal(["Oferta de alimento", "Inscrição em oficina"], await Buscar("+55 27 91234 5678"));
        Assert.Empty(await Buscar("Ninguém"));

        var pessoa = s.NoBanco(db => db.Inscricoes.Single().Id);
        await s.Ok("coord", "PUT", $"/equipe/inscricoes/{pessoa}", Pessoa("Zenilda Clara", "zc@t.test"));
        Assert.Equal(["Estudante"], await Buscar("zenilda rara"));
        await s.Ok("coord", "PUT", "/equipe/ofertas/1/contato", new { nome = "Beltrana", contato = "b@t.test", local = "Rua B" });
        Assert.Equal(["Oferta de alimento"], await Buscar("beltrana"));
        var historico = (await s.Ok("coord", "GET", "/equipe/auditoria")).ToString();
        Assert.Contains("procurou os dados de uma pessoa", historico);
        Assert.DoesNotContain("enilda", historico);
    }

    [Fact]
    public async Task Painel_avisa_quando_chegam_ofertas_demais()
    {
        await using var s = await new Sistema().Pronto(real: true);
        for (var i = 0; i < 15; i++) await s.Ok("p", "POST", "/ofertas", Sistema.Oferta(contato: $"27 9{i:00000000}"));
        var t = (await s.Ok("equipe", "GET", "/equipe/painel")).GetProperty("tarefas")[0];
        Assert.Equal(("15 ofertas em uma hora", true), (t.GetProperty("titulo").GetString(), t.GetProperty("urgente").GetBoolean()));
    }

    [Fact]
    public async Task Nome_em_receita_so_vai_ao_site_com_a_autorizacao_daquela_pessoa()
    {
        await using var s = await new Sistema().Pronto(real: true);
        object Dica(string? autor, bool publicar, bool autorizado = false) => new { tipo = "dica", titulo = "T", preparo = "P", autor, publicar, autorizado, consentimento = true };
        await s.Ok("p", "POST", "/receitas", Dica("Dona Rara", false));
        var id = s.NoBanco(db => db.Receitas.Single().Id);
        await s.Ok("equipe", "PUT", $"/equipe/receitas/{id}", Dica("Dona Rara", true));
        await s.Falha(HttpStatusCode.BadRequest, "por escrito", "equipe", "PUT", $"/equipe/receitas/{id}", Dica("Dona Outra", true));
        await s.Ok("equipe", "PUT", $"/equipe/receitas/{id}", Dica(null, true));
        await s.Ok("equipe", "PUT", $"/equipe/receitas/{id}", Dica("Dona Outra", true, autorizado: true));
    }
}

public class CopiaTestes : IDisposable
{
    private readonly string _pasta = Directory.CreateTempSubdirectory("copia-").FullName;
    public void Dispose() { SqliteConnection.ClearAllPools(); Directory.Delete(_pasta, true); }

    private Banco Abrir(string arquivo) => new(new DbContextOptionsBuilder<Banco>().UseSqlite($"Data Source={arquivo};Pooling=False").AddInterceptors(new ApagarDeVerdade()).Options);

    [Fact]
    public async Task Copia_volta_com_os_dados_e_recusa_arquivo_estragado()
    {
        var arquivo = Path.Combine(_pasta, "rede.db");
        await using (var db = Abrir(arquivo))
        {
            await db.Database.MigrateAsync();
            db.Oficinas.Add(new() { Titulo = "Antes", AvaliacaoCodigo = "X" });
            await db.SaveChangesAsync();
        }
        var destino = Path.Combine(_pasta, "outro disco");
        for (var i = 1; i < 10; i++) File.WriteAllText(Path.Combine(Directory.CreateDirectory(destino).FullName, $"rede-solidaria-2020-01-{i:00}-10-00-00.db"), "antiga");
        Assert.Equal(0, CopiaDeSeguranca.Fazer(arquivo, destino));
        var copias = Directory.GetFiles(destino).Order().ToList();
        Assert.Equal(8, copias.Count);

        await using (var db = Abrir(arquivo))
        {
            db.Oficinas.Single().Titulo = "Depois";
            await db.SaveChangesAsync();
        }
        Assert.Equal(1, CopiaDeSeguranca.Restaurar(arquivo, copias[0]));
        Assert.Equal(1, CopiaDeSeguranca.Restaurar(arquivo, null));
        await using (var aberto = Abrir(arquivo))
        {
            await aberto.Database.OpenConnectionAsync();
            await aberto.Oficinas.CountAsync();
            Assert.Equal(1, CopiaDeSeguranca.Restaurar(arquivo, copias[^1]));
        }
        Assert.Equal(0, CopiaDeSeguranca.Restaurar(arquivo, copias[^1]));
        await using (var db = Abrir(arquivo)) Assert.Equal("Antes", db.Oficinas.Single().Titulo);
        Assert.Single(Directory.GetFiles(Path.Combine(_pasta, "copias"))); // O banco que estava em uso foi guardado.
    }

    private async Task<string> BancoCheio()
    {
        var arquivo = Path.Combine(_pasta, "rede.db");
        await using var db = Abrir(arquivo);
        await db.Database.MigrateAsync();
        db.Oficinas.AddRange(Enumerable.Range(0, 400).Select(i => new Oficina { Titulo = "Antes", Descricao = new string('a', 1500), AvaliacaoCodigo = $"X{i}" }));
        await db.SaveChangesAsync();
        return arquivo;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)] // O começo está inteiro, e o defeito só aparece no meio da cópia.
    public async Task Banco_danificado_nao_impede_de_voltar_a_copia_boa(bool noMeio)
    {
        var arquivo = await BancoCheio();
        var destino = Path.Combine(_pasta, "outro disco");
        Assert.Equal(0, CopiaDeSeguranca.Fazer(arquivo, destino));
        var bytes = await File.ReadAllBytesAsync(arquivo);
        if (noMeio) Array.Clear(bytes, bytes.Length / 2, bytes.Length / 4);
        else bytes = [.. Enumerable.Range(0, 40_000).Select(i => (byte)(i % 251))];
        await File.WriteAllBytesAsync(arquivo, bytes);
        Assert.Equal(1, CopiaDeSeguranca.Fazer(arquivo, destino));
        var boa = Assert.Single(Directory.GetFiles(destino)); // Nem uma cópia pela metade ficou para trás.
        Assert.Equal(0, CopiaDeSeguranca.Restaurar(arquivo, boa));
        await using (var db = Abrir(arquivo)) Assert.Equal(400, await db.Oficinas.CountAsync(o => o.Titulo == "Antes"));
        Assert.StartsWith("danificado-", Path.GetFileName(Assert.Single(Directory.GetFiles(Path.Combine(_pasta, "copias")))));
        Assert.Equal(["rede.db"], Directory.GetFiles(_pasta).Select(Path.GetFileName));
    }

    [Fact]
    public async Task Sobra_de_copia_que_parou_no_meio_sai_na_proxima()
    {
        var arquivo = await BancoCheio();
        foreach (var fim in new[] { ".parte", ".parte-journal" }) File.WriteAllText(Path.Combine(_pasta, "rede-solidaria-2020-01-01-10-00-00.db" + fim), "dados de alguém");
        File.WriteAllText(Path.Combine(_pasta, "minha lista.db.parte"), "outra coisa");
        Assert.Equal(0, CopiaDeSeguranca.Fazer(arquivo, _pasta));
        Assert.Equal(["minha lista.db.parte"], Directory.GetFiles(_pasta, "*.parte*").Select(Path.GetFileName));
    }

    [Fact]
    public async Task Sem_poder_gravar_a_copia_nada_e_trocado()
    {
        var arquivo = await BancoCheio();
        var destino = Path.Combine(_pasta, "outro disco");
        Assert.Equal(0, CopiaDeSeguranca.Fazer(arquivo, destino));
        await using (var db = Abrir(arquivo)) await db.Oficinas.ExecuteUpdateAsync(o => o.SetProperty(x => x.Titulo, "Depois"));
        // Um arquivo no lugar da pasta: não há onde gravar.
        await File.WriteAllTextAsync(Path.Combine(_pasta, "copias"), "");
        Assert.Equal(1, CopiaDeSeguranca.Fazer(arquivo, null));
        Assert.Equal(1, CopiaDeSeguranca.Restaurar(arquivo, Directory.GetFiles(destino).Single()));
        await using (var db = Abrir(arquivo)) Assert.Equal(400, await db.Oficinas.CountAsync(o => o.Titulo == "Depois"));
    }
}
