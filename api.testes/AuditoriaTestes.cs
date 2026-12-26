using System.Net;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using RedeSolidaria.Dados;
using RedeSolidaria.Dominio;
using RedeSolidaria.Servicos;

namespace RedeSolidaria.Testes;

public class AuditoriaTestes
{
    private static async Task<JsonElement[]> Historico(Sistema s, string filtro = "") =>
        [.. (await s.Ok("coord", "GET", $"/equipe/auditoria{filtro}")).GetProperty("itens").EnumerateArray()];

    private static string? Texto(JsonElement e, string campo) => e.GetProperty(campo).GetString();

    [Fact]
    public async Task Entradas_saidas_e_recusas_ficam_no_historico_sem_o_email_digitado()
    {
        await using var s = await new Sistema().Pronto(real: false);
        await s.Falha(HttpStatusCode.Unauthorized, "incorretos", "x", "POST", "/sessao", new { email = "e@t.test", senha = "errada-errada" });
        await s.Falha(HttpStatusCode.Unauthorized, "incorretos", "x", "POST", "/sessao", new { email = "intruso@fora.test", senha = "errada-errada" });
        await s.Falha(HttpStatusCode.BadRequest, "não confere", "equipe", "PUT", "/sessao/senha", new { atual = "errada-errada", nova = "outra-senha-boa" });
        await s.Falha(HttpStatusCode.Forbidden, "perfil", "equipe", "GET", "/equipe/usuarios");
        await s.Ok("equipe", "DELETE", "/sessao");
        var h = await Historico(s);
        Assert.Equal(["saiu", "tentou uma ação sem permissão", "senha atual errada", "entrada recusada", "entrada recusada", "alterou os dados do aviso de privacidade", "entrou", "criou acesso", "configurou o sistema"], h.Select(a => Texto(a, "acao")));
        Assert.Equal("Equipe", Texto(h[0], "quem"));
        Assert.Equal("GET /api/equipe/usuarios", Texto(h[1], "alvo"));
        Assert.StartsWith("senha errada no acesso ", Texto(h[4], "alvo"));
        Assert.DoesNotContain("intruso", string.Concat(h.Select(a => a.ToString())));
        Assert.True((await s.Ok("coord", "GET", "/equipe/auditoria/conferencia")).GetProperty("integro").GetBoolean());
        await s.Falha(HttpStatusCode.Unauthorized, "Entre", "equipe", "GET", "/equipe/auditoria");
    }

    [Fact]
    public async Task Bloqueio_por_tentativas_entra_uma_vez_so()
    {
        await using var s = await new Sistema().Pronto(real: false);
        for (var i = 0; i < 8; i++) await s.Falha(HttpStatusCode.Unauthorized, "incorretos", "x", "POST", "/sessao", new { email = "e@t.test", senha = "errada-errada" });
        for (var i = 0; i < 3; i++) await s.Falha(HttpStatusCode.TooManyRequests, "Muitas", "x", "POST", "/sessao", new { email = "e@t.test", senha = Sistema.SenhaEquipe });
        Assert.Single(await Historico(s, "?busca=bloqueada"));
    }

    [Fact]
    public async Task Mudanca_mostra_valor_antigo_e_novo_mas_nunca_contato_ou_nome()
    {
        await using var s = await new Sistema().Pronto(real: true);
        var id = await s.LoteTriado(10_000, "doacao", recusadoG: 2_000);
        var triagem = Assert.Single(await Historico(s, "?busca=peso%20aprovado"));
        Assert.Contains("peso aprovado de vazio para 8,0 kg", Texto(triagem, "detalhe"));
        Assert.Contains("situação de em triagem para disponível", Texto(triagem, "detalhe"));
        Assert.Equal("oficial", Texto(triagem, "caderno"));
        Assert.Equal($"LT-{id:000}", Texto(triagem, "alvo"));

        var of = (await s.Ok("coord", "POST", "/equipe/ofertantes", new { nome = "Zenilda Rara", contato = "27988881111" })).GetProperty("id").GetInt32();
        await s.Ok("coord", "PUT", $"/equipe/ofertantes/{of}", new { nome = "Zenilda Rara Silva", contato = "27988882222" });
        var tudo = string.Concat((await Historico(s)).Select(a => a.ToString()));
        Assert.Contains("ofertante: alterou contato, nome", tudo.Replace("alterou nome, contato", "alterou contato, nome"));
        foreach (var pessoal in new[] { "Zenilda", "98888", "Fulana", "Rua A" }) Assert.DoesNotContain(pessoal, tudo);
        Assert.Contains((await Historico(s, "?quem=0")), a => Texto(a, "acao") == "recebeu oferta pelo site");
        Assert.All(await Historico(s, "?quem=0"), a => Assert.Null(Texto(a, "quem")));
    }

    [Fact]
    public async Task Respostas_da_avaliacao_nao_deixam_rastro_de_horario()
    {
        await using var s = await new Sistema().Pronto(real: false);
        var (id, codigo) = await Oficina(s, DateTimeOffset.UtcNow.AddMinutes(-1));
        await s.Incluir(id, "Ana Souza");
        var antes = (await Historico(s)).Length;
        await s.Ok("p", "POST", $"/avaliacoes/{codigo}", Respostas);
        Assert.Equal(antes, (await Historico(s)).Length);
    }

    [Fact]
    public async Task Banco_recusa_mudar_o_historico_e_a_conferencia_acusa_quem_forcar()
    {
        await using var s = await new Sistema().Pronto(real: false);
        for (var i = 0; i < 4; i++) await s.Ok("coord", "PUT", "/equipe/contato", new { contato = $"contato {i}" });
        async Task<JsonElement> Conferir() => await s.Ok("coord", "GET", "/equipe/auditoria/conferencia");
        int Rodar(string sql) => s.NoBanco(db => db.Database.ExecuteSqlRaw(sql));
        Assert.Throws<SqliteException>(() => Rodar("UPDATE Auditoria SET Acao = 'outra' WHERE Id = 2"));
        Assert.Throws<SqliteException>(() => Rodar("DELETE FROM Auditoria"));
        Assert.True((await Conferir()).GetProperty("integro").GetBoolean());

        // Alguém com o arquivo do banco na mão, que tirou a proteção.
        Rodar("DROP TRIGGER Auditoria_SemAlteracao; DROP TRIGGER Auditoria_SemExclusao;");
        var ultimo = s.NoBanco(db => db.Auditoria.Max(a => a.Id));
        Rodar($"DELETE FROM Auditoria WHERE Id = {ultimo}");
        Assert.Equal(ultimo, (await Conferir()).GetProperty("problema").GetInt32());
        Rodar("UPDATE Auditoria SET Acao = 'outra' WHERE Id = 3");
        Assert.Equal(3, (await Conferir()).GetProperty("problema").GetInt32());
        Rodar("DELETE FROM Auditoria WHERE Id = 2");
        Assert.Equal(3, (await Conferir()).GetProperty("problema").GetInt32());
        Assert.False((await Conferir()).GetProperty("integro").GetBoolean());
    }

    [Fact]
    public async Task Gravacoes_ao_mesmo_tempo_nao_quebram_a_sequencia()
    {
        await using var s = await new Sistema().Pronto(real: false);
        await Task.WhenAll(Enumerable.Range(0, 20).Select(i => i % 2 == 0
            ? (Task)s.Ok("coord", "PUT", "/equipe/contato", new { contato = $"contato {i}" })
            : s.Pedir("equipe", "GET", "/equipe/lotes/planilha")));
        var c = await s.Ok("coord", "GET", "/equipe/auditoria/conferencia");
        Assert.True(c.GetProperty("integro").GetBoolean());
        Assert.Equal(24, c.GetProperty("registros").GetInt32());
    }

    [Fact]
    public async Task Historico_de_antes_do_selo_continua_valendo()
    {
        await using var db = new Banco(new DbContextOptionsBuilder<Banco>().UseSqlite("Data Source=:memory:").Options);
        await db.Database.OpenConnectionAsync();
        await db.GetService<IMigrator>().MigrateAsync("CaixasReceitasAnexosAvaliacao");
        await db.Database.ExecuteSqlRawAsync("INSERT INTO Auditoria (Quando, Acao) VALUES (1766000000, 'salvou lote'), (1766000100, 'salvou lote')");
        await db.Database.MigrateAsync();
        var relogio = new Relogio(TimeProvider.System);
        var quem = new Contexto(new Microsoft.AspNetCore.Http.HttpContextAccessor());
        await db.AuditarAgoraAsync(quem, relogio, "nova", null, default);
        await db.AuditarAgoraAsync(quem, relogio, "nova", null, default);
        var r = await new AuditoriaService(db, quem, relogio).ConferirAsync(default);
        Assert.Equal((true, 4, 2), (r.Integro, r.Registros, r.SemSelo));
    }

    [Fact]
    public async Task Consultas_sensiveis_ficam_registradas_e_o_historico_vira_planilha()
    {
        await using var s = await new Sistema().Pronto(real: false);
        Assert.Equal(HttpStatusCode.OK, (await s.Pedir("equipe", "GET", "/equipe/lotes/planilha")).StatusCode);
        var of = (await s.Ok("coord", "POST", "/equipe/ofertantes", new { nome = "Fulana", contato = "27988881111" })).GetProperty("id").GetInt32();
        var (_, anexo) = await s.Anexar("coord", $"ofertante/{of}", Arquivos.Pdf);
        await s.Pedir("coord", "GET", $"/equipe/anexos/{anexo.GetProperty("id").GetInt32()}");
        var csv = await (await s.Pedir("coord", "GET", "/equipe/auditoria/planilha")).Content.ReadAsStringAsync();
        foreach (var acao in new[] { "baixou a planilha de lotes", "abriu termo de parceiro", "baixou o histórico" }) Assert.Contains(acao, csv);
        await s.Falha(HttpStatusCode.Forbidden, "perfil", "equipe", "GET", "/equipe/auditoria/planilha");
        var pagina = await s.Ok("coord", "GET", $"/equipe/auditoria?de={Sistema.Hoje}&ate={Sistema.Hoje}&pagina=99");
        Assert.Equal(1, pagina.GetProperty("pagina").GetInt32());
        Assert.True(pagina.GetProperty("total").GetInt32() > 5);
        Assert.Equal(0, (await s.Ok("coord", "GET", "/equipe/auditoria?ate=2020-01-01")).GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Respostas_trazem_as_protecoes_do_navegador()
    {
        await using var s = new Sistema();
        var r = await s.Pedir("x", "GET", "/site");
        foreach (var (nome, parte) in new[] { ("Content-Security-Policy", "default-src 'self'"), ("Permissions-Policy", "geolocation=()"), ("X-Content-Type-Options", "nosniff"), ("Cross-Origin-Resource-Policy", "same-origin") })
            Assert.Contains(parte, string.Concat(r.Headers.GetValues(nome)));
    }

    // ---------- Prazo de 72 horas ----------

    private static readonly object Respostas = new { momento = "depois", respostas = new[] { 0, 0, 0, 0, 0, 0 }, preparo = "sim" };

    private static async Task<(int Id, string Codigo)> Oficina(Sistema s, DateTimeOffset data)
    {
        var id = (await s.Ok("equipe", "POST", "/equipe/oficinas", new { titulo = "Oficina", data, situacao = "aberta" })).GetProperty("id").GetInt32();
        return (id, s.NoBanco(db => db.Oficinas.Single(o => o.Id == id).AvaliacaoCodigo));
    }

    [Theory]
    [InlineData(-71, true)]
    [InlineData(-73, false)]
    public async Task Lancar_so_ate_72_horas_depois_da_oficina(int horas, bool aceita)
    {
        await using var s = await new Sistema().Pronto(real: false);
        var (id, codigo) = await Oficina(s, DateTimeOffset.UtcNow.AddHours(2).AddDays(3));
        var pessoa = await s.Incluir(id, "Ana Souza");
        var data = DateTimeOffset.UtcNow.AddHours(horas);
        await s.Ok("equipe", "PUT", $"/equipe/oficinas/{id}", new { titulo = "Oficina", data, situacao = "aberta" });
        (string Quem, string Metodo, string Rota, object Corpo)[] lancamentos =
        [
            ("p", "POST", $"/avaliacoes/{codigo}", Respostas), ("equipe", "PUT", $"/equipe/oficinas/{id}/presenca", new { presentes = new[] { pessoa } }),
            ("equipe", "POST", $"/equipe/oficinas/{id}/inscricoes", new { nome = "Bia Lima", menor = false, consentimento = true }),
        ];
        foreach (var (quem, metodo, rota, corpo) in lancamentos)
            if (aceita) await s.Ok(quem, metodo, rota, corpo);
            else await s.Falha(HttpStatusCode.Conflict, "72 horas depois da oficina", quem, metodo, rota, corpo);
        await s.Falha(HttpStatusCode.BadRequest, "não estão abertas", "p", "POST", $"/oficinas/{id}/inscricoes", new { nome = "Caio Reis", contato = "a@b.test", menor = false, consentimento = true });
        Assert.Equal(0, (await s.Ok("p", "GET", "/site")).GetProperty("oficinas").GetArrayLength());
        var o = (await s.Ok("equipe", "GET", "/equipe/formacao")).GetProperty("oficinas")[0];
        Assert.Equal(!aceita, o.GetProperty("prazoEncerrado").GetBoolean());
        if (aceita) return;
        // Mudar a data não pode servir de atalho para reabrir o prazo.
        var nova = new { titulo = "Oficina", data = DateTimeOffset.UtcNow.AddHours(-1), situacao = "aberta" };
        await s.Falha(HttpStatusCode.Forbidden, "Só a coordenação", "equipe", "PUT", $"/equipe/oficinas/{id}", nova);
        await s.Ok("coord", "PUT", $"/equipe/oficinas/{id}", nova);
        Assert.Contains(await Historico(s, "?busca=data%20de"), a => Texto(a, "quem") == "Coord");
    }

    [Fact]
    public async Task Antes_do_dia_da_para_imprimir_mas_nao_lancar()
    {
        await using var s = await new Sistema().Pronto(real: false);
        var (id, codigo) = await Oficina(s, Sistema.Futuro);
        var pessoa = await s.Incluir(id, "Ana Souza");
        Assert.Equal(6, (await s.Ok("equipe", "GET", $"/equipe/oficinas/{id}/avaliacao")).GetProperty("questionario").GetArrayLength());
        await s.Falha(HttpStatusCode.Conflict, "abre no dia", "p", "POST", $"/avaliacoes/{codigo}", Respostas);
        await s.Falha(HttpStatusCode.Conflict, "abre no dia", "equipe", "PUT", $"/equipe/oficinas/{id}/presenca", new { presentes = new[] { pessoa } });
    }

    [Fact]
    public async Task Painel_lembra_das_fichas_que_faltam_lancar()
    {
        await using var s = await new Sistema().Pronto(real: false);
        var (id, codigo) = await Oficina(s, DateTimeOffset.UtcNow.AddMinutes(-1));
        async Task<string[]> Tarefas() => [.. (await s.Ok("equipe", "GET", "/equipe/painel?caderno=teste")).GetProperty("tarefas").EnumerateArray().Where(t => Texto(t, "tipo") == "oficina").Select(t => Texto(t, "detalhe")!)];
        Assert.StartsWith("Registre a presença até", Assert.Single(await Tarefas()));
        var pessoa = await s.Incluir(id, "Ana Souza");
        await s.Ok("equipe", "PUT", $"/equipe/oficinas/{id}/presenca", new { presentes = new[] { pessoa } });
        Assert.StartsWith("Falta 1 avaliação", Assert.Single(await Tarefas()));
        await s.Ok("p", "POST", $"/avaliacoes/{codigo}", Respostas);
        Assert.Empty(await Tarefas());
    }
}
