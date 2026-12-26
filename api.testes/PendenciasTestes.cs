using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using RedeSolidaria.Dominio;
using Xunit;

namespace RedeSolidaria.Testes;

/// <summary>O que a escola ainda precisa decidir: a lista é editável e o que for decidido vale no resto do sistema.</summary>
public sealed class PendenciasTestes
{
    private static object Nova(string titulo = "Escolher o armário", string situacao = "aberta", string? decisao = null, bool trava = false, bool noAviso = false, string? prazo = null, string? resolvidaEm = null) => new
    {
        titulo, detalhe = "Fichas em papel.", quemDecide = "Coordenação", prazo, situacao, decisao, evidencia = "Pasta azul", resolvidaEm = resolvidaEm ?? (situacao is "resolvida" or "dispensada" ? Sistema.Hoje : null), trava, noAviso,
    };

    private static async Task<JsonElement> Aviso(Sistema s) => (await s.Ok("p", "GET", "/site")).GetProperty("privacidade");
    private static async Task<int> Incluir(Sistema s, object p) => (await s.Ok("coord", "POST", "/equipe/pendencias", p)).GetProperty("id").GetInt32();
    private static string Dia(int n) => DateOnly.Parse(Sistema.Hoje, System.Globalization.CultureInfo.InvariantCulture).AddDays(n).ToString("yyyy-MM-dd");

    [Fact]
    public async Task Lista_sugerida_pode_ser_mudada_por_inteiro_mas_so_pela_coordenacao()
    {
        await using var s = await new Sistema().Pronto(real: false);
        await s.Falha(HttpStatusCode.Forbidden, "perfil", "equipe", "POST", "/equipe/pendencias/modelo");
        await s.Ok("coord", "POST", "/equipe/pendencias/modelo");
        await s.Falha(HttpStatusCode.Conflict, "já tem", "coord", "POST", "/equipe/pendencias/modelo");
        var l = (await s.Ok("equipe", "GET", "/equipe/pendencias")).EnumerateArray().ToArray();
        Assert.True(l.Length >= 10);
        // O sistema pergunta; quem responde é a escola.
        Assert.All(l, p => Assert.Equal(("aberta", JsonValueKind.Null), (p.GetProperty("situacao").GetString(), p.GetProperty("decisao").ValueKind)));

        var id = l[0].GetProperty("id").GetInt32();
        foreach (var (metodo, rota) in new[] { ("POST", "/equipe/pendencias"), ("PUT", $"/equipe/pendencias/{id}"), ("DELETE", $"/equipe/pendencias/{id}") })
            await s.Falha(HttpStatusCode.Forbidden, "perfil", "equipe", metodo, rota, Nova());
        await s.Ok("coord", "PUT", $"/equipe/pendencias/{id}", Nova("Outro título", trava: false));
        foreach (var p in l.Skip(1)) await s.Ok("coord", "DELETE", $"/equipe/pendencias/{p.GetProperty("id").GetInt32()}");
        var sobra = (await s.Ok("equipe", "GET", "/equipe/pendencias")).EnumerateArray().Single();
        Assert.Equal(("Outro título", "Coordenação", false), (sobra.GetProperty("titulo").GetString(), sobra.GetProperty("quemDecide").GetString(), sobra.GetProperty("trava").GetBoolean()));
        await s.Falha(HttpStatusCode.NotFound, "não encontrada", "coord", "PUT", "/equipe/pendencias/999", Nova());
        Assert.Equal(HttpStatusCode.Unauthorized, (await s.Pedir("ninguem", "GET", "/equipe/pendencias")).StatusCode);
    }

    [Fact]
    public async Task Resolver_pede_a_decisao_e_a_data()
    {
        await using var s = await new Sistema().Pronto(real: false);
        await s.Falha(HttpStatusCode.BadRequest, "preencha", "coord", "POST", "/equipe/pendencias", Nova(titulo: "  "));
        await s.Falha(HttpStatusCode.BadRequest, "ficou decidido", "coord", "POST", "/equipe/pendencias", Nova(situacao: "resolvida"));
        await s.Falha(HttpStatusCode.BadRequest, "não se aplica", "coord", "POST", "/equipe/pendencias", Nova(situacao: "dispensada"));
        await s.Falha(HttpStatusCode.BadRequest, "futuro", "coord", "POST", "/equipe/pendencias", Nova(situacao: "resolvida", decisao: "Sim", resolvidaEm: Dia(1)));
        await s.Falha(HttpStatusCode.BadRequest, "confira o ano", "coord", "POST", "/equipe/pendencias", Nova(prazo: "9999-01-01"));
        var id = await Incluir(s, Nova(situacao: "resolvida", decisao: "Armário da sala 3"));
        // Reabrir tira a data, sem perder o que já estava escrito.
        await s.Ok("coord", "PUT", $"/equipe/pendencias/{id}", Nova(situacao: "aberta", decisao: "Armário da sala 3"));
        var p = (await s.Ok("coord", "GET", "/equipe/pendencias")).EnumerateArray().Single();
        Assert.Equal((JsonValueKind.Null, "Armário da sala 3"), (p.GetProperty("resolvidaEm").ValueKind, p.GetProperty("decisao").GetString()));
        // O histórico diz o que mudou, sem copiar os textos.
        Assert.DoesNotContain("sala 3", string.Join('\n', s.NoBanco(db => db.Auditoria.Select(a => $"{a.Acao} {a.Alvo} {a.Detalhe}").ToList())));
        Assert.Contains(s.NoBanco(db => db.Auditoria.Select(a => a.Detalhe).ToList()), d => d?.Contains("situação de resolvida para aberta", StringComparison.Ordinal) == true);
    }

    [Fact]
    public async Task Pendencia_marcada_segura_o_comeco_das_doacoes_reais()
    {
        await using var s = await new Sistema().Pronto(real: true);
        await s.Ok("coord", "PUT", "/equipe/modo", new { modo = "demonstracao" });
        // Sem lista nenhuma, ninguém olhou o que falta decidir.
        await s.Ok("coord", "DELETE", $"/equipe/pendencias/{s.NoBanco(db => db.Pendencias.Single().Id)}");
        await s.Falha(HttpStatusCode.BadRequest, "conclua: Montar a lista em Projeto > Pendências", "coord", "PUT", "/equipe/modo", new { modo = "real" });
        var solta = await Incluir(s, Nova("Comprar etiquetas"));
        await s.Ok("coord", "PUT", "/equipe/modo", new { modo = "real" });
        await s.Ok("coord", "PUT", "/equipe/modo", new { modo = "demonstracao" });

        await s.Ok("coord", "PUT", $"/equipe/pendencias/{solta}", Nova("Comprar etiquetas", trava: true));
        await s.Falha(HttpStatusCode.BadRequest, "Comprar etiquetas", "coord", "PUT", "/equipe/modo", new { modo = "real" });
        await s.Ok("coord", "PUT", $"/equipe/pendencias/{solta}", Nova("Comprar etiquetas", "andamento", trava: true));
        await s.Falha(HttpStatusCode.BadRequest, "Comprar etiquetas", "coord", "PUT", "/equipe/modo", new { modo = "real" });
        await s.Ok("coord", "PUT", $"/equipe/pendencias/{solta}", Nova("Comprar etiquetas", "dispensada", "A escola já tem.", trava: true));
        await s.Ok("coord", "PUT", "/equipe/modo", new { modo = "real" });
    }

    [Fact]
    public async Task Aviso_mostra_so_a_decisao_que_a_coordenacao_escolheu_publicar()
    {
        await using var s = await new Sistema().Pronto(real: false);
        async Task<string> Versao() => (await Aviso(s)).GetProperty("versao").GetString()!;
        var inicio = await Versao();
        await Incluir(s, Nova("Segredo interno", "resolvida", "Fica entre nós"));
        var id = await Incluir(s, Nova("Como conferimos o pedido", "andamento", "Rascunho da resposta", noAviso: true));
        Assert.Equal((0, inicio), ((await Aviso(s)).GetProperty("decisoes").GetArrayLength(), await Versao()));
        await s.Ok("coord", "PUT", $"/equipe/pendencias/{id}", Nova("Como conferimos o pedido", "resolvida", "Por telefone.", noAviso: true));
        // Publicar muda o aviso. Mexer no que não aparece nele, não.
        var publicada = await Versao();
        Assert.NotEqual(inicio, publicada);
        await s.Ok("coord", "PUT", $"/equipe/pendencias/{id}", Nova("Como conferimos o pedido", "resolvida", "Por telefone.", trava: true, noAviso: true));
        Assert.Equal(publicada, await Versao());
        var d = (await Aviso(s)).GetProperty("decisoes").EnumerateArray().Single();
        // Nada além do título e da decisão vai para o site.
        Assert.Equal(["titulo", "decisao"], d.EnumerateObject().Select(x => x.Name));
        Assert.Equal(("Como conferimos o pedido", "Por telefone."), (d.GetProperty("titulo").GetString(), d.GetProperty("decisao").GetString()));
        // Cada versão guarda o que estava no site antes da mudança: nada publicado, o primeiro texto, o texto editado.
        await s.Ok("coord", "PUT", $"/equipe/pendencias/{id}", Nova("Como conferimos o pedido", "resolvida", "Pessoalmente.", noAviso: true));
        var editada = await Versao();
        Assert.NotEqual(publicada, editada);
        await s.Ok("coord", "DELETE", $"/equipe/pendencias/{id}");
        Assert.Equal(0, (await Aviso(s)).GetProperty("decisoes").GetArrayLength());
        Assert.NotEqual(editada, await Versao());
        var anteriores = (await s.Ok("coord", "GET", "/equipe/aviso/anteriores")).EnumerateArray().ToDictionary(x => x.GetProperty("versao").GetString()!, x => string.Join("; ", x.GetProperty("conteudo").GetProperty("decisoes").EnumerateArray().Select(y => y.GetProperty("decisao").GetString())));
        Assert.Equal(("", "Por telefone.", "Pessoalmente."), (anteriores[inicio], anteriores[publicada], anteriores[editada]));
    }

    [Theory]
    [InlineData("2020-05-05")] // O texto novo do site é mais novo que o da escola.
    [InlineData("2099-01-01")] // A escola escreveu depois da data do texto novo.
    public async Task Atualizacao_que_muda_o_texto_do_site_guarda_a_versao_que_valia(string daEscola)
    {
        await using var s = await new Sistema().Pronto(real: false);
        // Na primeira vez que abre, não há texto antigo para guardar.
        Assert.Equal(Projeto.VersaoAviso, s.NoBanco(db => db.Ajustes.Single(a => a.Chave == Servicos.BancoExtensoes.ChaveTextoDoSite).Valor));
        Assert.Equal(0, s.NoBanco(db => db.AvisosAnteriores.Count()));
        await s.Ok("coord", "PUT", "/equipe/contato", new { contato = "privacidade@t.test", baseLegal = "Um ano." });
        s.NoBanco(db =>
        {
            db.Ajustes.Single(a => a.Chave == Servicos.BancoExtensoes.ChaveVersaoAviso).Valor = daEscola;
            db.Ajustes.Single(a => a.Chave == Servicos.BancoExtensoes.ChaveTextoDoSite).Valor = "2020-01-01";
            return db.SaveChanges();
        });
        async Task Abrir()
        {
            using var e = s.Services.CreateScope();
            await e.ServiceProvider.GetRequiredService<Servicos.IAvisoService>().AcompanharTextoDoSiteAsync(Projeto.VersaoAviso, CancellationToken.None);
        }
        await Abrir();
        var nova = (await Aviso(s)).GetProperty("versao").GetString()!;
        Assert.True(string.CompareOrdinal(nova, daEscola) > 0, nova);
        var guardada = (await s.Ok("coord", "GET", "/equipe/aviso/anteriores")).EnumerateArray().Single(x => x.GetProperty("versao").GetString() == daEscola);
        Assert.Equal("Um ano.", guardada.GetProperty("conteudo").GetProperty("baseLegal").GetString());
        // Quem estava com o formulário aberto desde antes precisa ler o texto novo.
        await s.Falha(HttpStatusCode.Conflict, "mudou", "p", "POST", "/receitas", new { tipo = "dica", titulo = "T", preparo = "P", consentimento = true, versaoAviso = daEscola });
        // Abrir de novo, sem outra atualização, não muda nada. E o histórico continua fechado.
        await Abrir();
        Assert.Equal(nova, (await Aviso(s)).GetProperty("versao").GetString());
        Assert.Single(s.NoBanco(db => db.Auditoria.Where(a => a.Acao.StartsWith("publicou outro texto do aviso")).ToList()));
        Assert.True((await s.Ok("coord", "GET", "/equipe/auditoria/conferencia")).GetProperty("integro").GetBoolean());
    }

    [Fact]
    public async Task Ficha_em_papel_nao_diz_que_a_pessoa_leu_o_aviso_do_site()
    {
        await using var s = await new Sistema().Pronto(real: false);
        await s.Receptor("inst");
        object Papel(bool assinada = true) => new { alimento = "Banana", quantidadeG = 5000, condicao = "maduro", retirarAte = Sistema.Futuro, local = "Rua A", nome = "Fulana", contato = "27 98888-7777", emPapel = true, consentimento = assinada, versaoAviso = "2020-01-01" };
        await s.Falha(HttpStatusCode.BadRequest, "senha da equipe", "p", "POST", "/ofertas", Papel());
        await s.Falha(HttpStatusCode.BadRequest, "senha da equipe", "inst", "POST", "/ofertas", Papel());
        // Quem ainda está com a senha provisória não registra nada: quem criou o acesso também conhece essa senha.
        var provisoria = (await s.Ok("coord", "POST", "/equipe/usuarios", new { nome = "Nova", email = "nova@t.test", perfil = "equipe" })).GetProperty("senhaProvisoria").GetString();
        await s.Ok("nova", "POST", "/sessao", new { email = "nova@t.test", senha = provisoria });
        await s.Falha(HttpStatusCode.BadRequest, "senha da equipe", "nova", "POST", "/ofertas", Papel());
        await s.Falha(HttpStatusCode.BadRequest, "assinada", "equipe", "POST", "/ofertas", Papel(false));
        // Uma pilha de fichas passa do limite que vale para o site aberto.
        for (var i = 0; i < 22; i++) await s.Ok("equipe", "POST", "/ofertas", Papel());
        await s.Ok("p", "POST", "/ofertas", Sistema.Oferta());
        var ofertas = (await s.Ok("coord", "GET", "/equipe/ofertas")).EnumerateArray().Select(o => (o.GetProperty("emPapel").GetBoolean(), o.GetProperty("versaoAviso").GetString() is not null)).Distinct().ToList();
        Assert.Equivalent(new[] { (true, false), (false, true) }, ofertas);
        Assert.Equal(22, s.NoBanco(db => db.Auditoria.Count(a => a.Acao == "passou oferta da ficha em papel" && a.UsuarioId != null)));
    }

    [Fact]
    public async Task Escola_preenche_o_aviso_por_publico_e_a_data_dele_acompanha()
    {
        await using var s = await new Sistema().Pronto(real: false);
        var usos = new Dictionary<string, object> { ["doador"] = new { guarda = "Cinco anos.", baseLegal = "Política pública." }, ["equipe"] = new { guarda = " " } };
        await s.Falha(HttpStatusCode.BadRequest, "não existe", "coord", "PUT", "/equipe/contato", new { contato = "privacidade@t.test", usos = new Dictionary<string, object> { ["outro"] = new { guarda = "x" } } });
        await s.Falha(HttpStatusCode.BadRequest, "600", "coord", "PUT", "/equipe/contato", new { contato = "privacidade@t.test", usos = new Dictionary<string, object> { ["doador"] = new { guarda = new string('a', 601) } } });
        await s.Ok("coord", "PUT", "/equipe/contato", new { contato = "privacidade@t.test", encarregado = "Setor de dados", usos });
        var a = await Aviso(s);
        Assert.Equal("Setor de dados", a.GetProperty("encarregado").GetString());
        var u = a.GetProperty("usos").EnumerateObject().Single();
        Assert.Equal(("doador", "Cinco anos.", "Política pública."), (u.Name, u.Value.GetProperty("guarda").GetString(), u.Value.GetProperty("baseLegal").GetString()));

        // A autorização guarda a data do aviso que a pessoa leu, e a data só anda quando o aviso muda.
        s.NoBanco(db => { db.Ajustes.Single(x => x.Chave == "privacidade.versao").Valor = "2099-01-01"; return db.SaveChanges(); });
        await s.Ok("coord", "PUT", "/equipe/contato", new { contato = "privacidade@t.test", encarregado = "Setor de dados", usos });
        Assert.Equal("2099-01-01", (await Aviso(s)).GetProperty("versao").GetString());
        await s.Ok("p", "POST", "/ofertas", Sistema.Oferta());
        await s.Ok("p", "POST", "/receitas", new { tipo = "dica", titulo = "T", preparo = "P", consentimento = true });
        var oficina = (await s.Ok("coord", "POST", "/equipe/oficinas", new { titulo = "Oficina", data = Sistema.Futuro, situacao = "aberta" })).GetProperty("id").GetInt32();
        await s.Ok("p", "POST", $"/oficinas/{oficina}/inscricoes", new { nome = "Caio Adulto", menor = false, contato = "27 97777-1111", consentimento = true });
        await s.Ok("equipe", "POST", $"/equipe/oficinas/{oficina}/inscricoes", new { nome = "Bia Papel", menor = false, consentimento = true });
        Assert.Equal(("2099-01-01", "2099-01-01"), (s.NoBanco(db => db.Ofertas.Single().VersaoAviso), s.NoBanco(db => db.Receitas.Single().VersaoAviso)));
        // Quem foi incluído pela equipe leu e assinou no papel.
        Assert.Equal(["2099-01-01", null], s.NoBanco(db => db.Inscricoes.OrderBy(i => i.Id).Select(i => i.VersaoAviso).ToList()));
        await s.Ok("coord", "PUT", "/equipe/contato", new { contato = "privacidade@t.test" });
        a = await Aviso(s);
        Assert.Equal((0, JsonValueKind.Null, "2099-01-01-2"), (a.GetProperty("usos").EnumerateObject().Count(), a.GetProperty("encarregado").ValueKind, a.GetProperty("versao").GetString()));
    }

    [Theory]
    [InlineData("2026-12-26", "2027-01-15", "2027-01-15")]
    [InlineData("2027-01-15", "2027-01-15", "2027-01-15-2")]
    [InlineData("2027-01-15-2", "2027-01-15", "2027-01-15-3")]
    [InlineData("2027-01-15-9", "2027-01-15", "2027-01-15-10")]
    [InlineData("2027-01-15-10", "2027-01-15", "2027-01-15-11")]
    [InlineData("2027-01-15-10", "2027-01-16", "2027-01-16")]
    [InlineData("2027-01-15", "2027-01-10", "2027-01-15-2")] // Relógio atrasado: a versão nunca volta.
    public void Dois_textos_nunca_tem_a_mesma_versao(string atual, string hoje, string esperada) =>
        Assert.Equal(esperada, Servicos.AvisoService.Seguinte(atual, DateOnly.Parse(hoje, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public async Task Da_para_mostrar_o_aviso_que_cada_pessoa_leu()
    {
        await using var s = await new Sistema().Pronto(real: false);
        object Guarda(string texto) => new { contato = "privacidade@t.test", responsavel = "Zenilda Rara", usos = new Dictionary<string, object> { ["doador"] = new { guarda = texto } } };
        await s.Ok("coord", "PUT", "/equipe/contato", Guarda("Um ano."));
        await s.Ok("p", "POST", "/ofertas", Sistema.Oferta());
        await s.Ok("coord", "PUT", "/equipe/contato", Guarda("Vinte anos."));
        await s.Ok("p", "POST", "/ofertas", Sistema.Oferta(contato: "(27) 98888-1111"));

        var ofertas = (await s.Ok("coord", "GET", "/equipe/ofertas")).EnumerateArray().OrderBy(o => o.GetProperty("id").GetInt32()).Select(o => o.GetProperty("versaoAviso").GetString()).ToArray();
        Assert.NotEqual(ofertas[0], ofertas[1]);
        Assert.Equal(ofertas[1], (await Aviso(s)).GetProperty("versao").GetString());
        var anteriores = (await s.Ok("coord", "GET", "/equipe/aviso/anteriores")).EnumerateArray().ToArray();
        Assert.Equal("Um ano.", anteriores.Single(x => x.GetProperty("versao").GetString() == ofertas[0]).GetProperty("conteudo").GetProperty("usos").GetProperty("doador").GetProperty("guarda").GetString());
        // Os campos que podem ter o nome de alguém não são copiados.
        Assert.DoesNotContain("Zenilda", string.Concat(s.NoBanco(db => db.AvisosAnteriores.Select(x => x.Conteudo).ToList())));

        await s.Falha(HttpStatusCode.Forbidden, "perfil", "equipe", "GET", "/equipe/aviso/anteriores");
        await s.Falha(HttpStatusCode.Forbidden, "perfil", "equipe", "DELETE", $"/equipe/aviso/anteriores/{ofertas[0]}");
        await s.Ok("coord", "DELETE", $"/equipe/aviso/anteriores/{ofertas[0]}");
        await s.Falha(HttpStatusCode.NotFound, "não encontrada", "coord", "DELETE", $"/equipe/aviso/anteriores/{ofertas[0]}");
        Assert.Contains("excluiu versão anterior do aviso de privacidade", s.NoBanco(db => db.Auditoria.Select(x => x.Acao).ToList()));
    }

    [Fact]
    public async Task Aviso_que_mudou_com_o_formulario_aberto_precisa_ser_lido_de_novo()
    {
        await using var s = await new Sistema().Pronto(real: false);
        var id = (await s.Ok("coord", "POST", "/equipe/oficinas", new { titulo = "Oficina", data = Sistema.Futuro, situacao = "aberta" })).GetProperty("id").GetInt32();
        var lida = (await Aviso(s)).GetProperty("versao").GetString();
        object Oferta(string? v) => new { alimento = "Banana", quantidadeG = 5000, condicao = "maduro", retirarAte = Sistema.Futuro, local = "Rua A", nome = "Fulana", contato = "27 98888-7777", consentimento = true, versaoAviso = v };
        object Inscricao(string? v) => new { nome = "Caio Adulto", menor = false, contato = "27 97777-1111", consentimento = true, versaoAviso = v };
        object Receita(string? v) => new { tipo = "dica", titulo = "T", preparo = "P", consentimento = true, versaoAviso = v };
        await s.Ok("coord", "PUT", "/equipe/contato", new { contato = "privacidade@t.test", baseLegal = "Nova resposta" });
        await s.Falha(HttpStatusCode.Conflict, "mudou", "p", "POST", "/ofertas", Oferta(lida));
        await s.Falha(HttpStatusCode.Conflict, "mudou", "p", "POST", $"/oficinas/{id}/inscricoes", Inscricao(lida));
        await s.Falha(HttpStatusCode.Conflict, "mudou", "p", "POST", "/receitas", Receita(lida));
        lida = (await Aviso(s)).GetProperty("versao").GetString();
        await s.Ok("p", "POST", "/ofertas", Oferta(lida));
        await s.Ok("p", "POST", $"/oficinas/{id}/inscricoes", Inscricao(lida));
        await s.Ok("p", "POST", "/receitas", Receita(lida));
    }

    [Fact]
    public async Task Tela_antiga_nao_apaga_o_que_outra_pessoa_escreveu()
    {
        await using var s = await new Sistema().Pronto(real: false);
        // A abriu a tela com o aviso quase vazio. B preenche enquanto isso.
        var aberta = new { contato = "privacidade@t.test", responsavel = "", encarregado = "", baseLegal = "", usos = new Dictionary<string, object> { ["doador"] = new { guarda = "", baseLegal = "" } } };
        await s.Ok("coord", "PUT", "/equipe/contato", new { aberta.contato, encarregado = "Setor de dados", prazoDias = 90, usos = new Dictionary<string, object> { ["doador"] = new { guarda = "Cinco anos." } }, antes = aberta });
        // A muda só a idade: o resto continua como B deixou.
        await s.Ok("coord", "PUT", "/equipe/contato", new { aberta.contato, aberta.responsavel, aberta.encarregado, aberta.baseLegal, idadeMinima = 14, aberta.usos, antes = aberta });
        var a = await Aviso(s);
        Assert.Equal(("Setor de dados", 90, 14, "Cinco anos."), (a.GetProperty("encarregado").GetString(), a.GetProperty("prazoDias").GetInt32(), a.GetProperty("idadeMinima").GetInt32(), a.GetProperty("usos").GetProperty("doador").GetProperty("guarda").GetString()));
        // Os dois mexeram no mesmo campo: A é avisado, e nada se perde.
        await s.Falha(HttpStatusCode.Conflict, "outra pessoa mudou", "coord", "PUT", "/equipe/contato", new { aberta.contato, encarregado = "Outro setor", baseLegal = "Também mudei", antes = aberta });
        a = await Aviso(s);
        Assert.Equal(("Setor de dados", JsonValueKind.Null), (a.GetProperty("encarregado").GetString(), a.GetProperty("baseLegal").ValueKind));
        // Apagar de propósito continua valendo.
        await s.Ok("coord", "PUT", "/equipe/contato", new { aberta.contato, encarregado = "", antes = new { aberta.contato, encarregado = "Setor de dados" } });
        Assert.Equal(JsonValueKind.Null, (await Aviso(s)).GetProperty("encarregado").ValueKind);

        // Na pendência, quem abriu antes é avisado.
        var id = await Incluir(s, Nova());
        object Com(int revisao, string? decisao = null) => new { titulo = "Escolher o armário", situacao = decisao is null ? "aberta" : "resolvida", decisao, resolvidaEm = decisao is null ? null : Sistema.Hoje, revisao };
        await s.Ok("coord", "PUT", $"/equipe/pendencias/{id}", Com(1, "Feito"));
        await s.Falha(HttpStatusCode.Conflict, "Outra pessoa", "coord", "PUT", $"/equipe/pendencias/{id}", Com(1));
        var p = (await s.Ok("coord", "GET", "/equipe/pendencias")).EnumerateArray().Single();
        Assert.Equal(("Feito", 2), (p.GetProperty("decisao").GetString(), p.GetProperty("revisao").GetInt32()));
        await s.Ok("coord", "PUT", $"/equipe/pendencias/{id}", Com(2));
    }

    [Fact]
    public async Task Historico_mostra_a_idade_minima_que_valia()
    {
        await using var s = await new Sistema().Pronto(real: false);
        foreach (var idade in new int?[] { 16, 10, null }) await s.Ok("coord", "PUT", "/equipe/contato", new { contato = "privacidade@t.test", prazoDias = idade is null ? 30 : (int?)null, idadeMinima = idade, baseLegal = "Texto da escola" });
        var h = s.NoBanco(db => db.Auditoria.Where(a => a.Acao == "alterou os dados do aviso de privacidade").OrderBy(a => a.Id).Select(a => a.Alvo + "|" + a.Detalhe).ToList());
        Assert.Contains("idade mínima de vazio para 16", h[1]);
        Assert.Contains("idade mínima de 16 para 10", h[2]);
        Assert.Contains("prazo dos contatos, em dias, de vazio para 30; idade mínima de 10 para vazio", h[3]);
        Assert.DoesNotContain("Texto da escola", string.Concat(h));
    }

    [Fact]
    public async Task Idade_minima_vale_no_site_e_na_inscricao_feita_pela_equipe()
    {
        await using var s = await new Sistema().Pronto(real: true);
        var id = (await s.Ok("coord", "POST", "/equipe/oficinas", new { titulo = "Oficina", data = Sistema.Futuro, situacao = "aberta" })).GetProperty("id").GetInt32();
        object Jovem(string nome, int? idadeConfirmada = null) => new { nome, menor = true, responsavel = "Mãe Dela", contatoResponsavel = "27 96666-5555", idadeConfirmada, consentimento = true };
        await s.Falha(HttpStatusCode.BadRequest, "5 a 18", "coord", "PUT", "/equipe/contato", new { contato = "privacidade@t.test", idadeMinima = 4 });
        await s.Ok("p", "POST", $"/oficinas/{id}/inscricoes", Jovem("Sem Regra"));

        await s.Ok("coord", "PUT", "/equipe/contato", new { contato = "privacidade@t.test", idadeMinima = 14 });
        await s.Falha(HttpStatusCode.BadRequest, "14 anos", "p", "POST", $"/oficinas/{id}/inscricoes", Jovem("Ana Nova"));
        await s.Falha(HttpStatusCode.BadRequest, "14 anos", "equipe", "POST", $"/equipe/oficinas/{id}/inscricoes", Jovem("Ana Nova"));
        // Marcou "12 anos ou mais" e a regra subiu com a tela aberta: precisa confirmar de novo.
        await s.Falha(HttpStatusCode.BadRequest, "14 anos", "p", "POST", $"/oficinas/{id}/inscricoes", Jovem("Ana Nova", 12));
        await s.Falha(HttpStatusCode.BadRequest, "14 anos", "equipe", "POST", $"/equipe/oficinas/{id}/inscricoes", Jovem("Ana Nova", 12));
        await s.Ok("p", "POST", $"/oficinas/{id}/inscricoes", Jovem("Ana Nova", 14));

        await s.Ok("coord", "PUT", "/equipe/contato", new { contato = "privacidade@t.test", idadeMinima = 18 });
        await s.Falha(HttpStatusCode.BadRequest, "18 anos", "p", "POST", $"/oficinas/{id}/inscricoes", Jovem("Bia Nova", 18));
        await s.Falha(HttpStatusCode.BadRequest, "18 anos", "equipe", "POST", $"/equipe/oficinas/{id}/inscricoes", Jovem("Bia Nova", 18));
        // A recusa vem antes de pedir nome, responsável ou autorização.
        await s.Falha(HttpStatusCode.BadRequest, "18 anos", "p", "POST", $"/oficinas/{id}/inscricoes", new { menor = true });
        // Adulto não precisa confirmar nada a mais.
        await s.Ok("p", "POST", $"/oficinas/{id}/inscricoes", new { nome = "Caio Adulto", menor = false, contato = "27 97777-1111", consentimento = true });
        Assert.Equal(3, s.NoBanco(db => db.Inscricoes.Count()));
    }

    [Fact]
    public async Task Prazo_perto_vira_tarefa_da_coordenacao()
    {
        await using var s = await new Sistema().Pronto(real: false);
        await Incluir(s, Nova("Passou", prazo: Dia(-1)));
        await Incluir(s, Nova("Está perto", prazo: Dia(7)));
        await Incluir(s, Nova("Está longe", prazo: Dia(8)));
        await Incluir(s, Nova("Já foi", "resolvida", "Feito", prazo: Dia(-1)));
        async Task<List<(string?, bool)>> Tarefas(string pessoa) => [.. (await s.Ok(pessoa, "GET", "/equipe/painel?caderno=oficial")).GetProperty("tarefas").EnumerateArray()
            .Where(t => t.GetProperty("tipo").GetString() == "pendencia").Select(t => (t.GetProperty("titulo").GetString(), t.GetProperty("urgente").GetBoolean()))];
        Assert.Equal([("Passou", true), ("Está perto", false)], await Tarefas("coord"));
        Assert.Empty(await Tarefas("equipe"));
    }

    [Fact]
    public async Task Documento_da_pendencia_e_so_da_coordenacao_e_some_com_ela()
    {
        await using var s = await new Sistema().Pronto(real: false);
        var id = await Incluir(s, Nova());
        async Task<HttpStatusCode> Anexar(string pessoa)
        {
            using var c = new MultipartFormDataContent { { new ByteArrayContent([.. "%PDF-1.4 teste"u8]), "arquivo", "termo.pdf" } };
            return (await s.Como(pessoa).PostAsync($"/api/equipe/anexos/pendencia/{id}", c)).StatusCode;
        }
        Assert.Equal((HttpStatusCode.Forbidden, HttpStatusCode.Created), (await Anexar("equipe"), await Anexar("coord")));
        await s.Falha(HttpStatusCode.Forbidden, "coordenação", "equipe", "GET", $"/equipe/anexos/pendencia/{id}");
        await s.Falha(HttpStatusCode.Forbidden, "coordenação", "equipe", "GET", $"/equipe/anexos/{s.NoBanco(db => db.Anexos.Single().Id)}");
        Assert.Equal(1, (await s.Ok("equipe", "GET", "/equipe/pendencias")).EnumerateArray().Single().GetProperty("anexos").GetInt32());
        await s.Ok("coord", "DELETE", $"/equipe/pendencias/{id}");
        Assert.Equal(0, s.NoBanco(db => db.Anexos.Count()));
    }

    [Fact]
    public async Task Busca_de_pessoa_encontra_o_nome_na_pendencia_e_no_aviso()
    {
        await using var s = await new Sistema().Pronto(real: false);
        await s.Ok("coord", "PUT", "/equipe/contato", new { contato = "privacidade@t.test", encarregado = "Zenilda Rara, setor de dados" });
        await Incluir(s, new { titulo = "Assinar", quemDecide = "Zenilda Rara", situacao = "aberta" });
        var l = (await s.Ok("coord", "POST", "/equipe/pessoas/busca", new { texto = "zenilda" })).EnumerateArray().Select(x => x.GetProperty("link").GetString()).ToArray();
        Assert.Equal(2, l.Length);
        Assert.Contains("#aviso", l);
        Assert.Contains(l, x => x!.StartsWith("/equipe/pendencias?abrir=", StringComparison.Ordinal));
    }
}
