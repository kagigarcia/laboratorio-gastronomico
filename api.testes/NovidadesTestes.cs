using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using RedeSolidaria.Dados;
using RedeSolidaria.Demo;
using RedeSolidaria.Dominio;
using RedeSolidaria.Servicos;

namespace RedeSolidaria.Testes;

internal static class Arquivos
{
    public static readonly byte[] Pdf = [.. "%PDF-1.7 teste"u8];
    private static readonly byte[] Corpo =
    [
        0xFF, 0xE0, 0, 16, .. "JFIF\0"u8, 1, 1, 0, 0, 1, 0, 1, 0, 0, 0xFF, 0xC0, 0, 11, 8, 0, 1, 0, 1, 1, 1, 0x11, 0, 0xFF, 0xDA, 0, 8, 1, 1, 0, 0, 63, 0, 0x12, 0xFF, 0, 0x34, 0xFF, 0xD9,
    ];
    /// <summary>Uma foto de um ponto só, sem nada escondido.</summary>
    public static readonly byte[] Foto = [0xFF, 0xD8, .. Corpo];
    /// <summary>A mesma foto como sai do celular: lugar, data e um vídeo depois do fim.</summary>
    public static readonly byte[] FotoDoCelular = [0xFF, 0xD8, 0xFF, 0xE1, 0, 22, .. "Exif\0\0GPS-20.3,-40.2"u8, .. Corpo, .. "video escondido"u8];

    public static async Task<(HttpStatusCode Status, JsonElement Corpo)> Anexar(this Sistema s, string pessoa, string alvo, byte[] bytes, string nome = "termo.pdf", string? origem = null)
    {
        var parte = new ByteArrayContent(bytes);
        parte.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        var pedido = new HttpRequestMessage(HttpMethod.Post, $"/api/equipe/anexos/{alvo}") { Content = new MultipartFormDataContent { { parte, "arquivo", nome } } };
        if (origem is not null) pedido.Headers.Add("Origin", origem);
        var r = await s.Como(pessoa).SendAsync(pedido);
        return (r.StatusCode, JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement);
    }
}

public class ApagarDadosTestes
{
    [Fact]
    public async Task Apagar_participante_tira_o_nome_de_tudo_e_mantem_a_conta()
    {
        await using var s = await new Sistema().Pronto(real: true);
        async Task<(int Oficina, int Pessoa)> Oficina(bool presente, params string[] outros)
        {
            var id = (await s.Ok("equipe", "POST", "/equipe/oficinas", new { titulo = "Oficina", data = DateTimeOffset.UtcNow.AddMinutes(-1), situacao = "aberta" })).GetProperty("id").GetInt32();
            async Task<int> Incluir(string nome) => (await s.Ok("equipe", "POST", $"/equipe/oficinas/{id}/inscricoes", new { nome, contato = "a@b.test", menor = true, responsavel = "Mãe Zulmira", contatoResponsavel = "27 99999-0000", consentimento = true })).GetProperty("id").GetInt32();
            var pessoa = await Incluir("Zenilda Rara");
            List<int> presentes = presente ? [pessoa] : [];
            foreach (var o in outros) presentes.Add(await Incluir(o));
            await s.Ok("equipe", "PUT", $"/equipe/oficinas/{id}/presenca", new { presentes });
            return (id, pessoa);
        }
        var (_, inscricao) = await Oficina(true, "Ana Souza");
        await Oficina(true, "Bia Lima");
        var (faltou, _) = await Oficina(false, "Ana Souza");
        Assert.Equal(3, await s.Indicador("pessoas"));

        await s.Falha(HttpStatusCode.Forbidden, "perfil", "equipe", "DELETE", $"/equipe/inscricoes/{inscricao}/dados");
        await s.Ok("coord", "DELETE", $"/equipe/inscricoes/{inscricao}/dados");
        Assert.Equal(3, await s.Indicador("pessoas"));
        var tudo = (await s.Ok("coord", "GET", "/equipe/formacao")).ToString() + await s.Ok("coord", "GET", "/equipe/auditoria");
        Assert.DoesNotContain("Zenilda", tudo);
        Assert.Equal(0, s.NoBanco(db => db.Inscricoes.Count(i => i.Nome.Contains("Zenilda") || i.ChaveNome.Contains("zenilda"))));
        Assert.Equal(2, s.NoBanco(db => db.Inscricoes.Count(i => i.Nome == Regras.DadosApagados && i.Contato == null && i.Responsavel == null && i.ContatoResponsavel == null)));
        Assert.DoesNotContain("enilda Rara", s.NoDisco(), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(1, s.NoBanco(db => db.Inscricoes.Count(i => i.OficinaId == faltou)));
    }

    [Fact]
    public async Task Apagar_estudante_mantem_atividade_e_media_sem_nome()
    {
        await using var s = await new Sistema().Pronto(real: true);
        var id = (await s.Ok("coord", "POST", "/equipe/estudantes", new { nome = "Zenilda Rara", turma = "T1", autorizacao = "Termo", notaAntes = 4, notaDepois = 8 })).GetProperty("id").GetInt32();
        await s.Ok("equipe", "POST", "/equipe/atividades", new { data = Hoje, descricao = "Ensaio", supervisao = "Prof", estudantes = new[] { id } });
        await s.Ok("coord", "DELETE", $"/equipe/estudantes/{id}/dados");
        Assert.Equal(1, await s.Indicador("estudantes"));
        var f = await s.Ok("coord", "GET", "/equipe/formacao");
        Assert.DoesNotContain("Zenilda", f.ToString());
        Assert.Equal(8, f.GetProperty("estudantes")[0].GetProperty("notaDepois").GetDouble());
        await s.Falha(HttpStatusCode.Conflict, "apagados", "coord", "PUT", $"/equipe/estudantes/{id}", new { nome = "Outra Pessoa" });
    }

    private static string Hoje => Sistema.Hoje;
}

public class AnexosTestes
{
    [Fact]
    public async Task Vale_o_conteudo_do_arquivo_e_nao_o_nome()
    {
        await using var s = await new Sistema().Pronto(real: true);
        Assert.Equal(HttpStatusCode.UnsupportedMediaType, (await s.Anexar("equipe", "entrega/diagnostico", [.. "<html><script>"u8], "foto.pdf")).Status);
        Assert.Equal(HttpStatusCode.UnsupportedMediaType, (await s.Anexar("equipe", "entrega/diagnostico", [], "vazio.pdf")).Status);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, (await s.Anexar("equipe", "entrega/diagnostico", [.. Arquivos.Pdf, .. new byte[AnexosService.TamanhoMaximo]])).Status);
        var (status, foto) = await s.Anexar("equipe", "entrega/diagnostico", Arquivos.Foto, "../../mapa da feira.exe");
        Assert.Equal((HttpStatusCode.Created, "mapa da feira.jpg"), (status, foto.GetProperty("nome").GetString()));

        var r = await s.Pedir("equipe", "GET", $"/equipe/anexos/{foto.GetProperty("id").GetInt32()}");
        Assert.Equal(("image/jpeg", "inline"), (r.Content.Headers.ContentType!.MediaType, r.Content.Headers.ContentDisposition!.DispositionType));
        Assert.Equal("nosniff", r.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal(Arquivos.Foto, await r.Content.ReadAsByteArrayAsync());
        var pdf = (await s.Anexar("equipe", "entrega/diagnostico", Arquivos.Pdf)).Corpo.GetProperty("id").GetInt32();
        Assert.Equal("attachment", (await s.Pedir("equipe", "GET", $"/equipe/anexos/{pdf}")).Content.Headers.ContentDisposition!.DispositionType);
        await s.Falha(HttpStatusCode.Unauthorized, "Entre", "publico", "GET", $"/equipe/anexos/{pdf}");
        Assert.Equal(HttpStatusCode.Forbidden, (await s.Anexar("equipe", "entrega/diagnostico", Arquivos.Pdf, origem: "https://outro.test")).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await s.Anexar("equipe", "ensaio/999", Arquivos.Pdf)).Status);
    }

    [Fact]
    public async Task Termo_de_parceiro_e_so_da_coordenacao_e_some_com_os_dados()
    {
        await using var s = await new Sistema().Pronto(real: true);
        var of = (await s.Ok("coord", "POST", "/equipe/ofertantes", new { nome = "Fulana", anuenciaEm = Sistema.Hoje, anuenciaEvidencia = "anexo" })).GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.Forbidden, (await s.Anexar("equipe", $"ofertante/{of}", Arquivos.Pdf)).Status);
        var id = (await s.Anexar("coord", $"ofertante/{of}", Arquivos.Pdf)).Corpo.GetProperty("id").GetInt32();
        await s.Falha(HttpStatusCode.Forbidden, "termos", "equipe", "GET", $"/equipe/anexos/{id}");
        await s.Falha(HttpStatusCode.Forbidden, "termos", "equipe", "DELETE", $"/equipe/anexos/{id}");
        await s.Ok("coord", "DELETE", $"/equipe/ofertantes/{of}/dados");
        Assert.Equal(0, s.NoBanco(db => db.Anexos.Count()));
    }

    [Fact]
    public async Task Arquivo_serve_de_evidencia_e_nao_pode_sumir_depois()
    {
        await using var s = await new Sistema().Pronto(real: false);
        var concluir = new { situacao = "concluida", concluidaEm = Sistema.Hoje };
        await s.Falha(HttpStatusCode.BadRequest, "anexe", "equipe", "PUT", "/equipe/entregas/diagnostico", concluir);
        var id = (await s.Anexar("equipe", "entrega/diagnostico", Arquivos.Pdf)).Corpo.GetProperty("id").GetInt32();
        await s.Ok("equipe", "PUT", "/equipe/entregas/diagnostico", concluir);
        await s.Falha(HttpStatusCode.Conflict, "única evidência", "coord", "DELETE", $"/equipe/anexos/{id}");
        Assert.Equal(HttpStatusCode.Forbidden, (await s.Anexar("equipe", "entrega/autorizacao", Arquivos.Pdf)).Status);

        var daCoord = (await s.Anexar("coord", "entrega/inventario", Arquivos.Pdf)).Corpo.GetProperty("id").GetInt32();
        await s.Falha(HttpStatusCode.Forbidden, "quem enviou", "equipe", "DELETE", $"/equipe/anexos/{daCoord}");
    }
}

public class AvaliacaoTestes
{
    private static readonly int[] Certas = [.. Questionario.Perguntas.Select(p => p.Certa)];
    private static readonly int[] NaoSei = [.. Questionario.Perguntas.Select(p => p.Opcoes.Count - 1)];

    [Fact]
    public async Task Questionario_compara_o_grupo_sem_nomes_e_sem_entregar_o_gabarito()
    {
        await using var s = await new Sistema().Pronto(real: true);
        var id = (await s.Ok("equipe", "POST", "/equipe/oficinas", new { titulo = "Oficina", data = DateTimeOffset.UtcNow.AddMinutes(-1), situacao = "aberta" })).GetProperty("id").GetInt32();
        var codigo = (await s.Ok("equipe", "GET", $"/equipe/oficinas/{id}/avaliacao")).GetProperty("codigo").GetString();
        var rota = $"/avaliacoes/{codigo!.ToLowerInvariant()}";
        var aberto = (await s.Ok("p", "GET", rota)).ToString();
        Assert.DoesNotContain("certa\"", aberto);
        Assert.DoesNotContain("porque", aberto);
        await s.Falha(HttpStatusCode.Conflict, "inscritos", "p", "POST", rota, new { momento = "antes", respostas = NaoSei, preparo = "aindaNao" });
        foreach (var nome in new[] { "Ana Souza", "Bia Lima", "Caio Reis" }) await s.Ok("p", "POST", $"/oficinas/{id}/inscricoes", new { nome, contato = "a@b.test", menor = false, consentimento = true });

        await s.Falha(HttpStatusCode.BadRequest, "Pergunta 6", "p", "POST", rota, new { momento = "antes", respostas = NaoSei[..5], preparo = "sim" });
        await s.Falha(HttpStatusCode.BadRequest, "Pergunta 1", "p", "POST", rota, new { momento = "antes", respostas = new[] { 9, 0, 0, 0, 0, 0 }, preparo = "sim" });
        var antes = await s.Ok("p", "POST", rota, new { momento = "antes", respostas = NaoSei, preparo = "aindaNao" });
        Assert.Equal((JsonValueKind.Null, 0), (antes.GetProperty("acertos").ValueKind, antes.GetProperty("correcao").GetArrayLength()));
        for (var i = 0; i < 3; i++) Assert.Equal(6, (await s.Ok("p", "POST", rota, new { momento = "depois", respostas = Certas, preparo = "sim", comentario = i == 0 ? "Gostei" : null })).GetProperty("acertos").GetInt32());
        await s.Falha(HttpStatusCode.Conflict, "todas as pessoas", "p", "POST", rota, new { momento = "depois", respostas = Certas, preparo = "sim" });

        // Enquanto o questionário está aberto, só o número de respostas aparece.
        async Task<JsonElement> Ver() => await s.Ok("equipe", "GET", $"/equipe/oficinas/{id}/avaliacao");
        var aberta = await Ver();
        Assert.Equal((3, JsonValueKind.Null, 0), (aberta.GetProperty("depois").GetProperty("respostas").GetInt32(), aberta.GetProperty("depois").GetProperty("media").ValueKind, aberta.GetProperty("comentarios").GetArrayLength()));
        var rel = (await s.Ok("equipe", "POST", "/equipe/relatorios", new { de = Sistema.Hoje, ate = Sistema.Hoje })).GetProperty("id").GetInt32();
        async Task<JsonElement> NoRelatorio() => (await s.Ok("equipe", "GET", $"/equipe/relatorios/{rel}")).GetProperty("avaliacao");
        Assert.Equal((0, 1), ((await NoRelatorio()).GetProperty("depois").GetProperty("respostas").GetInt32(), (await NoRelatorio()).GetProperty("foraDaSoma").GetInt32()));

        await s.Ok("equipe", "POST", $"/equipe/oficinas/{id}/avaliacao/encerramento");
        await s.Falha(HttpStatusCode.Conflict, "já foi encerrado", "p", "POST", rota, new { momento = "antes", respostas = NaoSei, preparo = "sim" });
        var r = await Ver();
        // Antes da oficina, só uma pessoa respondeu: a média seria a nota dela.
        Assert.Equal((JsonValueKind.Null, 6d, 3), (r.GetProperty("antes").GetProperty("media").ValueKind, r.GetProperty("depois").GetProperty("media").GetDouble(), r.GetProperty("depois").GetProperty("preparados").GetInt32()));
        Assert.Equal("Gostei", r.GetProperty("comentarios")[0].GetString());
        Assert.Equal(3, (await NoRelatorio()).GetProperty("depois").GetProperty("respostas").GetInt32());
        await s.Falha(HttpStatusCode.Forbidden, "perfil", "equipe", "DELETE", $"/equipe/oficinas/{id}/avaliacao");
        await s.Ok("coord", "DELETE", $"/equipe/oficinas/{id}/avaliacao");
        Assert.Equal(0, s.NoBanco(db => db.Avaliacoes.Count()));
    }

    [Fact]
    public async Task Questionario_so_abre_no_dia()
    {
        await using var s = await new Sistema().Pronto(real: true);
        var id = (await s.Ok("equipe", "POST", "/equipe/oficinas", new { titulo = "Oficina", data = Sistema.Futuro, situacao = "aberta" })).GetProperty("id").GetInt32();
        var codigo = (await s.Ok("equipe", "GET", $"/equipe/oficinas/{id}/avaliacao")).GetProperty("codigo").GetString();
        await s.Falha(HttpStatusCode.Conflict, "no dia", "p", "GET", $"/avaliacoes/{codigo}");
        await s.Falha(HttpStatusCode.NotFound, "código", "p", "GET", "/avaliacoes/NAOEXISTE");
    }
}

public class CaixaTestes
{
    [Fact]
    public async Task Cada_produto_da_caixa_vira_um_lote_e_a_caixa_e_uma_operacao()
    {
        await using var s = await new Sistema().Pronto(real: true);
        var oferta = await s.Ok("p", "POST", "/ofertas", new
        {
            produtos = new[] { "Banana", "Tomate", " banana ", "Cenoura" }, quantidadeG = 20_000, condicao = "excedente", retirarAte = Sistema.Futuro, local = "Rua A", nome = "Fulana", contato = "27988887777", consentimento = true,
        });
        var rastro = $"/acompanhar/{oferta.GetProperty("acompanhamento").GetString()}";
        var o = (await s.Ok("equipe", "GET", "/equipe/ofertas"))[0];
        Assert.Equal(("Caixa com banana, tomate e cenoura", 3), (o.GetProperty("alimento").GetString(), o.GetProperty("produtos").GetArrayLength()));
        var id = o.GetProperty("id").GetInt32();
        var de = (await s.Ok("coord", "POST", "/equipe/ofertantes", new { nome = "Fulana", contato = "27988887777", anuenciaEm = Sistema.Hoje, anuenciaEvidencia = "termo" })).GetProperty("id").GetInt32();
        object Chegou(params (string Nome, int G)[] itens) => new { ofertanteId = de, recebidoEm = Sistema.Hoje, itens = itens.Select(i => new { alimento = i.Nome, recebidoG = i.G }) };
        await s.Falha(HttpStatusCode.BadRequest, "cada produto", "equipe", "POST", $"/equipe/ofertas/{id}/lote", new { ofertanteId = de, recebidoG = 20_000, recebidoEm = Sistema.Hoje });
        await s.Falha(HttpStatusCode.BadRequest, "duas vezes", "equipe", "POST", $"/equipe/ofertas/{id}/lote", Chegou(("Banana", 1000), ("banana", 1000)));
        await s.Falha(HttpStatusCode.BadRequest, "maior que zero", "equipe", "POST", $"/equipe/ofertas/{id}/lote", Chegou(("Banana", 1000), ("Tomate", 0)));
        Assert.Equal(0, s.NoBanco(db => db.Lotes.Count()));
        await s.Ok("equipe", "POST", $"/equipe/ofertas/{id}/lote", Chegou(("Banana", 8_000), ("Tomate", 6_000)));

        var lotes = (await s.Ok("equipe", "GET", "/equipe/lotes")).GetProperty("lotes").EnumerateArray().Select(l => l.GetProperty("id").GetInt32()).Order().ToList();
        Assert.Equal(2, lotes.Count);
        foreach (var (l, g) in lotes.Zip([8_000, 6_000]))
            await s.Ok("equipe", "POST", $"/equipe/lotes/{l}/triagem", new { criterios = Sistema.Todos, aprovadoG = g, recusadoG = 0, destino = "doacao", pontoRetirada = "CEET", retirarAte = Sistema.Futuro });
        Assert.Equal(1, await s.Indicador("operacoes"));
        var rc = await s.Receptor("casa");
        await s.Ok("equipe", "POST", $"/equipe/lotes/{lotes[0]}/reserva", new { receptorId = rc });
        await s.Ok("casa", "POST", $"/receptor/lotes/{lotes[0]}/confirmacao", new { recebidoG = 8_000 });
        Assert.Equal(8_000, await s.Total());

        var a = await s.Ok("p", "GET", rastro);
        Assert.Equal((14_000, false, 2), (a.GetProperty("quantidadeG").GetInt32(), a.GetProperty("encerrado").GetBoolean(), a.GetProperty("caixa").GetArrayLength()));
        Assert.Equal([true, false], a.GetProperty("caixa").EnumerateArray().Select(c => c.GetProperty("encerrado").GetBoolean()));
        Assert.DoesNotContain("Fulana", a.ToString());
    }
}

public class ReceitasTestes
{
    private static object Receita(string titulo, bool publicar = false, string? alergenicos = "nenhum", string tipo = "receita") =>
        new { tipo, titulo, categoria = "doces", ingredientes = "3 bananas", preparo = "Bata.\nAsse.", alergenicos, autor = "Dona Rara", publicar, autorizado = publicar, consentimento = true };

    [Fact]
    public async Task Receita_do_site_passa_pela_equipe_antes_de_aparecer()
    {
        await using var s = await new Sistema().Pronto(real: true);
        await s.Falha(HttpStatusCode.BadRequest, "autorizar", "p", "POST", "/receitas", new { tipo = "dica", titulo = "T", preparo = "P" });
        await s.Ok("p", "POST", "/receitas", Receita("Bolo", alergenicos: null));
        Assert.DoesNotContain("Bolo", (await s.Ok("coord", "GET", "/equipe/auditoria")).ToString());
        Assert.Equal(0, (await s.Ok("p", "GET", "/site")).GetProperty("receitas").GetArrayLength());
        Assert.Contains((await s.Ok("equipe", "GET", "/equipe/painel")).GetProperty("tarefas").EnumerateArray(), t => t.GetProperty("tipo").GetString() == "receita");
        var id = (await s.Ok("equipe", "GET", "/equipe/receitas"))[0].GetProperty("id").GetInt32();
        await s.Falha(HttpStatusCode.BadRequest, "alergênicos", "equipe", "PUT", $"/equipe/receitas/{id}", Receita("Bolo", true, null));
        await s.Ok("equipe", "PUT", $"/equipe/receitas/{id}", Receita("Bolo de banana", true));
        Assert.Equal("Bolo de banana", (await s.Ok("p", "GET", "/site")).GetProperty("receitas")[0].GetProperty("titulo").GetString());

        // A foto só é pública enquanto a receita está publicada; PDF e outras fotos nunca são.
        var foto = (await s.Anexar("equipe", $"receita/{id}", Arquivos.Foto)).Corpo.GetProperty("id").GetInt32();
        var segunda = (await s.Anexar("equipe", $"receita/{id}", Arquivos.Foto)).Corpo.GetProperty("id").GetInt32();
        var interna = (await s.Anexar("equipe", "entrega/diagnostico", Arquivos.Foto)).Corpo.GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.OK, (await s.Pedir("p", "GET", $"/livro/fotos/{foto}")).StatusCode);
        foreach (var x in new[] { segunda, interna }) await s.Falha(HttpStatusCode.NotFound, "Foto", "p", "GET", $"/livro/fotos/{x}");
        await s.Ok("equipe", "PUT", $"/equipe/receitas/{id}", Receita("Bolo de banana"));
        await s.Falha(HttpStatusCode.NotFound, "Foto", "p", "GET", $"/livro/fotos/{foto}");
        await s.Falha(HttpStatusCode.Forbidden, "coordenação", "equipe", "DELETE", $"/equipe/receitas/{id}");
        await s.Ok("coord", "DELETE", $"/equipe/receitas/{id}");
        Assert.Equal(1, s.NoBanco(db => db.Anexos.Count()));
    }

    [Fact]
    public async Task Livro_reune_o_publicado_e_so_abre_quando_a_coordenacao_quer()
    {
        await using var s = await new Sistema().Pronto(real: true);
        var livro = new { titulo = "Nosso livro", apresentacao = "Olá.", liberado = true };
        await s.Falha(HttpStatusCode.BadRequest, "pelo menos uma receita", "coord", "PUT", "/equipe/livro", livro);
        await s.Ok("equipe", "POST", "/equipe/receitas", Receita("Bolo", true));
        await s.Ok("equipe", "POST", "/equipe/receitas", Receita("Congelar", true, tipo: "dica"));
        await s.Ok("equipe", "POST", "/equipe/receitas", Receita("Rascunho"));
        await s.Ok("equipe", "POST", "/equipe/receitas?caderno=teste", Receita("Teste", true));
        var e = (await s.Ok("equipe", "POST", "/equipe/ensaios", new { nome = "Farinha", familia = "farinhas", data = Hoje, processo = "p", responsavel = "r", resultado = "promissor", umidade = 8, ingredientes = new[] { new { nome = "Banana", brutoG = 100, liquidoG = 80 } } })).GetProperty("id").GetInt32();
        var p = (await s.Ok("equipe", "POST", "/equipe/prototipos", new { ensaioId = e })).GetProperty("id").GetInt32();
        await s.Ok("equipe", "PUT", $"/equipe/prototipos/{p}", new { nome = "Farinha", uso = "educativo", modoPreparo = "m", pontosControle = "c", alergenicos = "a", publicado = true });

        await s.Falha(HttpStatusCode.NotFound, "escrito", "p", "GET", "/livro");
        await s.Falha(HttpStatusCode.Forbidden, "perfil", "equipe", "PUT", "/equipe/livro", livro);
        await s.Ok("coord", "PUT", "/equipe/livro", livro);
        var l = await s.Ok("p", "GET", "/livro");
        int Quantos(string lista) => l.GetProperty(lista).GetArrayLength();
        Assert.Equal(("Nosso livro", 1, 1, 1), (l.GetProperty("titulo").GetString(), Quantos("receitas"), Quantos("dicas"), Quantos("fichas")));
        Assert.Equal(80, l.GetProperty("fichas")[0].GetProperty("ingredientes")[0].GetProperty("liquidoG").GetInt32());
        Assert.Equal(1, (await s.Ok("equipe", "GET", "/equipe/livro?caderno=teste")).GetProperty("receitas").GetArrayLength());
    }

    private static string Hoje => Sistema.Hoje;
}

public class BancoTestes
{
    /// <summary>Quem já usa o sistema não perde nada ao atualizar.</summary>
    [Fact]
    public async Task Atualizacao_preserva_o_que_ja_existia()
    {
        await using var db = new Banco(new DbContextOptionsBuilder<Banco>().UseSqlite("Data Source=:memory:").Options);
        await db.Database.OpenConnectionAsync();
        await db.GetService<IMigrator>().MigrateAsync("Inicial");
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO Oficinas (Id, Titulo, Situacao, Simulado) VALUES (1, 'A', 'Aberta', 0), (2, 'B', 'Aberta', 0);
            INSERT INTO Ofertantes (Id, Simulado, Ativo) VALUES (1, 0, 1);
            INSERT INTO Ofertas (Id, Acompanhamento, Alimento, QuantidadeG, RetirarAte, Condicao, ConsentimentoEm, Situacao, Simulado, CriadaEm) VALUES (1, 'X', 'Banana', 1000, 0, 'Maduro', 0, 'Recebida', 0, 0);
            INSERT INTO Lotes (Id, OfertaId, OfertanteId, Alimento, RecebidoEm, RecebidoG, Criterios, Situacao, Simulado) VALUES (1, 1, 1, 'Banana', '2026-12-20', 1000, '[]', 'EmTriagem', 0);
            """);
        await db.Database.MigrateAsync();
        var oferta = await db.Ofertas.Include(o => o.Lotes).SingleAsync();
        Assert.Equal((0, 1), (oferta.Produtos.Count, oferta.Lotes.Count));
        Assert.Equal(2, (await db.Oficinas.Select(o => o.AvaliacaoCodigo).ToListAsync()).Where(c => c.Length == 12).Distinct().Count());
        Assert.False(db.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task Demonstracao_abre_com_todos_os_exemplos()
    {
        await using var db = new Banco(new DbContextOptionsBuilder<Banco>().UseSqlite("Data Source=:memory:").Options);
        await db.Database.OpenConnectionAsync();
        await db.Database.MigrateAsync();
        await Demonstracao.SemearAsync(db, new Relogio(TimeProvider.System), Demonstracao.Acessos(sortear: false));
        Assert.True(await db.Receitas.CountAsync(r => r.Situacao == SituacaoReceita.Publicada) >= 8);
        Assert.True(await db.Ofertas.AnyAsync(o => o.Alimento == "Caixa com abobrinha, pepino e pimentão"));
        Assert.Equal(6, await db.Avaliacoes.CountAsync());
        Assert.Equal(4, await db.Paradas.CountAsync(p => p.Publicada));
        Assert.Equal(9, await db.Notas.CountAsync());
        Assert.Equal(8, await db.Riscos.CountAsync());
    }
}

public class QuemFazTestes
{
    [Fact]
    public async Task So_aparece_no_site_quem_autorizou_e_a_foto_some_junto()
    {
        await using var s = await new Sistema().Pronto(real: true);
        async Task<List<string?>> NoSite() => [.. (await s.Ok("p", "GET", "/quem-faz")).GetProperty("integrantes").EnumerateArray().Select(i => i.GetProperty("nome").GetString())];
        string[] proponentes = ["Lais Pagung Ribeiro", "Luana Evelyn Rosa de Sousa"];
        Assert.Equal(proponentes, await NoSite());

        object Pessoa(string nome, bool autorizado, bool publicar, string? link = null) => new { nome, papel = "estagiario", funcao = "Ensaios", autorizadoEm = autorizado ? Sistema.Hoje : null, autorizacaoOnde = "Pasta 1", publicar, link };
        await s.Falha(HttpStatusCode.Forbidden, "perfil", "equipe", "POST", "/equipe/integrantes", Pessoa("Zilda Rara", true, true));
        await s.Falha(HttpStatusCode.BadRequest, "autorizado por escrito", "coord", "POST", "/equipe/integrantes", Pessoa("Zilda Rara", false, true));
        await s.Falha(HttpStatusCode.BadRequest, "https", "coord", "POST", "/equipe/integrantes", Pessoa("Zilda Rara", true, true, "javascript:alert(1)"));
        var id = (await s.Ok("coord", "POST", "/equipe/integrantes", Pessoa("Zilda Rara", true, false))).GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.Forbidden, (await s.Anexar("equipe", $"integrante/{id}", Arquivos.Foto, "a.jpg")).Status);
        var foto = (await s.Anexar("coord", $"integrante/{id}", Arquivos.Foto, "zilda.jpg")).Corpo.GetProperty("id").GetInt32();
        Assert.DoesNotContain("Zilda Rara", await NoSite());
        await s.Falha(HttpStatusCode.NotFound, "não encontrada", "p", "GET", $"/quem-faz/fotos/{foto}");

        await s.Ok("coord", "PUT", $"/equipe/integrantes/{id}", Pessoa("Zilda Rara", true, true));
        Assert.Contains("Zilda Rara", await NoSite());
        Assert.Contains("Zilda Rara", (await s.Ok("p", "GET", "/site")).GetProperty("projeto").GetProperty("equipe").ToString());
        var r = await s.Pedir("p", "GET", $"/quem-faz/fotos/{foto}");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.DoesNotContain("zilda", r.Content.Headers.ToString());

        // Termo de parceiro nunca sai por esta porta, e aqui só entra imagem.
        var termo = (await s.Ok("coord", "POST", "/equipe/ofertantes", new { nome = "Fulana", contato = "27988887777" })).GetProperty("id").GetInt32();
        var pdf = (await s.Anexar("coord", $"ofertante/{termo}", Arquivos.Pdf)).Corpo.GetProperty("id").GetInt32();
        await s.Falha(HttpStatusCode.NotFound, "não encontrada", "p", "GET", $"/quem-faz/fotos/{pdf}");
        Assert.Equal(HttpStatusCode.UnsupportedMediaType, (await s.Anexar("coord", "marca/projeto", Arquivos.Pdf)).Status);
        var marca = (await s.Anexar("coord", "marca/projeto", Arquivos.Foto, "marca.jpg")).Corpo.GetProperty("id").GetInt32();
        Assert.Equal(marca, Assert.Single((await s.Ok("p", "GET", "/quem-faz")).GetProperty("marcas").EnumerateArray()).GetInt32());

        await s.Ok("coord", "DELETE", $"/equipe/integrantes/{id}");
        await s.Falha(HttpStatusCode.NotFound, "não encontrada", "p", "GET", $"/quem-faz/fotos/{foto}");
        Assert.Equal(0, s.NoBanco(db => db.Anexos.Count(a => a.Tipo == TipoAnexo.Integrante)));
        Assert.DoesNotContain("Zilda", (await s.Ok("coord", "GET", "/equipe/auditoria")).ToString());
    }

    [Fact]
    public async Task Proponente_se_edita_como_qualquer_pessoa()
    {
        await using var s = await new Sistema().Pronto(real: false);
        async Task<List<JsonElement>> NoSite() => [.. (await s.Ok("p", "GET", "/quem-faz")).GetProperty("integrantes").EnumerateArray()];
        var p = (await s.Ok("coord", "GET", "/equipe/integrantes")).EnumerateArray().First(i => i.GetProperty("proponente").GetBoolean());
        var rota = $"/equipe/integrantes/{p.GetProperty("id").GetInt32()}";
        // Sem autorização, o nome da proposta pública aparece; o resto fica guardado.
        await s.Ok("coord", "PUT", rota, new { nome = "Laís Pagung Ribeiro", papel = "docente", funcao = "Cozinha", sobre = "Texto", publicar = true });
        var i = (await NoSite())[0];
        Assert.Equal(("Laís Pagung Ribeiro", "Cozinha", JsonValueKind.Null), (i.GetProperty("nome").GetString(), i.GetProperty("funcao").GetString(), i.GetProperty("sobre").ValueKind));
        await s.Falha(HttpStatusCode.BadRequest, "guardada", "coord", "PUT", rota, new { nome = "Laís Pagung Ribeiro", papel = "coordenacao", sobre = "Texto", autorizadoEm = Sistema.Hoje, publicar = true });
        await s.Ok("coord", "PUT", rota, new { nome = "Laís Pagung Ribeiro", papel = "coordenacao", sobre = "Texto", autorizadoEm = Sistema.Hoje, autorizacaoOnde = "Pasta 1", publicar = true });
        Assert.Equal("Texto", (await NoSite())[0].GetProperty("sobre").GetString());
        await s.Ok("coord", "DELETE", rota);
        Assert.Equal("Luana Evelyn Rosa de Sousa", Assert.Single(await NoSite()).GetProperty("nome").GetString());
    }
}

public class RoteiroTestes
{
    private static object Parada(bool publicar, string? fontes = "Prefeitura | https://exemplo.test/a", string? pendencia = null, string? credito = null) => new
    {
        ingrediente = "Jiló", regiao = "Serra", ondeProduz = "Aqui.", naCozinha = "Refogado.", familia = "conservas", tecnica = "Picles.", cultura = "História.", fontes, pendencia, creditoFoto = credito, publicar,
    };

    [Fact]
    public async Task Parada_so_vai_para_o_site_com_fonte_e_sem_pendencia()
    {
        await using var s = await new Sistema().Pronto(real: false);
        async Task<List<JsonElement>> NoSite() => [.. (await s.Ok("p", "GET", "/roteiro")).EnumerateArray()];
        await s.Ok("equipe", "POST", "/equipe/roteiro/modelo");
        await s.Falha(HttpStatusCode.Conflict, "já tem", "equipe", "POST", "/equipe/roteiro/modelo");
        Assert.Empty(await NoSite());
        Assert.False((await s.Ok("p", "GET", "/site")).GetProperty("roteiroAberto").GetBoolean());
        var modelo = (await s.Ok("equipe", "GET", "/equipe/roteiro")).EnumerateArray().ToList();
        Assert.Equal(5, modelo.Count);
        Assert.All(modelo, m => Assert.All(m.GetProperty("conteudo").GetProperty("fontes").EnumerateArray(), f => Assert.StartsWith("https://", f.GetProperty("link").GetString())));

        await s.Falha(HttpStatusCode.BadRequest, "de onde veio", "equipe", "POST", "/equipe/roteiro", Parada(true, fontes: null));
        await s.Falha(HttpStatusCode.BadRequest, "conferir", "equipe", "POST", "/equipe/roteiro", Parada(true, pendencia: "Ligar"));
        await s.Falha(HttpStatusCode.BadRequest, "nome |", "equipe", "POST", "/equipe/roteiro", Parada(false, fontes: "Site | javascript://x"));
        var id = (await s.Ok("equipe", "POST", "/equipe/roteiro", Parada(true))).GetProperty("id").GetInt32();
        Assert.Equal("Jiló", Assert.Single(await NoSite()).GetProperty("ingrediente").GetString());

        // A foto só aparece com crédito, e some quando a parada sai do site.
        var foto = (await s.Anexar("equipe", $"parada/{id}", Arquivos.Foto)).Corpo.GetProperty("id").GetInt32();
        await s.Falha(HttpStatusCode.NotFound, "Foto", "p", "GET", $"/roteiro/fotos/{foto}");
        await s.Ok("equipe", "PUT", $"/equipe/roteiro/{id}", Parada(true, credito: "Fulana, com autorização"));
        Assert.Equal(HttpStatusCode.OK, (await s.Pedir("p", "GET", $"/roteiro/fotos/{foto}")).StatusCode);
        await s.Ok("equipe", "PUT", $"/equipe/roteiro/{id}", Parada(false, credito: "Fulana, com autorização"));
        await s.Falha(HttpStatusCode.NotFound, "Foto", "p", "GET", $"/roteiro/fotos/{foto}");

        var ids = (await s.Ok("equipe", "GET", "/equipe/roteiro")).EnumerateArray().Select(p => p.GetProperty("id").GetInt32()).Reverse().ToList();
        await s.Falha(HttpStatusCode.Conflict, "mudou", "equipe", "PUT", "/equipe/roteiro/ordem", new { ids = ids.Skip(1) });
        await s.Ok("equipe", "PUT", "/equipe/roteiro/ordem", new { ids });
        Assert.Equal(ids, (await s.Ok("equipe", "GET", "/equipe/roteiro")).EnumerateArray().Select(p => p.GetProperty("id").GetInt32()));
        await s.Falha(HttpStatusCode.Forbidden, "perfil", "equipe", "DELETE", $"/equipe/roteiro/{id}");
        await s.Ok("coord", "DELETE", $"/equipe/roteiro/{id}");
        Assert.Equal(0, s.NoBanco(db => db.Anexos.Count()));
    }

    [Fact]
    public async Task Inicio_do_projeto_muda_todos_os_prazos()
    {
        await using var s = await new Sistema().Pronto(real: false);
        async Task<string?> Primeiro() => (await s.Ok("p", "GET", "/site")).GetProperty("projeto").GetProperty("meses")[0].ToString();
        Assert.Contains("\"jan\",\"ano\":2027", await Primeiro());
        await s.Falha(HttpStatusCode.Forbidden, "perfil", "equipe", "PUT", "/equipe/inicio", new { mes = "2027-02" });
        foreach (var errado in new[] { "2025-01", "2028-01", "janeiro", null }) await s.Falha(HttpStatusCode.BadRequest, "Mês de início", "coord", "PUT", "/equipe/inicio", new { mes = errado });
        await s.Ok("coord", "PUT", "/equipe/inicio", new { mes = "2027-02" });
        Assert.Contains("\"fev\",\"ano\":2027", await Primeiro());
    }
}
