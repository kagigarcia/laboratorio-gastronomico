using System.Net;
using System.Text.Json;
using static RedeSolidaria.Testes.Sistema;

namespace RedeSolidaria.Testes;

public class AcessoTestes
{
    [Fact]
    public async Task Primeiro_acesso_exige_codigo_e_so_funciona_uma_vez()
    {
        await using var s = new Sistema();
        var dados = new { nome = "C", email = "c@t.test", senha = SenhaCoord };
        await s.Falha(HttpStatusCode.Forbidden, "Código", "x", "POST", "/configuracao", new { dados.nome, dados.email, dados.senha, codigo = "errado" });
        await s.Ok("x", "POST", "/configuracao", new { dados.nome, dados.email, dados.senha, codigo = Codigo });
        await s.Falha(HttpStatusCode.Forbidden, "já foi", "y", "POST", "/configuracao", new { dados.nome, dados.email, dados.senha, codigo = Codigo });
    }

    [Fact]
    public async Task Areas_internas_sao_fechadas_e_o_perfil_e_respeitado()
    {
        await using var s = await new Sistema().Pronto(real: false);
        foreach (var r in new[] { "painel", "ofertas", "lotes", "lotes/planilha", "parceiros", "laboratorio", "formacao", "relatorios", "usuarios", "auditoria" })
            await s.Falha(HttpStatusCode.Unauthorized, "acesso", "ninguem", "GET", $"/equipe/{r}");
        await s.Falha(HttpStatusCode.Forbidden, "perfil", "equipe", "GET", "/equipe/usuarios");
        await s.Falha(HttpStatusCode.Forbidden, "perfil", "equipe", "PUT", "/equipe/modo", new { modo = "real" });
        await s.Falha(HttpStatusCode.Forbidden, "perfil", "equipe", "GET", "/receptor");
        await s.Falha(HttpStatusCode.NotFound, "Endereço", "equipe", "GET", "/nao-existe");
    }

    [Fact]
    public async Task Outro_site_nao_altera_dados()
    {
        await using var s = await new Sistema().Pronto(real: false);
        var p = new HttpRequestMessage(HttpMethod.Post, "/api/equipe/publicacoes");
        p.Headers.Add("Origin", "https://outro.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await s.Como("coord").SendAsync(p)).StatusCode);
    }

    [Fact]
    public async Task Desligar_acesso_derruba_a_sessao_aberta()
    {
        await using var s = await new Sistema().Pronto(real: false);
        var id = (await s.Ok("coord", "GET", "/equipe/usuarios")).EnumerateArray().Single(u => u.GetProperty("perfil").GetString() == "equipe").GetProperty("id").GetInt32();
        await s.Ok("coord", "PUT", $"/equipe/usuarios/{id}/ativo", new { ativo = false });
        await s.Falha(HttpStatusCode.Unauthorized, "acesso", "equipe", "GET", "/equipe/painel");
    }

    [Fact]
    public async Task Trocar_senha_mantem_quem_trocou_e_derruba_os_outros()
    {
        await using var s = await new Sistema().Pronto(real: false);
        await s.Ok("outro-navegador", "POST", "/sessao", new { email = "e@t.test", senha = SenhaEquipe });
        await s.Falha(HttpStatusCode.BadRequest, "não confere", "equipe", "PUT", "/sessao/senha", new { atual = "x", nova = "pipoca-azul-janela" });
        await s.Ok("equipe", "PUT", "/sessao/senha", new { atual = SenhaEquipe, nova = "pipoca-azul-janela" });
        await s.Ok("equipe", "GET", "/equipe/painel");
        await s.Falha(HttpStatusCode.Unauthorized, "acesso", "outro-navegador", "GET", "/equipe/painel");
    }

    [Fact]
    public async Task Tentativas_de_senha_sao_limitadas()
    {
        await using var s = await new Sistema().Pronto(real: false);
        for (var i = 0; i < 8; i++) await s.Falha(HttpStatusCode.Unauthorized, "incorretos", "z", "POST", "/sessao", new { email = "c@t.test", senha = "errada" });
        await s.Falha(HttpStatusCode.TooManyRequests, "Muitas", "z", "POST", "/sessao", new { email = "c@t.test", senha = SenhaCoord });
    }

    [Fact]
    public async Task Dados_ilegiveis_recebem_mensagem_clara()
    {
        await using var s = await new Sistema().Pronto(real: false);
        await s.Falha(HttpStatusCode.BadRequest, "não puderam ser lidos", "x", "POST", "/ofertas", new { quantidadeG = "muito" });
        await s.Falha(HttpStatusCode.BadRequest, "não puderam ser lidos", "x", "POST", "/ofertas", new { condicao = "estragado" });
    }
}

public class CadernoTestes
{
    [Fact]
    public async Task Operacao_real_so_abre_depois_das_entregas_de_seguranca()
    {
        await using var s = await new Sistema().Pronto(real: false, contato: false);
        await s.Falha(HttpStatusCode.BadRequest, "aviso de privacidade", "coord", "PUT", "/equipe/modo", new { modo = "real" });
        await s.Ok("coord", "PUT", "/equipe/contato", new { contato = "pessoa@t.test" });
        await s.Falha(HttpStatusCode.BadRequest, "conclua", "coord", "PUT", "/equipe/modo", new { modo = "real" });
        await s.Falha(HttpStatusCode.BadRequest, "Montar a lista em Projeto > Pendências", "coord", "PUT", "/equipe/modo", new { modo = "real" });
        await s.Falha(HttpStatusCode.BadRequest, "evidência", "coord", "PUT", "/equipe/entregas/termo_dados", new { situacao = "concluida", concluidaEm = Hoje });
        await s.Falha(HttpStatusCode.Forbidden, "coordenação", "equipe", "PUT", "/equipe/entregas/termo_dados", new { situacao = "andamento" });
    }

    [Fact]
    public async Task O_que_e_de_teste_nunca_conta_no_oficial()
    {
        await using var s = await new Sistema().Pronto(real: false);
        var lote = await s.LoteTriado(14_000, "pedagogico");
        await s.Ok("equipe", "POST", "/equipe/ensaios", new { nome = "X", familia = "molhos", data = Hoje, processo = "p", responsavel = "r", resultado = "ajustar", ingredientes = new[] { new { nome = "Banana", loteId = lote, brutoG = 2000, liquidoG = 1500 } } });
        Assert.Equal(1500, await s.Total("teste"));
        Assert.Equal(0, await s.Total());
        Assert.Equal(0, await s.Indicador("rodadas"));
        Assert.Empty((await s.Ok("equipe", "GET", "/equipe/lotes?caderno=oficial")).GetProperty("lotes").EnumerateArray());
        await s.Falha(HttpStatusCode.NotFound, "caderno", "equipe", "POST", "/equipe/ensaios?caderno=oficial",
            new { nome = "X", familia = "molhos", data = Hoje, processo = "p", responsavel = "r", resultado = "ajustar", ingredientes = new[] { new { nome = "Banana", loteId = lote, brutoG = 10, liquidoG = 10 } } });
    }
}

public class DoacaoTestes
{
    [Fact]
    public async Task Oferta_exige_consentimento_contato_e_prazo_futuro()
    {
        await using var s = await new Sistema().Pronto(real: false);
        var ok = JsonSerializer.SerializeToNode(Oferta())!.AsObject();
        async Task Com(string campo, object valor, string parte)
        {
            var o = ok.DeepClone().AsObject();
            o[campo] = JsonSerializer.SerializeToNode(valor);
            await s.Falha(HttpStatusCode.BadRequest, parte, "p", "POST", "/ofertas", o);
        }
        await Com("consentimento", false, "privacidade");
        await Com("contato", "123", "telefone");
        await Com("retirarAte", DateTimeOffset.UtcNow.AddMinutes(-1), "futuro");
        await Com("quantidadeG", 0, "maior que zero");
        await Com("alimento", " ", "preencha");
    }

    [Fact]
    public async Task Doacao_completa_protege_o_contato_e_conta_uma_unica_vez()
    {
        await using var s = await new Sistema().Pronto(real: true);
        var protocolo = await s.Ok("publico", "POST", "/ofertas", Oferta());
        var rastro = $"/acompanhar/{protocolo.GetProperty("acompanhamento").GetString()}";
        Assert.Contains("combinando", (await s.Ok("publico", "GET", rastro)).GetProperty("resumo").GetString());
        var of = await s.Ok("equipe", "POST", "/equipe/ofertas/1/ofertante");
        await s.Falha(HttpStatusCode.BadRequest, "anuência", "equipe", "POST", "/equipe/ofertas/1/lote", new { ofertanteId = 1, recebidoG = 14_000, recebidoEm = Hoje });
        await s.Ok("coord", "PUT", "/equipe/ofertantes/1", new { nome = "Fulana", contato = "27988887777", anuenciaEm = Hoje, anuenciaEvidencia = "termo" });
        await s.Ok("equipe", "POST", "/equipe/ofertas/1/lote", new { ofertanteId = 1, recebidoG = 14_000, recebidoEm = Hoje });
        Assert.Equal((null, null, null), s.NoBanco(db => db.Ofertas.Select(o => new { o.Nome, o.Contato, o.Local }).AsEnumerable().Select(o => (o.Nome, o.Contato, o.Local)).Single()));

        await s.Ok("equipe", "POST", "/equipe/lotes/1/triagem", new { criterios = Todos, aprovadoG = 12_500, recusadoG = 1_500, motivoRecusa = "mofo", destino = "doacao", pontoRetirada = "CEET", retirarAte = Futuro });
        await s.Falha(HttpStatusCode.Conflict, "já passou", "equipe", "POST", "/equipe/lotes/1/triagem", new { criterios = Todos, aprovadoG = 14_000, destino = "pedagogico" });

        var sem = (await s.Ok("coord", "POST", "/equipe/receptores", new { nome = "Sem RT", anuenciaEm = Hoje, anuenciaEvidencia = "t" })).GetProperty("id").GetInt32();
        await s.Falha(HttpStatusCode.Forbidden, "responsável técnico", "equipe", "POST", "/equipe/lotes/1/reserva", new { receptorId = sem });
        await s.Receptor("casa");
        await s.Receptor("outra");
        var visto = (await s.Ok("casa", "GET", "/receptor")).GetProperty("disponiveis")[0].GetRawText();
        Assert.DoesNotContain("OF-", visto);

        await s.Ok("casa", "POST", "/receptor/lotes/1/reserva");
        await s.Falha(HttpStatusCode.Conflict, "disponível", "outra", "POST", "/receptor/lotes/1/reserva");
        await s.Falha(HttpStatusCode.NotFound, "Lote", "outra", "POST", "/receptor/lotes/1/confirmacao", new { recebidoG = 12_500 });
        Assert.Equal(0, await s.Total());
        await s.Falha(HttpStatusCode.BadRequest, "passar do aprovado", "casa", "POST", "/receptor/lotes/1/confirmacao", new { recebidoG = 13_000 });
        await s.Falha(HttpStatusCode.BadRequest, "diferença", "casa", "POST", "/receptor/lotes/1/confirmacao", new { recebidoG = 12_000 });
        await s.Ok("casa", "POST", "/receptor/lotes/1/confirmacao", new { recebidoG = 12_000, divergencia = "perda no transporte" });
        await s.Falha(HttpStatusCode.Conflict, "única vez", "casa", "POST", "/receptor/lotes/1/confirmacao", new { recebidoG = 12_500 });
        Assert.Equal(12_000, await s.Total());

        var fim = (await s.Ok("publico", "GET", rastro)).GetRawText();
        Assert.Contains("12,0 kg", fim);
        Assert.DoesNotContain("casa", fim);
        Assert.DoesNotContain("Fulana", fim);
        var parceiros = (await s.Ok("equipe", "GET", "/equipe/parceiros")).GetRawText();
        Assert.DoesNotContain("Fulana", parceiros);
        Assert.DoesNotContain("988887777", parceiros);
        var planilha = await (await s.Pedir("equipe", "GET", "/equipe/lotes/planilha")).Content.ReadAsStringAsync();
        Assert.Contains("LT-001", planilha);
        Assert.DoesNotContain("Fulana", planilha);

        await s.Ok("coord", "DELETE", "/equipe/ofertantes/1/dados");
        Assert.Equal(12_000, await s.Total());
        Assert.Null(s.NoBanco(db => db.Ofertantes.Find(1)!.Contato));
    }

    [Fact]
    public async Task Duas_instituicoes_ao_mesmo_tempo_so_uma_reserva()
    {
        await using var s = await new Sistema().Pronto(real: true);
        string[] casas = ["a1", "a2", "a3", "a4", "a5", "a6"];
        foreach (var c in casas) await s.Receptor(c);
        var id = await s.LoteTriado(5_000, "doacao");
        var r = await Task.WhenAll(casas.Select(c => s.Pedir(c, "POST", $"/receptor/lotes/{id}/reserva")));
        Assert.Single(r, x => x.IsSuccessStatusCode);
        Assert.Equal(5, r.Count(x => x.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task Oferta_recusada_apaga_o_contato_e_avisa_no_rastro()
    {
        await using var s = await new Sistema().Pronto(real: false);
        var codigo = (await s.Ok("p", "POST", "/ofertas", Oferta())).GetProperty("acompanhamento").GetString();
        await s.Ok("equipe", "POST", "/equipe/ofertas/1/recusa", new { motivo = "Sem transporte hoje" });
        Assert.Null(s.NoBanco(db => db.Ofertas.Find(1)!.Contato));
        Assert.Contains("Sem transporte hoje", (await s.Ok("p", "GET", $"/acompanhar/{codigo!.ToLowerInvariant()}")).GetRawText());
        await s.Falha(HttpStatusCode.NotFound, "código", "p", "GET", "/acompanhar/NAOEXISTE1");
    }

    [Fact]
    public async Task Encerrar_reabrir_e_anular_mantem_a_conta_certa()
    {
        await using var s = await new Sistema().Pronto(real: true);
        var id = await s.LoteTriado(5_000, "doacao");
        await s.Ok("equipe", "POST", $"/equipe/lotes/{id}/encerramento", new { motivo = "ninguém retirou" });
        Assert.Equal(0, await s.Total());
        await s.Ok("coord", "DELETE", $"/equipe/lotes/{id}/triagem");
        Assert.Equal("emTriagem", (await s.Ok("equipe", "GET", $"/equipe/lotes/{id}")).GetProperty("situacao").GetString());
        await s.Falha(HttpStatusCode.Forbidden, "perfil", "equipe", "POST", $"/equipe/lotes/{id}/anulacao", new { motivo = "erro" });
        await s.Ok("coord", "POST", $"/equipe/lotes/{id}/anulacao", new { motivo = "erro" });
        Assert.Equal(0, await s.Indicador("operacoes"));
    }
}

public class LaboratorioTestes
{
    [Fact]
    public async Task O_mesmo_peso_nao_entra_duas_vezes_e_a_perda_fica_a_parte()
    {
        await using var s = await new Sistema().Pronto(real: true);
        var id = await s.LoteTriado(5_000, "pedagogico");
        var rc = await s.Receptor("casa");
        await s.Falha(HttpStatusCode.Conflict, "disponível", "equipe", "POST", $"/equipe/lotes/{id}/reserva", new { receptorId = rc });
        object Ficha(int bruto, int liquido, double ph = 4.2) => new
        {
            nome = "Molho", familia = "conservas", data = Hoje, processo = "p", responsavel = "r", resultado = "promissor", pesoFinalG = 1000, ph,
            ingredientes = new object[] { new { nome = "Tomate", loteId = id, brutoG = bruto, liquidoG = liquido }, new { nome = "Sal", brutoG = 50, liquidoG = 50 } },
        };
        var e = (await s.Ok("equipe", "POST", "/equipe/ensaios", Ficha(3000, 2500))).GetProperty("id").GetInt32();
        Assert.Equal((2500, 500), (await s.Total(), (await s.Massa()).GetProperty("perdaPreparoG").GetInt32()));
        await s.Falha(HttpStatusCode.BadRequest, "só tem 2,0 kg", "equipe", "POST", "/equipe/ensaios", Ficha(2500, 2500));
        await s.Ok("equipe", "PUT", $"/equipe/ensaios/{e}", Ficha(5000, 4000));
        Assert.Equal(4000, await s.Total());
        await s.Falha(HttpStatusCode.Conflict, "ensaio", "coord", "POST", $"/equipe/lotes/{id}/anulacao", new { motivo = "x" });

        var p = (await s.Ok("equipe", "POST", "/equipe/prototipos", new { ensaioId = e })).GetProperty("id").GetInt32();
        await s.Falha(HttpStatusCode.Conflict, "já originou", "equipe", "POST", "/equipe/prototipos", new { ensaioId = e });
        await s.Falha(HttpStatusCode.BadRequest, "validação técnica", "equipe", "PUT", $"/equipe/prototipos/{p}", new { nome = "P", uso = "podeAvancar" });
        await s.Falha(HttpStatusCode.BadRequest, "validade", "equipe", "PUT", $"/equipe/prototipos/{p}", new { nome = "P", uso = "educativo", armazenamento = "30 dias" });
        await s.Falha(HttpStatusCode.BadRequest, "publicar", "equipe", "PUT", $"/equipe/prototipos/{p}", new { nome = "P", uso = "educativo", publicado = true });
        await s.Ok("equipe", "PUT", $"/equipe/prototipos/{p}", new { nome = "P", uso = "podeAvancar", validacao = "laudo 1" });
        await s.Falha(HttpStatusCode.BadRequest, "só pode ser educativo", "equipe", "PUT", $"/equipe/ensaios/{e}", Ficha(5000, 4000, ph: 4.8));
        await s.Falha(HttpStatusCode.Conflict, "protótipo", "coord", "DELETE", $"/equipe/ensaios/{e}");
    }
}

public class GestaoTestes
{
    [Fact]
    public async Task Oficinas_contam_pessoas_distintas()
    {
        await using var s = await new Sistema().Pronto(real: true);
        async Task Oficina(params string[] nomes)
        {
            var dados = new { titulo = "Oficina", data = DateTimeOffset.UtcNow.AddMinutes(-1), situacao = "aberta" };
            var id = (await s.Ok("equipe", "POST", "/equipe/oficinas", dados)).GetProperty("id").GetInt32();
            await s.Falha(HttpStatusCode.BadRequest, "presença", "equipe", "PUT", $"/equipe/oficinas/{id}", new { dados.titulo, dados.data, situacao = "realizada" });
            List<int> ids = [];
            foreach (var nome in nomes) ids.Add(await s.Incluir(id, nome));
            var repetido = new { nome = nomes[0].ToUpperInvariant(), contato = "a@b.test", menor = false, consentimento = true };
            await s.Falha(HttpStatusCode.Conflict, "Já existe", "equipe", "POST", $"/equipe/oficinas/{id}/inscricoes", repetido);
            // No site, a resposta para um nome repetido é a mesma de um nome novo.
            Assert.Equal((await s.Ok("p", "POST", $"/oficinas/{id}/inscricoes", repetido)).ToString(), (await s.Ok("p", "POST", $"/oficinas/{id}/inscricoes", new { nome = $"Nova {nomes[1]}", contato = "c@d.test", menor = false, consentimento = true })).ToString());
            Assert.Equal(3, s.NoBanco(db => db.Inscricoes.Count(i => i.OficinaId == id)));
            await s.Ok("equipe", "PUT", $"/equipe/oficinas/{id}/presenca", new { presentes = ids });
        }
        await Oficina("José da Silva", "Ana Souza");
        await Oficina("JOSE DA SILVA", "Bia Lima");
        Assert.Equal((2d, 3d), (await s.Indicador("oficinas"), await s.Indicador("pessoas")));
    }

    [Fact]
    public async Task Painel_publico_mostra_so_totais_e_uma_atualizacao_por_mes()
    {
        await using var s = await new Sistema().Pronto(real: true);
        Assert.Equal(JsonValueKind.Null, (await s.Ok("p", "GET", "/site")).GetProperty("painel").ValueKind);
        await s.Ok("coord", "POST", "/equipe/publicacoes");
        await s.Falha(HttpStatusCode.Conflict, "mês", "coord", "POST", "/equipe/publicacoes");
        var painel = (await s.Ok("p", "GET", "/site")).GetProperty("painel");
        Assert.All(painel.EnumerateObject(), p => Assert.True(p.Value.ValueKind is JsonValueKind.Number || p.Name is "mes" or "publicadaEm"));
    }

    [Fact]
    public async Task Equipe_aumenta_a_meta_sem_mudar_a_da_proposta_e_ve_o_dia_em_que_bateu()
    {
        await using var s = await new Sistema().Pronto(real: true);
        async Task<JsonElement> Massa() => (await s.Ok("equipe", "GET", "/equipe/painel")).GetProperty("indicadores").EnumerateArray().Single(i => i.GetProperty("id").GetString() == "massa");
        async Task<string> Marcos(string pessoa, string rota) => string.Join(' ', (await s.Ok(pessoa, "GET", rota)).GetProperty("marcos").EnumerateArray().Select(m => $"{m.GetProperty("kg")}{(m.GetProperty("em").ValueKind == JsonValueKind.Null ? "" : "*")}"));

        Assert.Equal("25 50 75 100", await Marcos("equipe", "/equipe/painel"));
        await s.Falha(HttpStatusCode.Forbidden, "perfil", "equipe", "PUT", "/equipe/metas", new { metas = new { massa = 150 } });
        await s.Falha(HttpStatusCode.BadRequest, "a proposta aprovada prevê 100", "coord", "PUT", "/equipe/metas", new { metas = new { massa = 90 } });
        await s.Falha(HttpStatusCode.BadRequest, "grande demais", "coord", "PUT", "/equipe/metas", new { metas = new { massa = 100_001 } });
        await s.Falha(HttpStatusCode.BadRequest, "não pode ser mudada", "coord", "PUT", "/equipe/metas", new { metas = new { ebook = 5 } });
        await s.Ok("coord", "PUT", "/equipe/metas", new { metas = new { massa = 150, pessoas = 30 } });

        var receptor = await s.Receptor("inst");
        foreach (var g in new[] { 60_000, 45_000 })
        {
            var id = await s.LoteTriado(g, "doacao");
            await s.Ok("inst", "POST", $"/receptor/lotes/{id}/reserva");
            await s.Ok("inst", "POST", $"/receptor/lotes/{id}/confirmacao", new { recebidoG = g, comprovante = "termo" });
        }
        var m = await Massa();
        Assert.Equal((100, 150, Hoje), (m.GetProperty("previsto").GetInt32(), m.GetProperty("alvo").GetInt32(), m.GetProperty("batidaEm").GetString()));
        Assert.Equal(JsonValueKind.Null, m.GetProperty("alvoEm").ValueKind);
        Assert.Equal("50* 100* 150", await Marcos("equipe", "/equipe/painel"));

        // O site só conhece o que já foi publicado; o relatório final presta contas com a proposta.
        Assert.Equal("", await Marcos("p", "/site"));
        await s.Ok("coord", "POST", "/equipe/publicacoes");
        Assert.Equal("50* 100* 150", await Marcos("p", "/site"));
        var projeto = (await s.Ok("p", "GET", "/site")).GetProperty("projeto");
        Assert.Equal((100, 150, 30), (projeto.GetProperty("metaKg").GetInt32(), projeto.GetProperty("alvos").GetProperty("massa").GetInt32(), projeto.GetProperty("alvos").GetProperty("pessoas").GetInt32()));

        Assert.Contains(s.NoBanco(b => b.Auditoria.Select(a => a.Alvo).ToList()), a => a == "quilos de alimento de 100 para 150");
        await s.Ok("coord", "PUT", "/equipe/metas", new { metas = new { massa = (int?)null } });
        Assert.Equal(JsonValueKind.Null, (await Massa()).GetProperty("alvo").ValueKind);
    }

    [Fact]
    public async Task Sao_16_indicadores_e_o_relatorio_respeita_o_periodo()
    {
        await using var s = await new Sistema().Pronto(real: true);
        await s.LoteTriado(5_000, "doacao");
        Assert.Equal(16, (await s.Ok("equipe", "GET", "/equipe/painel")).GetProperty("indicadores").GetArrayLength());
        async Task<double> Operacoes(string de, string ate)
        {
            var id = (await s.Ok("equipe", "POST", "/equipe/relatorios", new { de, ate })).GetProperty("id").GetInt32();
            return (await s.Ok("equipe", "GET", $"/equipe/relatorios/{id}")).GetProperty("periodo").EnumerateArray().Single(i => i.GetProperty("id").GetString() == "operacoes").GetProperty("realizado").GetDouble();
        }
        Assert.Equal(1, await Operacoes(Hoje, Hoje));
        Assert.Equal(0, await Operacoes("2020-01-01", "2020-12-31"));
        await s.Falha(HttpStatusCode.BadRequest, "antes do fim", "equipe", "POST", "/equipe/relatorios", new { de = "2027-02-01", ate = "2027-01-01" });
    }

    [Fact]
    public async Task Relatorio_de_teste_nao_aparece_no_oficial()
    {
        await using var s = await new Sistema().Pronto(real: false);
        var id = (await s.Ok("equipe", "POST", "/equipe/relatorios?caderno=teste", new { de = "2026-12-01", ate = "2026-12-31" })).GetProperty("id").GetInt32();
        Assert.Equal(1, (await s.Ok("equipe", "GET", "/equipe/relatorios?caderno=teste")).GetArrayLength());
        Assert.Equal(0, (await s.Ok("equipe", "GET", "/equipe/relatorios?caderno=oficial")).GetArrayLength());
        await s.Falha(HttpStatusCode.NotFound, "não encontrado", "equipe", "GET", $"/equipe/relatorios/{id}?caderno=oficial");
    }

    [Fact]
    public async Task Atividade_exige_autorizacao_e_notas_sao_so_da_coordenacao()
    {
        await using var s = await new Sistema().Pronto(real: true);
        var id = (await s.Ok("coord", "POST", "/equipe/estudantes", new { nome = "Estudante Um", notaAntes = 5.5 })).GetProperty("id").GetInt32();
        var atividade = new { data = Hoje, descricao = "Ensaio", supervisao = "Prof", estudantes = new[] { id } };
        await s.Falha(HttpStatusCode.BadRequest, "autorização", "equipe", "POST", "/equipe/atividades", atividade);
        await s.Ok("coord", "PUT", $"/equipe/estudantes/{id}", new { nome = "Estudante Um", autorizacao = "Termo 1", notaAntes = 5.5 });
        await s.Ok("equipe", "POST", "/equipe/atividades", atividade);
        Assert.Equal(1, await s.Indicador("estudantes"));
        Assert.Equal(JsonValueKind.Null, (await s.Ok("equipe", "GET", "/equipe/formacao")).GetProperty("estudantes")[0].GetProperty("notaAntes").ValueKind);
        Assert.Equal(5.5, (await s.Ok("coord", "GET", "/equipe/formacao")).GetProperty("estudantes")[0].GetProperty("notaAntes").GetDouble());
    }
}
