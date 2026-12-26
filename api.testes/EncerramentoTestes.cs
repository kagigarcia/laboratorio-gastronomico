using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using RedeSolidaria.Dominio;

namespace RedeSolidaria.Testes;

public class EncerramentoTestes
{
    private static object Custo(int centavos, string categoria = "ingredientes", string origem = "escola", string? data = null) => new { data = data ?? Sistema.Hoje, categoria, descricao = "Vinagre", valorCentavos = centavos, origem };

    [Fact]
    public async Task Custos_somam_por_tipo_e_a_media_mensal_deixa_equipamento_de_fora()
    {
        await using var s = await new Sistema().Pronto(real: false);
        foreach (var errado in new[] { 0, -5, 100_000_001 }) await s.Falha(HttpStatusCode.BadRequest, "Valor", "equipe", "POST", "/equipe/custos?caderno=oficial", Custo(errado));
        await s.Falha(HttpStatusCode.BadRequest, "futuro", "equipe", "POST", "/equipe/custos?caderno=oficial", Custo(100, data: "2099-01-01"));
        var id = (await s.Ok("equipe", "POST", "/equipe/custos?caderno=oficial", Custo(1_050))).GetProperty("id").GetInt32();
        await s.Ok("equipe", "POST", "/equipe/custos?caderno=oficial", Custo(20_000, "equipamento", "programa"));
        // O caderno de teste não entra nas contas do oficial.
        await s.Ok("equipe", "POST", "/equipe/custos?caderno=teste", Custo(999));
        Assert.Equal(HttpStatusCode.Created, (await s.Anexar("equipe", $"custo/{id}?caderno=oficial", Arquivos.Pdf, "nota.pdf")).Status);

        var r = await s.Ok("equipe", "GET", "/equipe/custos?caderno=oficial");
        var resumo = r.GetProperty("resumo");
        Assert.Equal((21_050, 20_000, 1, 1_050), (resumo.GetProperty("totalCentavos").GetInt32(), resumo.GetProperty("equipamentoCentavos").GetInt32(), resumo.GetProperty("meses").GetInt32(), resumo.GetProperty("mediaMensalCentavos").GetInt32()));
        Assert.Equal("equipamento", resumo.GetProperty("categorias")[0].GetProperty("categoria").GetString());
        Assert.Equal(1, r.GetProperty("custos").EnumerateArray().Single(c => c.GetProperty("id").GetInt32() == id).GetProperty("comprovantes").GetInt32());

        await s.Falha(HttpStatusCode.NotFound, "não encontrado", "coord", "DELETE", $"/equipe/custos/{id}?caderno=teste");
        await s.Falha(HttpStatusCode.Forbidden, "perfil", "equipe", "DELETE", $"/equipe/custos/{id}?caderno=oficial");
        await s.Ok("coord", "DELETE", $"/equipe/custos/{id}?caderno=oficial");
        Assert.Equal(0, s.NoBanco(db => db.Anexos.Count()));
    }

    [Fact]
    public async Task Matriz_de_riscos_comeca_da_proposta_e_ordena_pelo_mais_grave()
    {
        await using var s = await new Sistema().Pronto(real: false);
        await s.Ok("equipe", "POST", "/equipe/riscos/modelo");
        await s.Falha(HttpStatusCode.Conflict, "já tem", "equipe", "POST", "/equipe/riscos/modelo");
        object Risco(string situacao, string? feito = null) => new { descricao = "Chuva na feira", probabilidade = "alto", impacto = "alto", resposta = "Remarcar", situacao, oQueFoiFeito = feito };
        await s.Falha(HttpStatusCode.BadRequest, "Conte o que", "equipe", "POST", "/equipe/riscos", Risco("aconteceu"));
        var id = (await s.Ok("equipe", "POST", "/equipe/riscos", Risco("aconteceu", "Remarcamos"))).GetProperty("id").GetInt32();
        async Task<List<int>> Ordem() => [.. (await s.Ok("equipe", "GET", "/equipe/riscos")).EnumerateArray().Select(r => r.GetProperty("id").GetInt32())];
        Assert.Equal(id, (await Ordem())[0]);
        await s.Ok("equipe", "PUT", $"/equipe/riscos/{id}", Risco("superado"));
        Assert.Equal(id, (await Ordem())[^1]);
        await s.Falha(HttpStatusCode.Forbidden, "perfil", "equipe", "DELETE", $"/equipe/riscos/{id}");
        await s.Ok("coord", "DELETE", $"/equipe/riscos/{id}");
        Assert.Equal(8, (await Ordem()).Count);
    }

    [Fact]
    public async Task Relatorio_final_junta_tudo_e_guarda_os_textos_por_caderno()
    {
        await using var s = await new Sistema().Pronto(real: false);
        await s.Ok("equipe", "PUT", "/equipe/relatorio-final?caderno=oficial", new { resumo = "Oficial", falhas = "Uma conserva não acidificou." });
        await s.Ok("equipe", "PUT", "/equipe/relatorio-final?caderno=teste", new { resumo = "Teste" });
        foreach (var (antes, depois) in new[] { (5, 8), (6, 9), (7, 7) }) await s.Ok("coord", "POST", "/equipe/estudantes?caderno=oficial", new { nome = $"E{antes}", autorizacao = "termo", notaAntes = antes, notaDepois = depois });
        await s.Ok("equipe", "POST", "/equipe/custos?caderno=oficial", Custo(500));
        var r = await s.Ok("equipe", "GET", "/equipe/relatorio-final?caderno=oficial");
        Assert.Equal(("Oficial", "Uma conserva não acidificou.", JsonValueKind.Null), (r.GetProperty("textos").GetProperty("resumo").GetString(), r.GetProperty("textos").GetProperty("falhas").GetString(), r.GetProperty("textos").GetProperty("proximos").ValueKind));
        Assert.Equal((16, 15, 500, 1, 3), (r.GetProperty("indicadores").GetArrayLength(), r.GetProperty("entregas").GetArrayLength(), r.GetProperty("custos").GetProperty("totalCentavos").GetInt32(), r.GetProperty("semMelhora").GetInt32(), r.GetProperty("aprendizagem").GetProperty("estudantes").GetInt32()));
        Assert.NotEqual(JsonValueKind.Null, r.GetProperty("historico").ValueKind);
        Assert.Equal("Teste", (await s.Ok("equipe", "GET", "/equipe/relatorio-final?caderno=teste")).GetProperty("textos").GetProperty("resumo").GetString());
        await s.Falha(HttpStatusCode.Unauthorized, "Entre", "p", "GET", "/equipe/relatorio-final");
    }

    [Fact]
    public async Task Livro_conta_o_que_nao_deu_certo_e_mostra_a_licenca()
    {
        await using var s = await new Sistema().Pronto(real: false);
        async Task<int> Ensaio(string nome, string? licao, bool noLivro) => (await s.Ok("equipe", "POST", "/equipe/ensaios?caderno=teste", new
        {
            nome, familia = "conservas", data = Sistema.Hoje, processo = "p", ph = 4.9, resultado = "ajustar", responsavel = "r", ajustes = "Mais vinagre", licao, licaoNoLivro = noLivro,
            ingredientes = new[] { new { nome = "Chuchu", brutoG = 100, liquidoG = 90 } },
        })).GetProperty("id").GetInt32();
        await Ensaio("Escondido", "Só para a equipe", false);
        await Ensaio("Sem texto", null, true);
        await Ensaio("Picles", "O pH não baixou.", true);
        object Livro(string? licenca, bool liberado = false) => new { titulo = "T", apresentacao = "A", licenca, liberado };
        await s.Falha(HttpStatusCode.BadRequest, "", "coord", "PUT", "/equipe/livro", Livro("livreGeral"));
        await s.Ok("coord", "PUT", "/equipe/livro", Livro("byNc"));
        var l = await s.Ok("equipe", "GET", "/equipe/livro?caderno=teste");
        Assert.Equal(("Picles", "Mais vinagre"), (Assert.Single(l.GetProperty("licoes").EnumerateArray()).GetProperty("nome").GetString(), l.GetProperty("licoes")[0].GetProperty("ajustes").GetString()));
        Assert.StartsWith("https://creativecommons.org/licenses/by-nc/4.0/", l.GetProperty("licenca").GetProperty("link").GetString());
        await s.Ok("coord", "PUT", "/equipe/livro", Livro(null));
        Assert.Equal(JsonValueKind.Null, (await s.Ok("equipe", "GET", "/equipe/livro?caderno=teste")).GetProperty("licenca").ValueKind);
    }
}

public class SaborTestes
{
    private static readonly object Notas = new { aceite = true, aparencia = 7, aroma = 6, sabor = 8, textura = 5, geral = 7, comentario = "Zeca gostou" };

    private static async Task<int> Prototipo(Sistema s, double? ph = 4.2, bool completo = true)
    {
        var e = (await s.Ok("equipe", "POST", "/equipe/ensaios", new
        {
            nome = "Picles", familia = "conservas", data = Sistema.Hoje, processo = "p", ph, resultado = "promissor", responsavel = "r",
            ingredientes = new[] { new { nome = "Chuchu", brutoG = 100, liquidoG = 90 }, new { nome = "Vinagre", brutoG = 50, liquidoG = 50 } },
        })).GetProperty("id").GetInt32();
        var p = (await s.Ok("equipe", "POST", "/equipe/prototipos", new { ensaioId = e })).GetProperty("id").GetInt32();
        if (completo) await s.Ok("equipe", "PUT", $"/equipe/prototipos/{p}", new { nome = "Picles", uso = "educativo", modoPreparo = "m", pontosControle = "c", alergenicos = "Nenhum" });
        return p;
    }

    private static object Prova(int prototipoId, string tipo = "aula", int pessoas = 3, DateTimeOffset? data = null, string? aprovacaoCep = null) =>
        new { prototipoId, tipo, pessoas, data = data ?? DateTimeOffset.UtcNow, liberadoPor = "Docente", aprovacaoCep };

    [Fact]
    public async Task So_se_prova_o_que_e_seguro_e_tem_alergenicos_informados()
    {
        await using var s = await new Sistema().Pronto(real: false);
        await s.Falha(HttpStatusCode.BadRequest, "ficha técnica", "equipe", "POST", "/equipe/provas", Prova(await Prototipo(s, completo: false)));
        await s.Falha(HttpStatusCode.BadRequest, "não pode ser servido", "equipe", "POST", "/equipe/provas", Prova(await Prototipo(s, ph: 4.9)));
        await s.Falha(HttpStatusCode.BadRequest, "não pode ser servido", "equipe", "POST", "/equipe/provas", Prova(await Prototipo(s, ph: null)));
        var p = await Prototipo(s);
        await s.Falha(HttpStatusCode.BadRequest, "Quantas pessoas", "equipe", "POST", "/equipe/provas", Prova(p, pessoas: 2));
        await s.Falha(HttpStatusCode.BadRequest, "72 horas", "equipe", "POST", "/equipe/provas", Prova(p, data: DateTimeOffset.UtcNow.AddHours(-73)));

        // Convidados pedem validação técnica e comitê de ética.
        await s.Falha(HttpStatusCode.BadRequest, "só educativo", "equipe", "POST", "/equipe/provas", Prova(p, "convidados"));
        await s.Ok("equipe", "PUT", $"/equipe/prototipos/{p}", new { nome = "Picles", uso = "podeAvancar", validacao = "laudo", modoPreparo = "m", pontosControle = "c", alergenicos = "Nenhum" });
        await s.Falha(HttpStatusCode.BadRequest, "comitê de ética", "equipe", "POST", "/equipe/provas", Prova(p, "convidados"));
        await s.Ok("equipe", "POST", "/equipe/provas", Prova(p, "convidados", aprovacaoCep: "CAAE 1"));
    }

    [Fact]
    public async Task Prova_respeita_prazo_limite_e_anonimato()
    {
        await using var s = await new Sistema().Pronto(real: false);
        var p = await Prototipo(s);
        var futura = (await s.Ok("equipe", "POST", "/equipe/provas", Prova(p, data: DateTimeOffset.UtcNow.AddDays(3)))).GetProperty("id").GetInt32();
        var id = (await s.Ok("equipe", "POST", "/equipe/provas", Prova(p))).GetProperty("id").GetInt32();
        async Task<JsonElement> Ver(int qual) => (await s.Ok("equipe", "GET", "/equipe/provas")).EnumerateArray().Single(x => x.GetProperty("id").GetInt32() == qual);
        await s.Falha(HttpStatusCode.Conflict, "no dia da prova", "p", "GET", $"/provas/{(await Ver(futura)).GetProperty("codigo").GetString()}");
        await s.Falha(HttpStatusCode.NotFound, "Confira o código", "p", "GET", "/provas/XXXX");
        var rota = $"/provas/{(await Ver(id)).GetProperty("codigo").GetString()}";

        var antes = await s.Ok("p", "GET", rota);
        Assert.Equal((2, "Nenhum"), (antes.GetProperty("ingredientes").GetArrayLength(), antes.GetProperty("alergenicos").GetString()));
        await s.Falha(HttpStatusCode.BadRequest, "ingredientes", "p", "POST", rota, new { aparencia = 7, aroma = 6, sabor = 8, textura = 5, geral = 7 });
        await s.Falha(HttpStatusCode.BadRequest, "Textura", "p", "POST", rota, new { aceite = true, aparencia = 7, aroma = 6, sabor = 8, textura = 10, geral = 7 });
        await s.Ok("p", "POST", rota, Notas);
        await s.Ok("p", "POST", rota, Notas);
        await s.Falha(HttpStatusCode.Conflict, "pelo menos 3", "equipe", "POST", $"/equipe/provas/{id}/encerramento");
        // Com duas respostas, nem média nem comentário: daria para saber de quem é.
        var parcial = await Ver(id);
        Assert.Equal((2, JsonValueKind.Null, 0), (parcial.GetProperty("respostas").GetInt32(), parcial.GetProperty("medias").ValueKind, parcial.GetProperty("comentarios").GetArrayLength()));
        await s.Ok("p", "POST", rota, Notas);
        await s.Falha(HttpStatusCode.Conflict, "todas as pessoas", "p", "POST", rota, Notas);
        var final = await Ver(id);
        Assert.Equal((8.0, 3, 3), (final.GetProperty("medias").GetProperty("sabor").GetDouble(), final.GetProperty("notas")[6].GetInt32(), final.GetProperty("comentarios").GetArrayLength()));
        await s.Falha(HttpStatusCode.Conflict, "já tem respostas", "equipe", "PUT", $"/equipe/provas/{id}", Prova(p, pessoas: 9));

        // Nota de aula não sai no relatório final, e nenhuma resposta entra no histórico.
        var r = (await s.Ok("equipe", "GET", "/equipe/relatorio-final")).GetProperty("provas").EnumerateArray().Single(x => x.GetProperty("id").GetInt32() == id);
        Assert.Equal((3, JsonValueKind.Null, 0), (r.GetProperty("respostas").GetInt32(), r.GetProperty("medias").ValueKind, r.GetProperty("comentarios").GetArrayLength()));
        Assert.DoesNotContain(s.NoBanco(db => db.Auditoria.Select(a => a.Acao + a.Alvo + a.Detalhe).ToList()), t => t.Contains("Zeca") || t.Contains("nota de sabor"));

        await s.Falha(HttpStatusCode.Forbidden, "perfil", "equipe", "DELETE", $"/equipe/provas/{id}");
        await s.Ok("coord", "DELETE", $"/equipe/provas/{id}");
        Assert.Equal(0, s.NoBanco(db => db.Notas.Count()));
    }

    [Fact]
    public async Task Prazo_da_prova_fecha_72_horas_depois()
    {
        await using var s = await new Sistema().Pronto(real: false);
        var id = (await s.Ok("equipe", "POST", "/equipe/provas", Prova(await Prototipo(s)))).GetProperty("id").GetInt32();
        var codigo = s.NoBanco(db => { var x = db.Provas.Single(y => y.Id == id); x.Data = DateTimeOffset.UtcNow.AddHours(-Projeto.HorasParaLancar - 1); db.SaveChanges(); return x.Codigo; });
        await s.Falha(HttpStatusCode.Conflict, "72 horas depois da prova", "p", "POST", $"/provas/{codigo}", Notas);
    }

    [Fact]
    public async Task Autoavaliacao_abre_com_codigo_e_soma_sem_nomes()
    {
        await using var s = await new Sistema().Pronto(real: false);
        async Task<JsonElement> Ver(string caderno = "teste") => await s.Ok("equipe", "GET", $"/equipe/autoavaliacao?caderno={caderno}");
        await s.Falha(HttpStatusCode.Conflict, "Cadastre os estudantes", "equipe", "POST", "/equipe/autoavaliacao/codigo?caderno=teste");
        for (var i = 0; i < 3; i++) await s.Ok("coord", "POST", "/equipe/estudantes?caderno=teste", new { nome = $"E{i}" });
        await s.Ok("equipe", "POST", "/equipe/autoavaliacao/codigo?caderno=teste");
        var rota = $"/autoavaliacoes/{(await Ver()).GetProperty("codigo").GetString()}";
        Assert.True((await s.Ok("p", "GET", rota)).GetProperty("simulado").GetBoolean());
        object Resposta(string rendimento) => new { rendimento, boasPraticas = "sozinho", registro = "comAjuda", falta = "A conta" };
        await s.Falha(HttpStatusCode.BadRequest, "Registro", "p", "POST", rota, new { rendimento = "sozinho", boasPraticas = "sozinho" });
        await s.Ok("p", "POST", rota, Resposta("sozinho"));
        await s.Ok("p", "POST", rota, Resposta("aindaNao"));
        Assert.Equal(JsonValueKind.Null, (await Ver()).GetProperty("rendimento").ValueKind);
        await s.Ok("p", "POST", rota, Resposta("sozinho"));
        await s.Falha(HttpStatusCode.Conflict, "todos os estudantes", "p", "POST", rota, Resposta("sozinho"));
        // Com o código aberto, o resultado mudaria a cada resposta e contaria quem marcou o quê.
        Assert.Equal(JsonValueKind.Null, (await Ver()).GetProperty("rendimento").ValueKind);
        await s.Ok("equipe", "DELETE", "/equipe/autoavaliacao/codigo?caderno=teste");
        await s.Falha(HttpStatusCode.Conflict, "já apareceu", "equipe", "POST", "/equipe/autoavaliacao/codigo?caderno=teste");
        var r = await Ver();
        Assert.Equal((2, 1, 3), (r.GetProperty("rendimento").GetProperty("sozinho").GetInt32(), r.GetProperty("rendimento").GetProperty("aindaNao").GetInt32(), r.GetProperty("falta").GetArrayLength()));
        Assert.Equal(0, (await Ver("oficial")).GetProperty("respostas").GetInt32());

        await s.Falha(HttpStatusCode.NotFound, "fechado", "p", "GET", rota);
        await s.Falha(HttpStatusCode.Forbidden, "perfil", "equipe", "DELETE", "/equipe/autoavaliacao?caderno=teste");
        await s.Ok("coord", "DELETE", "/equipe/autoavaliacao?caderno=teste");
        Assert.Equal(0, s.NoBanco(db => db.Autoavaliacoes.Count()));
        await s.Ok("equipe", "POST", "/equipe/autoavaliacao/codigo?caderno=teste");
    }
}
