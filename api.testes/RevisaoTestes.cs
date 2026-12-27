using System.Data.Common;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using RedeSolidaria.Dados;
using RedeSolidaria.Dominio;
using RedeSolidaria.Servicos;

namespace RedeSolidaria.Testes;

/// <summary>Uma prova para cada falha que a segunda revisão, feita com o sistema pronto, encontrou.</summary>
public class RevisaoOficinaTestes
{
    private static readonly int[] NaoSei = [.. Questionario.Perguntas.Select(p => p.Opcoes.Count - 1)];
    private static object Dados(DateTimeOffset? data, string situacao = "aberta") => new { titulo = "Oficina da Zuleica", data, situacao };

    private static async Task<int> Oficina(Sistema s, DateTimeOffset data) => (await s.Ok("equipe", "POST", "/equipe/oficinas", Dados(data))).GetProperty("id").GetInt32();
    private static async Task<JsonElement> Ver(Sistema s, string quem = "equipe") => (await s.Ok(quem, "GET", "/equipe/formacao")).GetProperty("oficinas")[0];
    private static void Mudar(Sistema s, DateTimeOffset data) => s.NoBanco(db => { db.Oficinas.Single().Data = data; return db.SaveChanges(); });

    [Fact]
    public async Task Chamada_feita_no_dia_antes_do_horario_encerra_a_oficina()
    {
        await using var s = await new Sistema().Pronto(real: true);
        var agora = Relogio.Local(DateTimeOffset.UtcNow);
        var fimDoDia = new DateTimeOffset(agora.Date.AddHours(23).AddMinutes(59), agora.Offset);
        var id = await Oficina(s, fimDoDia);
        var pessoa = await s.Incluir(id, "Ana Souza");
        await s.Ok("equipe", "PUT", $"/equipe/oficinas/{id}/presenca", new { presentes = new[] { pessoa } });
        Assert.Equal("realizada", (await Ver(s)).GetProperty("situacao").GetString());
        Assert.Equal(1, await s.Indicador("pessoas"));
        await s.Ok("equipe", "PUT", $"/equipe/oficinas/{id}", Dados(fimDoDia, "realizada")); // Ainda dá para editar antes do horário.
    }

    [Fact]
    public async Task Oficina_cancelada_continua_com_data_e_o_prazo_dos_contatos_vale()
    {
        await using var s = await new Sistema().Pronto(real: true);
        var id = await Oficina(s, Sistema.Futuro);
        await s.Incluir(id, "Ana Souza");
        await s.Ok("equipe", "PUT", $"/equipe/oficinas/{id}", Dados(null, "cancelada"));
        Assert.NotNull(s.NoBanco(db => db.Oficinas.Single().Data));
    }

    [Fact]
    public async Task Resposta_que_ja_mostrou_o_resultado_nao_reabre_com_data_nova_nem_com_cancelamento()
    {
        await using var s = await new Sistema().Pronto(real: true);
        var id = await Oficina(s, DateTimeOffset.UtcNow.AddMinutes(-1));
        foreach (var nome in new[] { "Ana Souza", "Bia Lima", "Caio Reis", "Davi Melo" }) await s.Incluir(id, nome);
        var codigo = s.NoBanco(db => db.Oficinas.Single().AvaliacaoCodigo);
        object Ficha(string momento) => new { momento, respostas = NaoSei, preparo = "sim" };
        for (var i = 0; i < 3; i++) await s.Ok("p", "POST", $"/avaliacoes/{codigo}", Ficha("antes"));
        async Task<JsonValueKind> Media(string momento = "antes") => (await s.Ok("equipe", "GET", $"/equipe/oficinas/{id}/avaliacao")).GetProperty(momento).GetProperty("media").ValueKind;

        // Cancelar mostraria a média agora e, ao desfazer, mostraria de novo com mais uma resposta.
        await s.Ok("equipe", "PUT", $"/equipe/oficinas/{id}", Dados(DateTimeOffset.UtcNow.AddMinutes(-1), "cancelada"));
        Assert.Equal(JsonValueKind.Null, await Media());
        await s.Ok("equipe", "PUT", $"/equipe/oficinas/{id}", Dados(DateTimeOffset.UtcNow.AddMinutes(-1)));

        Mudar(s, DateTimeOffset.UtcNow.AddDays(-4));
        Assert.Equal(JsonValueKind.Number, await Media());
        await s.Ok("coord", "PUT", $"/equipe/oficinas/{id}", Dados(DateTimeOffset.UtcNow.AddMinutes(-1)));
        await s.Falha(HttpStatusCode.Conflict, "respostas de antes", "p", "POST", $"/avaliacoes/{codigo}", Ficha("antes"));
        Assert.Equal(JsonValueKind.Number, await Media());
        Assert.Contains("respostas que não mudam mais", (await s.Ok("coord", "GET", "/equipe/auditoria")).ToString());

        // As do fim ainda não tinham aparecido: continuam entrando, e escondidas até encerrar.
        for (var i = 0; i < 3; i++) await s.Ok("p", "POST", $"/avaliacoes/{codigo}", Ficha("depois"));
        Assert.Equal(JsonValueKind.Null, await Media("depois"));
        var final = (await s.Ok("equipe", "GET", "/equipe/relatorio-final")).GetProperty("oficinas");
        Assert.Equal((JsonValueKind.Number, JsonValueKind.Null), (final.GetProperty("antes").GetProperty("media").ValueKind, final.GetProperty("depois").GetProperty("media").ValueKind));
        await s.Ok("equipe", "POST", $"/equipe/oficinas/{id}/avaliacao/encerramento");
        Assert.Equal(JsonValueKind.Number, await Media("depois"));
        await s.Falha(HttpStatusCode.Conflict, "já foi encerrado", "p", "POST", $"/avaliacoes/{codigo}", Ficha("depois"));

        // Com os dois resultados à mostra, a data nova não reabre nada.
        await s.Ok("coord", "DELETE", $"/equipe/oficinas/{id}/avaliacao");
        foreach (var momento in new[] { "antes", "antes", "antes", "depois", "depois", "depois" }) await s.Ok("p", "POST", $"/avaliacoes/{codigo}", Ficha(momento));
        Mudar(s, DateTimeOffset.UtcNow.AddDays(-4));
        await s.Ok("coord", "PUT", $"/equipe/oficinas/{id}", Dados(DateTimeOffset.UtcNow.AddMinutes(-1)));
        foreach (var momento in new[] { "antes", "depois" }) await s.Falha(HttpStatusCode.Conflict, "já foi encerrado", "p", "POST", $"/avaliacoes/{codigo}", Ficha(momento));
    }

    [Fact]
    public async Task Depois_do_prazo_a_equipe_so_retira_o_uso_da_imagem()
    {
        await using var s = await new Sistema().Pronto(real: true);
        var id = await Oficina(s, Sistema.Futuro);
        await s.Ok("p", "POST", $"/oficinas/{id}/inscricoes", new { nome = "Ana Souza", menor = true, responsavel = "Mãe Souza", contatoResponsavel = "27966665555", consentimento = true });
        var pessoa = s.NoBanco(db => db.Inscricoes.Single().Id);
        var rota = $"/equipe/inscricoes/{pessoa}/autorizacoes";
        Mudar(s, DateTimeOffset.UtcNow.AddDays(-20));
        // A resposta não pode contar para a equipe que a pessoa é menor de idade.
        await s.Falha(HttpStatusCode.Forbidden, "coordenação", "equipe", "PUT", rota, new { responsavel = false, imagem = true });
        await s.Ok("coord", "PUT", rota, new { responsavel = true, imagem = true });
        Assert.Equal(JsonValueKind.Null, (await Ver(s)).GetProperty("inscricoes")[0].GetProperty("autorizacaoEm").ValueKind);
        await s.Ok("equipe", "PUT", rota, new { responsavel = false, imagem = false });
        var i = (await Ver(s, "coord")).GetProperty("inscricoes")[0];
        Assert.Equal((Sistema.Hoje, false), (i.GetProperty("autorizacaoEm").GetString(), i.GetProperty("imagemAutorizada").GetBoolean()));

        // Com os contatos apagados no prazo, ainda dá para corrigir o nome.
        await s.Ok("coord", "DELETE", $"/equipe/oficinas/{id}/contatos");
        await s.Ok("coord", "PUT", $"/equipe/inscricoes/{pessoa}", new { nome = "Ana Clara Souza", menor = true });
        Assert.Equal("Ana Clara Souza", (await Ver(s)).GetProperty("inscricoes")[0].GetProperty("nome").GetString());
    }

    [Fact]
    public async Task Coordenacao_e_lembrada_uma_semana_antes_do_fim_do_prazo()
    {
        await using var s = await new Sistema().Pronto(real: true);
        var id = await Oficina(s, Sistema.Futuro);
        await s.Ok("p", "POST", $"/oficinas/{id}/inscricoes", new { nome = "Ana Souza", menor = false, contato = "27966665555", consentimento = true });
        Mudar(s, DateTimeOffset.UtcNow.AddDays(-20));
        async Task<JsonElement[]> Avisos(int prazoDias)
        {
            await s.Ok("coord", "PUT", "/equipe/contato", new { contato = "privacidade@t.test", prazoDias });
            return [.. (await s.Ok("coord", "GET", "/equipe/painel")).GetProperty("tarefas").EnumerateArray().Where(t => t.GetProperty("tipo").GetString() == "privacidade")];
        }
        Assert.Empty(await Avisos(28));
        var antes = Assert.Single(await Avisos(27));
        Assert.StartsWith("Apague os contatos até", antes.GetProperty("detalhe").GetString());
        Assert.False(antes.GetProperty("urgente").GetBoolean());
        Assert.StartsWith("Os contatos passaram", Assert.Single(await Avisos(19)).GetProperty("detalhe").GetString());
        await s.Falha(HttpStatusCode.BadRequest, "5 dias", "coord", "PUT", "/equipe/contato", new { contato = "privacidade@t.test", prazoDias = 4 });
    }

    [Fact]
    public async Task Resposta_da_inscricao_nao_conta_quem_ja_esta_na_lista()
    {
        await using var s = await new Sistema().Pronto(real: true);
        var (com, sem) = (await Oficina(s, Sistema.Futuro), await Oficina(s, Sistema.Futuro));
        await s.Incluir(com, "Zenilda Rara");
        // Inscrições que chegaram de outra rede, com o contato que o curioso quer testar.
        s.NoBanco(db =>
        {
            foreach (var nome in new[] { "Ana", "Bia", "Caio" }) db.Inscricoes.Add(new() { OficinaId = com, Nome = nome, ChaveNome = nome, Contato = "(27) 95555-4444", PeloSite = true });
            return db.SaveChanges();
        });
        foreach (var contato in new[] { "27955554444", "curioso@t.test" })
        {
            async Task<List<string>> Respostas(int oficina)
            {
                List<string> l = [];
                foreach (var nome in new[] { "Um Souza", "Dois Souza", "Zenilda Rara", "Quatro Souza" })
                {
                    var r = await s.Pedir("p", "POST", $"/oficinas/{oficina}/inscricoes", new { nome, menor = false, contato, consentimento = true });
                    var corpo = JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement;
                    l.Add($"{(int)r.StatusCode} {(r.IsSuccessStatusCode ? corpo.ToString() : corpo.GetProperty("detail").GetString())}");
                }
                return l;
            }
            var respostas = await Respostas(com);
            Assert.StartsWith("409", respostas[3]);
            Assert.Equal(await Respostas(sem), respostas);
        }
    }

    [Fact]
    public async Task Quem_so_recebeu_aguarde_consegue_se_inscrever_depois()
    {
        var relogio = new Adiantado();
        await using var s = await new Sistema { Mais = b => b.ConfigureTestServices(x => x.AddSingleton<TimeProvider>(relogio)) }.Pronto(real: true);
        var id = await Oficina(s, Sistema.Futuro);
        var rota = $"/oficinas/{id}/inscricoes";
        object Pessoa(int n) => new { nome = $"Pessoa {n}", menor = false, contato = $"p{n}@t.test", consentimento = true };
        for (var i = 0; i < 40; i++) await s.Ok("p", "POST", rota, Pessoa(i));
        for (var i = 0; i < 5; i++) await s.Falha(HttpStatusCode.TooManyRequests, "Aguarde", "p", "POST", rota, Pessoa(41));
        relogio.Mais = TimeSpan.FromMinutes(61);
        await s.Ok("p", "POST", rota, Pessoa(41));
    }

    [Fact]
    public async Task Historico_guarda_o_numero_da_oficina_e_nao_o_titulo()
    {
        await using var s = await new Sistema().Pronto(real: true);
        var id = await Oficina(s, DateTimeOffset.UtcNow.AddMinutes(-1));
        var pessoa = await s.Incluir(id, "Ana Souza");
        await s.Ok("equipe", "PUT", $"/equipe/oficinas/{id}/presenca", new { presentes = new[] { pessoa } });
        await s.Ok("equipe", "PUT", $"/equipe/oficinas/{id}", new { titulo = "Oficina da Zuleica e da Beltrana", data = DateTimeOffset.UtcNow.AddMinutes(-1), situacao = "realizada" });
        foreach (var nome in new[] { "Bia Lima", "Caio Reis" }) await s.Incluir(id, nome);
        var codigo = s.NoBanco(db => db.Oficinas.Single().AvaliacaoCodigo);
        for (var i = 0; i < 3; i++) await s.Ok("p", "POST", $"/avaliacoes/{codigo}", new { momento = "depois", respostas = NaoSei, preparo = "sim" });
        await s.Ok("equipe", "POST", $"/equipe/oficinas/{id}/avaliacao/encerramento");
        await s.Ok("coord", "DELETE", $"/equipe/oficinas/{id}/avaliacao");
        await s.Ok("coord", "DELETE", $"/equipe/oficinas/{id}/contatos");
        var historico = (await s.Ok("coord", "GET", "/equipe/auditoria")).ToString();
        Assert.Contains($"oficina {id}", historico);
        Assert.DoesNotContain("Zuleica", historico);
        Assert.DoesNotContain("Beltrana", historico);
    }
}

public class RevisaoDadosTestes
{
    /// <summary>Faz outra pessoa gravar logo depois da primeira leitura.</summary>
    private sealed class NoMeio(Func<Task> acao) : DbCommandInterceptor
    {
        private int _leituras;
        public override async ValueTask<DbDataReader> ReaderExecutedAsync(DbCommand c, CommandExecutedEventData e, DbDataReader lido, CancellationToken ct = default)
        {
            if (Interlocked.Increment(ref _leituras) == 1) await acao();
            return lido;
        }
    }

    [Fact]
    public async Task Registro_novo_durante_a_conferencia_nao_vira_alarme_falso()
    {
        await using var s = await new Sistema().Pronto(real: true);
        var conexao = s.NoBanco(db => db.Database.GetConnectionString()!);
        var outra = new NoMeio(() => s.Ok("coord", "PUT", "/equipe/contato", new { contato = "outro@t.test" }));
        await using var db = new Banco(new DbContextOptionsBuilder<Banco>().UseSqlite(conexao).AddInterceptors(outra).Options);
        Assert.Null((await new AuditoriaService(db, null!, null!).ConferirAsync(default)).Problema);
    }

    [Fact]
    public async Task Planilha_do_historico_diz_que_a_senha_foi_trocada_no_servidor()
    {
        await using var s = await new Sistema().Pronto(real: true);
        using (var escopo = s.Services.CreateScope()) await escopo.ServiceProvider.GetRequiredService<IAcessoService>().NovaSenhaPeloServidorAsync("e@t.test", default);
        Assert.Contains("No servidor", await (await s.Pedir("coord", "GET", "/equipe/auditoria/planilha")).Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Corrigir_a_oferta_nao_devolve_dados_a_um_cadastro_apagado()
    {
        await using var s = await new Sistema().Pronto(real: true);
        await s.Ok("p", "POST", "/ofertas", Sistema.Oferta());
        await s.Ok("equipe", "POST", "/equipe/ofertas/1/ofertante");
        await s.Ok("coord", "DELETE", "/equipe/ofertantes/1/dados");
        await s.Ok("coord", "PUT", "/equipe/ofertas/1/contato", new { nome = "Fulana", contato = "27 95555-4444", local = "Rua B" });
        var o = s.NoBanco(db => db.Ofertantes.AsNoTracking().Single());
        Assert.Equal((Regras.DadosApagados, null, null), (o.Nome, o.Contato, o.Local));
    }

    [Fact]
    public async Task Meta_batida_continua_batida_quando_quem_doou_pede_para_apagar_os_dados()
    {
        await using var s = await new Sistema().Pronto(real: true);
        var lote = await s.LoteTriado(5_000, "doacao");
        var casa = await s.Receptor("casa");
        await s.Ok("casa", "POST", $"/receptor/lotes/{lote}/reserva");
        await s.Ok("casa", "POST", $"/receptor/lotes/{lote}/confirmacao", new { recebidoG = 5_000 });
        Assert.Equal(2, await s.Indicador("anuencias"));
        await s.Ok("coord", "DELETE", $"/equipe/ofertantes/{s.NoBanco(db => db.Ofertantes.Single().Id)}/dados");
        await s.Ok("coord", "PUT", $"/equipe/receptores/{casa}", new { nome = "Inst casa", rtNome = "Nutri", rtRegistro = "CRN 1", anuenciaEm = Sistema.Hoje, anuenciaEvidencia = "termo", ativo = false });
        Assert.Equal(2, await s.Indicador("anuencias"));
    }

    [Fact]
    public async Task Corrigir_a_oferta_corrige_o_cadastro_que_nasceu_dela()
    {
        await using var s = await new Sistema().Pronto(real: true);
        await s.Ok("p", "POST", "/ofertas", Sistema.Oferta());
        await s.Ok("equipe", "POST", "/equipe/ofertas/1/ofertante");
        await s.Ok("coord", "PUT", "/equipe/ofertantes/1", new { nome = "Fulana de Tal", contato = "(27) 98888-7777", local = "Rua A" });
        await s.Ok("coord", "PUT", "/equipe/ofertas/1/contato", new { nome = "Fulaninha", contato = "27 95555-4444", local = "Rua B" });
        // O nome já tinha sido corrigido em Parceiros e fica como está.
        Assert.Equal(("Fulana de Tal", "Rua B"), s.NoBanco(db => db.Ofertantes.Select(o => new { o.Nome, o.Local }).AsEnumerable().Select(o => (o.Nome, o.Local!)).Single()));
        Assert.EndsWith("95555-4444", s.NoBanco(db => db.Ofertantes.Single().Contato));
    }

    [Fact]
    public async Task Busca_acha_numero_com_codigo_do_pais_arquivo_credito_e_registro()
    {
        await using var s = await new Sistema().Pronto(real: true);
        var de = (await s.Ok("coord", "POST", "/equipe/ofertantes", new { nome = "Feira", contato = "(27) 91234-5678" })).GetProperty("id").GetInt32();
        await s.Anexar("coord", $"ofertante/{de}", Arquivos.Pdf, "termo da Zenilda.pdf");
        await s.Ok("coord", "POST", "/equipe/receptores", new { nome = "Casa", rtNome = "Nutri", rtRegistro = "CRN Zenilda 9" });
        s.NoBanco(db => { db.Paradas.Add(new() { Ingrediente = "Banana", Regiao = "R", OndeProduz = "O", NaCozinha = "N", Tecnica = "Assar", Cultura = "C", CreditoFoto = "Zenilda Rara" }); return db.SaveChanges(); });
        async Task<List<(string?, string?)>> Buscar(string texto) =>
            [.. (await s.Ok("coord", "POST", "/equipe/pessoas/busca", new { texto })).EnumerateArray().Select(x => (x.GetProperty("onde").GetString(), x.GetProperty("link").GetString()))];
        foreach (var numero in new[] { "+55 27 91234 5678", "(027) 91234-5678", "27912345678", "91234-5678" }) Assert.Equal([("Quem doa", "/equipe/parceiros")], await Buscar(numero));
        var achados = await Buscar("zenilda");
        Assert.Contains(("Nome de arquivo", "/equipe/parceiros"), achados);
        Assert.Contains(achados, x => x.Item1!.StartsWith("Roteiro"));
        Assert.Equal(3, achados.Count);
        Assert.Contains((await Buscar("e@t.test")), x => x.Item2 == "#acessos");
    }

    [Fact]
    public async Task Coordenacao_corrige_o_nome_em_atividade_e_em_prova_com_notas()
    {
        await using var s = await new Sistema().Pronto(real: false);
        var estudante = (await s.Ok("coord", "POST", "/equipe/estudantes?caderno=teste", new { nome = "Ana", autorizacao = "Termo" })).GetProperty("id").GetInt32();
        await s.Ok("equipe", "POST", "/equipe/atividades?caderno=teste", new { data = Sistema.Hoje, descricao = "Aula", supervisao = "Zenilda Rara", estudantes = new[] { estudante } });
        var atividade = s.NoBanco(db => db.Atividades.Single().Id);
        await s.Falha(HttpStatusCode.Forbidden, "perfil", "equipe", "PUT", $"/equipe/atividades/{atividade}?caderno=teste", new { descricao = "Aula", supervisao = "Docente" });
        await s.Falha(HttpStatusCode.NotFound, "Atividade", "coord", "PUT", $"/equipe/atividades/{atividade}?caderno=oficial", new { descricao = "Aula", supervisao = "Docente" });
        await s.Ok("coord", "PUT", $"/equipe/atividades/{atividade}?caderno=teste", new { descricao = "Aula", supervisao = "Docente" });

        s.NoBanco(db =>
        {
            db.Provas.Add(new() { Codigo = "ABCDEFGH", Data = DateTimeOffset.UtcNow, Tipo = TipoProva.Aula, Pessoas = 3, LiberadoPor = "Zenilda Rara", Prototipo = new() { Nome = "P", Ensaio = new() { Nome = "E", Processo = "p", Responsavel = "r", Simulado = true } } });
            return db.SaveChanges();
        });
        var prova = s.NoBanco(db => db.Provas.Single().Id);
        await s.Falha(HttpStatusCode.Forbidden, "perfil", "equipe", "PUT", $"/equipe/provas/{prova}/liberacao?caderno=teste", new { liberadoPor = "Docente" });
        await s.Ok("coord", "PUT", $"/equipe/provas/{prova}/liberacao?caderno=teste", new { liberadoPor = "Docente" });
        Assert.Empty((await s.Ok("coord", "POST", "/equipe/pessoas/busca", new { texto = "zenilda" })).EnumerateArray());
    }

    [Fact]
    public async Task Relatorio_final_leva_as_contagens_e_nao_o_que_cada_estudante_escreveu()
    {
        await using var s = await new Sistema().Pronto(real: false);
        for (var i = 0; i < 3; i++) await s.Ok("coord", "POST", "/equipe/estudantes?caderno=teste", new { nome = $"E{i}" });
        await s.Ok("equipe", "POST", "/equipe/autoavaliacao/codigo?caderno=teste");
        var codigo = (await s.Ok("equipe", "GET", "/equipe/autoavaliacao?caderno=teste")).GetProperty("codigo").GetString();
        for (var i = 0; i < 3; i++) await s.Ok("p", "POST", $"/autoavaliacoes/{codigo}", new { rendimento = "sozinho", boasPraticas = "sozinho", registro = "comAjuda", aprendi = "Cortar", falta = "A conta da Zenilda" });
        await s.Ok("equipe", "DELETE", "/equipe/autoavaliacao/codigo?caderno=teste");
        Assert.Contains("Zenilda", (await s.Ok("equipe", "GET", "/equipe/autoavaliacao?caderno=teste")).ToString());
        var final = await s.Ok("equipe", "GET", "/equipe/relatorio-final?caderno=teste");
        Assert.DoesNotContain("Zenilda", final.ToString());
        Assert.Equal(3, final.GetProperty("autoavaliacao").GetProperty("rendimento").GetProperty("sozinho").GetInt32());
    }
}

/// <summary>Um relógio que o teste adianta.</summary>
internal sealed class Adiantado : TimeProvider
{
    public TimeSpan Mais { get; set; }
    public override DateTimeOffset GetUtcNow() => System.GetUtcNow() + Mais;
}

public class RevisaoEntradaTestes
{
    /// <summary>Finge que o pedido chegou de outro computador.</summary>
    private sealed class Vindo(IPAddress de) : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> seguinte) => app =>
        {
            app.Use((http, proximo) => { http.Connection.RemoteIpAddress = de; return proximo(http); });
            seguinte(app);
        };
    }

    [Fact]
    public async Task Tela_da_instituicao_aberta_sozinha_nao_renova_a_sessao()
    {
        var relogio = new Adiantado();
        await using var s = await new Sistema { Mais = b => b.ConfigureTestServices(x => x.AddSingleton<TimeProvider>(relogio)) }.Pronto(real: true);
        await s.Receptor("casa");
        relogio.Mais = TimeSpan.FromMinutes(90);
        async Task<bool> Renovou(string rota)
        {
            var r = await s.Pedir("casa", "GET", rota);
            Assert.Equal(HttpStatusCode.OK, r.StatusCode);
            return r.Headers.TryGetValues("Set-Cookie", out var c) && c.Any(x => x.Length > 200);
        }
        Assert.False(await Renovou("/receptor"));
        Assert.True(await Renovou("/site"));
    }

    [Fact]
    public async Task Senha_atual_certa_zera_a_conta_de_erros()
    {
        await using var s = await new Sistema().Pronto(real: false);
        for (var i = 0; i < 7; i++) await s.Falha(HttpStatusCode.BadRequest, "não confere", "equipe", "PUT", "/sessao/senha", new { atual = "errada", nova = "pipoca-azul-janela" });
        for (var i = 0; i < 4; i++) await s.Falha(HttpStatusCode.BadRequest, "adivinhar", "equipe", "PUT", "/sessao/senha", new { atual = Sistema.SenhaEquipe, nova = "equipe123456" });
        await s.Ok("equipe", "PUT", "/sessao/senha", new { atual = Sistema.SenhaEquipe, nova = "pipoca-azul-janela" });
    }

    [Fact]
    public async Task Senha_nova_da_coordenacao_libera_quem_tinha_errado_demais()
    {
        await using var s = await new Sistema().Pronto(real: false);
        var id = s.NoBanco(db => db.Usuarios.Single(u => u.Email == "e@t.test").Id);
        HttpResponseMessage r;
        var vezes = 0;
        do r = await s.Pedir("p", "POST", "/sessao", new { email = "e@t.test", senha = "errada" });
        while (r.StatusCode != HttpStatusCode.TooManyRequests && ++vezes < 40);
        Assert.Equal(HttpStatusCode.TooManyRequests, r.StatusCode);
        var senha = (await s.Ok("coord", "POST", $"/equipe/usuarios/{id}/senha")).GetProperty("senhaProvisoria").GetString();
        await s.Ok("p", "POST", "/sessao", new { email = "e@t.test", senha });
    }

    [Fact]
    public async Task Senha_provisoria_serve_para_quem_errou_demais_na_troca()
    {
        await using var s = await new Sistema().Pronto(real: false);
        var id = s.NoBanco(db => db.Usuarios.Single(u => u.Email == "e@t.test").Id);
        HttpResponseMessage r;
        var vezes = 0;
        do r = await s.Pedir("equipe", "PUT", "/sessao/senha", new { atual = "errada", nova = "pipoca-azul-janela" });
        while (r.StatusCode != HttpStatusCode.TooManyRequests && ++vezes < 40);
        Assert.Equal(HttpStatusCode.TooManyRequests, r.StatusCode);
        var senha = (await s.Ok("coord", "POST", $"/equipe/usuarios/{id}/senha")).GetProperty("senhaProvisoria").GetString();
        await s.Ok("equipe", "POST", "/sessao", new { email = "e@t.test", senha });
        await s.Ok("equipe", "PUT", "/sessao/senha", new { atual = senha, nova = "pipoca-azul-janela" });
    }

    [Theory]
    [InlineData("203.0.113.9", null, "https", true, true)] // IIS com o sistema dentro dele: a pessoa chega direto, e a instalação disse isso.
    [InlineData("203.0.113.9", null, "http", true, false)]
    [InlineData("127.0.0.1", null, "https", true, false)]
    [InlineData("10.0.0.7", null, "https", false, false)] // Balanceador em outra máquina, sem aviso: todo mundo teria o mesmo endereço.
    [InlineData("127.0.0.1", "203.0.113.9", "http", false, true)] // Servidor de entrada neste computador, avisando certo.
    [InlineData("127.0.0.1", null, "https", false, false)] // Servidor de entrada que não avisa quem é.
    [InlineData("127.0.0.1", "", "http", false, false)] // Avisa que há https, mas não diz quem é.
    [InlineData("127.0.0.1", "desconhecido", "http", false, false)]
    [InlineData("127.0.0.1", "198.51.100.7, 203.0.113.9", "http", false, true)] // A pessoa inventou um endereço antes; vale o último, que o servidor de entrada somou.
    [InlineData("10.0.0.7", "203.0.113.9", "https", false, false)] // Servidor de entrada em outra máquina, que o sistema não conhece.
    public async Task Na_internet_o_endereco_de_quem_acessa_precisa_ser_conhecido(string chegouDe, string? avisado, string esquema, bool semServidorDeEntrada, bool abre)
    {
        await using var s = new Sistema { Mais = b => b.UseSetting("EnderecoPublico", "https://rede.escola.test").UseSetting("SemServidorDeEntrada", $"{semServidorDeEntrada}").ConfigureTestServices(x => x.AddSingleton<IStartupFilter>(new Vindo(IPAddress.Parse(chegouDe)))) };
        var p = new HttpRequestMessage(HttpMethod.Get, $"{esquema}://rede.escola.test/api/site");
        if (avisado is not null) p.Headers.Add("X-Forwarded-Proto", "https");
        if (avisado is { Length: > 0 }) p.Headers.Add("X-Forwarded-For", avisado);
        Assert.Equal(abre ? HttpStatusCode.OK : HttpStatusCode.BadRequest, (await s.Como("p").SendAsync(p)).StatusCode);
    }
}
