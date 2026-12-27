using Microsoft.EntityFrameworkCore;
using RedeSolidaria.Dados;
using RedeSolidaria.Dominio;
using RedeSolidaria.Servicos;

namespace RedeSolidaria.Demo;

/// <summary>Dados inventados para conhecer o sistema. Tudo fica marcado como simulado.</summary>
internal static class Demonstracao
{
    /// <summary>Acessos de exemplo. Só existem no banco da demonstração, que é recriado a cada início.</summary>
    /// <param name="sortear">Senhas novas, que só quem ligou a demonstração vê. Obrigatório quando ela abre para outras pessoas, porque as fixas estão escritas aqui.</param>
    public static (Perfil Perfil, string Email, string Senha)[] Acessos(bool sortear)
    {
        (Perfil Perfil, string Email, string Senha)[] fixos =
        [
            (Perfil.Coordenacao, "coordenacao@demo.test", "demo-coordenacao"),
            (Perfil.Equipe, "equipe@demo.test", "demo-equipe-01"),
            (Perfil.Receptor, "receptor@demo.test", "demo-receptor"),
        ];
        return sortear ? [.. fixos.Select(a => a with { Senha = Senhas.Provisoria() })] : fixos;
    }

    public static async Task SemearAsync(Banco db, Relogio relogio, (Perfil Perfil, string Email, string Senha)[] acessos, CancellationToken ct = default)
    {
        var agora = relogio.Agora;
        DateOnly Dia(int n) => relogio.Hoje.AddDays(n);
        DateTimeOffset Hora(int dias, int hora) => new(Dia(dias), new TimeOnly(hora, 0), agora.Offset);

        Ofertante[] of =
        [
            new() { Nome = "Feirante Exemplo", Tipo = "Feira livre", Contato = "(27) 90000-0001", Local = "Feira de exemplo, barraca 12", Simulado = true, AnuenciaEm = Dia(-20), AnuenciaEvidencia = "Termo de exemplo" },
            new() { Nome = "Sítio Exemplo", Tipo = "Agricultura familiar", Contato = "(27) 90000-0002", Local = "Zona rural de exemplo", Simulado = true, AnuenciaEm = Dia(-20), AnuenciaEvidencia = "Termo de exemplo" },
            new() { Nome = "Box Exemplo", Tipo = "Central de abastecimento", Contato = "(27) 90000-0003", Local = "Box de exemplo", Simulado = true, AnuenciaEm = Dia(-19), AnuenciaEvidencia = "Termo de exemplo" },
        ];
        Receptor[] rc =
        [
            new() { Nome = "Instituição Exemplo", Contato = "contato@receptor.test", Capacidade = "Até 30 kg por retirada", RtNome = "Nutricionista Exemplo", RtRegistro = "CRN 0000", Simulado = true, AnuenciaEm = Dia(-18), AnuenciaEvidencia = "Termo de exemplo" },
            new() { Nome = "Casa Exemplo", Contato = "casa@receptor.test", Capacidade = "Até 15 kg por retirada", Simulado = true },
        ];
        db.AddRange(of);
        db.AddRange(rc);
        var usuarios = acessos.Select(a =>
        {
            var u = new Usuario
            {
                Nome = a.Perfil switch { Perfil.Coordenacao => "Coordenação Demo", Perfil.Equipe => "Equipe Demo", _ => "Instituição Exemplo" },
                Email = a.Email, Perfil = a.Perfil, Selo = Guid.NewGuid().ToString("N"), Receptor = a.Perfil == Perfil.Receptor ? rc[0] : null,
            };
            u.SenhaHash = Senhas.Hasher.HashPassword(u, a.Senha);
            return u;
        }).ToList();
        db.AddRange(usuarios);
        await db.SaveChangesAsync(ct);

        // Códigos fixos, para o link de acompanhamento funcionar sempre igual na demonstração.
        var n = 0;
        Oferta Ofertar(string alimento, int g, Condicao condicao, int dias, Ofertante? de) => new()
        {
            Acompanhamento = $"DEMQ{++n + 1}EXEMP", Alimento = alimento, QuantidadeG = g, Condicao = condicao, RetirarAte = Hora(dias + 2, 16), CriadaEm = Hora(dias, 8), ConsentimentoEm = Hora(dias, 8),
            Simulado = true, Ofertante = de, Situacao = de is null ? SituacaoOferta.Nova : SituacaoOferta.Recebida,
        };
        string[] todos = [.. Projeto.Criterios.Select(c => c.Id)];
        async Task<Lote> Receber(string alimento, int g, Condicao condicao, Ofertante de, int dias, Action<Lote>? triagem = null)
        {
            var l = new Lote { Oferta = Ofertar(alimento, g, condicao, dias, de), Ofertante = de, Alimento = alimento, RecebidoEm = Dia(dias), RecebidoG = g, Simulado = true, Situacao = SituacaoLote.EmTriagem };
            if (triagem is not null)
            {
                (l.Criterios, l.AprovadoG, l.RecusadoG, l.TriadoPor, l.TriadoEm) = ([.. todos], g, 0, usuarios[1], Hora(dias, dias == 0 ? 0 : 10));
                triagem(l);
            }
            db.Add(l);
            await db.SaveChangesAsync(ct); // Um de cada vez, para a numeração seguir a ordem de chegada.
            return l;
        }
        static void Separar(Lote l, int g, string motivo) => (l.RecusadoG, l.AprovadoG, l.MotivoRecusa, l.DestinoRecusa) = (g, l.RecebidoG - g, motivo, "Compostagem");
        void Doar(Lote l, int prazo) => (l.Destino, l.Situacao, l.PontoRetirada, l.RetirarAte) = (Destino.Doacao, SituacaoLote.Disponivel, Projeto.Instituicao, Hora(prazo, 16));
        void Entregar(Lote l, int dia) => (l.Situacao, l.Receptor, l.EntregueG, l.Comprovante, l.ConfirmadoEm) = (SituacaoLote.Confirmado, rc[0], l.AprovadoG, "Termo de exemplo assinado", Hora(dia, 15));
        static void Cozinhar(Lote l) => (l.Destino, l.Situacao) = (Destino.Pedagogico, SituacaoLote.EmEnsaio);

        await Receber("Banana", 14_000, Condicao.Maduro, of[2], -12, l => { Separar(l, 1_500, "partes com mofo"); Doar(l, -10); Entregar(l, -11); });
        await Receber("Cenoura", 11_000, Condicao.ForaPadrao, of[1], -9, l => { Doar(l, -7); Entregar(l, -8); });
        var bananaTerra = await Receber("Banana-da-terra", 6_000, Condicao.Maduro, of[1], -8, Cozinhar);
        await Receber("Tomate", 9_000, Condicao.ForaPadrao, of[0], -3, l => { Separar(l, 1_000, "rachaduras"); Doar(l, 1); });
        await Receber("Chuchu", 10_000, Condicao.Excedente, of[1], -2, l => { Doar(l, 1); (l.Situacao, l.Receptor) = (SituacaoLote.Reservado, rc[0]); });
        await Receber("Mamão", 15_000, Condicao.ForaPadrao, of[2], 0);

        string[] caixa = ["Abobrinha", "Pepino", "Pimentão"];
        var novas = new[] { Ofertar("Repolho", 7_500, Condicao.Excedente, 0, null), Ofertar("Inhame", 11_000, Condicao.ForaPadrao, 0, null), Ofertar(Regras.NomeDaCaixa(caixa), 12_000, Condicao.Excedente, 0, null) };
        (novas[2].Nome, novas[2].Contato, novas[2].Local, novas[2].Produtos) = (of[1].Nome, of[1].Contato, of[1].Local, [.. caixa]);
        (novas[0].Nome, novas[0].Contato, novas[0].Local) = (of[0].Nome, of[0].Contato, of[0].Local);
        (novas[1].Nome, novas[1].Contato, novas[1].Local) = ("Pessoa Exemplo", "(27) 90000-0009", "Bairro de exemplo");
        foreach (var o in novas) (o.CriadaEm, o.ConsentimentoEm) = (agora, agora);
        db.AddRange(novas);

        Ensaio[] ensaios =
        [
            new()
            {
                Nome = "Farinha de banana-da-terra", Familia = Familia.Farinhas, Data = Dia(-7), Responsavel = "Equipe de exemplo", Resultado = ResultadoEnsaio.Promissor, Simulado = true,
                Processo = "1. Higienizar.\n2. Descascar e fatiar.\n3. Desidratar.\n4. Moer e peneirar.", PesoFinalG = 690, Umidade = 8.5, Alergenicos = "Verificar contato cruzado com trigo no moinho.",
                Sensorial = "Cor clara, sabor suave.", Ajustes = "Fatias mais finas secaram por igual.",
                Ingredientes = [new() { Nome = "Banana-da-terra", LoteId = bananaTerra.Id, BrutoG = 3_000, LiquidoG = 2_050 }],
            },
            new()
            {
                Nome = "Picles de chuchu", Familia = Familia.Conservas, Data = Dia(-1), Responsavel = "Equipe de exemplo", Resultado = ResultadoEnsaio.Ajustar, Simulado = true,
                Processo = "1. Higienizar.\n2. Cortar.\n3. Cobrir com salmoura ácida.\n4. Medir o pH de equilíbrio.", PesoFinalG = 1_430, Ph = 4.8, Ajustes = "Aumentar a proporção de vinagre e medir de novo depois do repouso.",
                Licao = "O pH parou em 4,8, acima do limite de 4,5. O chuchu solta muita água e dilui o vinagre. O lote não foi servido.", LicaoNoLivro = true,
                Ingredientes = [new() { Nome = "Chuchu", BrutoG = 1_200, LiquidoG = 1_010 }, new() { Nome = "Vinagre", BrutoG = 500, LiquidoG = 500 }],
            },
        ];
        db.AddRange(ensaios);
        db.Add(ensaios[0].Prototipo = new Prototipo
        {
            Ensaio = ensaios[0], Nome = "Farinha de banana-da-terra", Porcoes = 23, Responsavel = "Equipe de exemplo", Publicado = true, CustoCentavos = 420, CriadoEm = Dia(-6),
            ModoPreparo = "1. Higienize as bananas por 10 minutos em água clorada a 200 ppm e enxágue.\n2. Descasque e corte em fatias finas.\n3. Desidrate até as fatias quebrarem ao dobrar.\n4. Moa, peneire e embale seco e fechado.",
            PontosControle = "Umidade final entre 8% e 10%. Descartar se houver grumos, mofo ou odor.", Alergenicos = "Verificar contato cruzado com trigo no moinho.",
            Limitacoes = "Receita de demonstração do sistema, sem validação técnica.", Procedimento = "Registrar lote, peso bruto e líquido, tempo de secagem e umidade final.",
        });

        Inscricao Pessoa(string nome, bool presente = false, string? contato = null) => new() { Nome = nome, ChaveNome = Regras.ChaveNome(nome), Contato = contato, ConsentimentoEm = agora, Presente = presente, PeloSite = contato is not null };
        var jovem = Pessoa("Elisa Exemplo");
        (jovem.Menor, jovem.Responsavel, jovem.ContatoResponsavel, jovem.PeloSite) = (true, "Responsável Exemplo", "(27) 90000-0010", true);
        db.AddRange(
            new Oficina { AvaliacaoCodigo = "DEMAVAL2", Titulo = "Aproveitamento integral de hortaliças", Descricao = "Talos, cascas e folhas em preparos do dia a dia.", Data = Hora(-2, 14), Local = Projeto.Instituicao, Vagas = 15, Situacao = SituacaoOficina.Realizada, Simulado = true, AvaliacaoEncerradaEm = agora,
                Inscricoes = [Pessoa("Ana Exemplo", true), Pessoa("Bruno Exemplo", true), Pessoa("Carla Exemplo", true), Pessoa("Davi Exemplo")] },
            new Oficina { AvaliacaoCodigo = "DEMAVAL3", Titulo = "Secagem de frutas fora do padrão", Descricao = "Higienização, corte e desidratação de frutas maduras ou tortinhas.", Data = Hora(20, 14), Local = Projeto.Instituicao, Vagas = 20, Situacao = SituacaoOficina.Aberta, Simulado = true,
                Inscricoes = [Pessoa("Ana Exemplo", contato: "(27) 90000-0011"), jovem] });

        Estudante[] turma = [.. "ABCD".Select((c, i) => new Estudante { Nome = $"Estudante Exemplo {c}", Turma = "Gastronomia", Autorizacao = "Autorização de exemplo", Bolsista = i == 0, NotaAntes = 5 + i, NotaDepois = 8, Simulado = true })];
        db.Add(new Atividade { Data = Dia(-7), Descricao = "Ensaio de farinha de banana-da-terra", Supervisao = "Professora de exemplo", Estudantes = [.. turma] });
        db.Add(new EntregaRegistro { Id = "diagnostico", Situacao = SituacaoEntrega.Andamento, Observacao = "Exemplo de entrega em andamento." });
        Receita Escrever(string titulo, CategoriaReceita? categoria, string alimento, string preparo, string aproveita, string? ingredientes = null, int? porcoes = null, int? minutos = null,
            string? alergenicos = null, string? guardar = null, SituacaoReceita situacao = SituacaoReceita.Publicada) => new()
        {
            Tipo = ingredientes is null ? TipoReceita.Dica : TipoReceita.Receita, Titulo = titulo, Categoria = categoria, Alimento = alimento, Preparo = preparo, Aproveita = aproveita, Ingredientes = ingredientes,
            Porcoes = porcoes, Minutos = minutos, Alergenicos = alergenicos, Guardar = guardar, Autor = "Equipe de exemplo", Situacao = situacao, PeloSite = situacao == SituacaoReceita.Enviada, Simulado = true, CriadaEm = agora, AutorizadoEm = agora,
        };
        const string geladeira = "Na geladeira, em pote fechado. Consuma em até 2 dias.";
        db.AddRange(
            Escrever("Bolinho assado de talos", CategoriaReceita.Entradas, "Folhas e talos", "Higienize os talos e pique bem fino.\nRefogue a cebola no óleo, junte os talos e deixe amaciar.\nEspere amornar e misture os ovos, a farinha e o sal.\nFaça bolinhas e asse a 200 °C por 25 minutos, até dourar.",
                "Talos de couve, espinafre ou beterraba", "2 xícaras de talos picados\n1 cebola pequena\n2 ovos\n1 xícara de farinha de trigo\n1 colher (sopa) de óleo\n1 colher (chá) de sal", 6, 45, "Contém ovo e trigo.", geladeira),
            Escrever("Moqueca de banana-da-terra", CategoriaReceita.Principais, "Banana-da-terra", "Descasque as bananas e corte em rodelas grossas.\nEm uma panela de barro, aqueça o azeite com o urucum e refogue a cebola e o alho.\nFaça camadas de tomate, cebola e banana.\nTampe e cozinhe em fogo baixo por 20 minutos, sem mexer.\nFinalize com coentro e sirva quente.",
                "Banana-da-terra bem madura e tomate manchado", "4 bananas-da-terra maduras\n4 tomates maduros em rodelas\n2 cebolas em rodelas\n2 dentes de alho\n3 colheres (sopa) de azeite\n1 colher (chá) de urucum\nCoentro e sal a gosto", 4, 40, "Nenhum dos principais. Confira os rótulos.", geladeira),
            Escrever("Arroz com folhas de cenoura", CategoriaReceita.Acompanhamentos, "Cenoura", "Higienize as folhas e pique fino.\nRefogue o alho no óleo e junte a cenoura ralada.\nAcrescente o arroz, a água e o sal.\nQuando a água quase secar, misture as folhas, desligue e tampe por 5 minutos.",
                "Folhas e cenouras tortas", "1 xícara de arroz\n1 cenoura ralada\n1/2 xícara de folhas de cenoura\n2 dentes de alho\n1 colher (sopa) de óleo\n2 xícaras de água\nSal a gosto", 4, 30, "Nenhum dos principais. Confira os rótulos.", geladeira),
            Escrever("Pão de abóbora", CategoriaReceita.Paes, "Abóbora", "Cozinhe a abóbora, amasse e deixe amornar.\nMisture o fermento, o açúcar e a abóbora.\nJunte o ovo, o óleo, o sal e a farinha aos poucos, até desgrudar das mãos.\nDeixe crescer até dobrar de tamanho.\nModele, espere mais 30 minutos e asse a 180 °C por 35 minutos.",
                "Abóbora com casca marcada", "1 xícara de abóbora cozida\n10 g de fermento biológico seco\n2 colheres (sopa) de açúcar\n1 ovo\n3 colheres (sopa) de óleo\n1 colher (chá) de sal\n4 xícaras de farinha de trigo", 12, 150, "Contém ovo e trigo.", "Em saco fechado, por até 2 dias, ou congelado em fatias."),
            Escrever("Molho rústico de tomate maduro", CategoriaReceita.Molhos, "Tomate", "Higienize os tomates e corte em pedaços, com pele e sementes.\nRefogue a cebola e o alho no azeite.\nJunte os tomates e o sal e cozinhe por 30 minutos em fogo baixo.\nBata se quiser liso e finalize com manjericão.",
                "Tomate muito maduro, com pele e sementes", "1 kg de tomate maduro\n1 cebola\n3 dentes de alho\n3 colheres (sopa) de azeite\n1 colher (chá) de sal\nManjericão a gosto", 8, 45, "Nenhum dos principais. Confira os rótulos.", "Na geladeira por até 2 dias ou no congelador. Não guarde em vidro fora da geladeira."),
            Escrever("Bolo de banana com casca", CategoriaReceita.Doces, "Banana", "Lave bem as bananas em água corrente e higienize as cascas.\nBata no liquidificador as bananas com casca, os ovos e o óleo.\nMisture o açúcar, a farinha e, por último, o fermento.\nAsse a 180 °C por 40 minutos, até o palito sair limpo.",
                "Banana bem madura, com a casca", "3 bananas maduras com casca\n3 ovos\n1/2 xícara de óleo\n1 e 1/2 xícara de açúcar\n2 xícaras de farinha de trigo\n1 colher (sopa) de fermento químico", 12, 60, "Contém ovo e trigo.", "Coberto, por até 2 dias."),
            Escrever("Suco de casca de abacaxi", CategoriaReceita.Bebidas, "Abacaxi", "Escove a casca em água corrente e higienize.\nFerva as cascas na água por 15 minutos.\nEspere esfriar, coe e leve à geladeira.\nSirva gelado, com hortelã.",
                "Casca de abacaxi", "Casca de 1 abacaxi\n1 litro e meio de água\nHortelã a gosto", 6, 25, "Nenhum dos principais. Confira os rótulos.", "Na geladeira, em jarra tampada. Consuma no mesmo dia."),
            Escrever("Banana madura vai para o congelador", null, "Banana", "Descasque, corte em rodelas e congele em uma camada só. Depois junte tudo em um pote. Batida ainda congelada, vira um creme parecido com sorvete.", "Banana que amadureceu toda de uma vez"),
            Escrever("Caldo de aparas", null, "Cenoura", "Guarde no congelador pontas de cenoura, talos e cascas de cebola, sempre limpos e sem partes estragadas. Quando encher um pote, ferva com água por 40 minutos e coe.", "Pontas, talos e cascas limpas"),
            Escrever("Folhas que duram mais", null, "Folhas", "Seque bem as folhas depois de higienizar e guarde em pote com papel-toalha. A umidade é o que faz a folha estragar primeiro.", "Alface, couve e rúcula"),
            Escrever("Farofa de casca de banana", CategoriaReceita.Acompanhamentos, "Banana", "Higienize as cascas e pique bem fino.\nRefogue com cebola até secar a água.\nJunte a farinha de mandioca e mexa até ficar crocante.", "Casca de banana", "Cascas de 4 bananas\n1 cebola\n2 colheres (sopa) de óleo\n2 xícaras de farinha de mandioca\nSal a gosto", 6, 25,
                situacao: SituacaoReceita.Enviada));
        db.AddRange(
            new Integrante { Nome = "Estagiária Exemplo", Papel = PapelIntegrante.Estagiario, Funcao = "Rede Solidária e registros", Sobre = "Aqui entra uma frase curta que a própria pessoa escreve.", AutorizadoEm = Dia(-3), AutorizacaoOnde = "Pasta de exemplo", Publicado = true },
            new Integrante { Nome = "Estagiário Exemplo", Papel = PapelIntegrante.Estagiario, Funcao = "Ensaios na cozinha", AutorizadoEm = Dia(-3), AutorizacaoOnde = "Pasta de exemplo", Publicado = true },
            new Integrante { Nome = "Estudante Exemplo", Papel = PapelIntegrante.Estudante, Funcao = "Triagem e oficinas" });
        db.AddRange(RoteiroService.Modelo(publicar: true));

        // Uma prova de sabor já encerrada, outra com fichas ainda por lançar e a autoavaliação que a turma já terminou.
        Prova Provar(string codigo, int dias, int pessoas, params (int, int, int, int, int)[] notas) => new()
        {
            Prototipo = ensaios[0].Prototipo!, Data = Hora(dias, 10), Tipo = TipoProva.Aula, Codigo = codigo, Pessoas = pessoas, LiberadoPor = "Professora de exemplo",
            Notas = [.. notas.Select((n, i) => new Nota { Aparencia = n.Item1, Aroma = n.Item2, Sabor = n.Item3, Textura = n.Item4, Geral = n.Item5, Comentario = i == 1 ? "Ficou boa no mingau." : i == 2 ? "Senti uns grumos." : null })],
        };
        db.AddRange(
            Provar("DEMPRVA3", -5, 5, (7, 6, 7, 6, 7), (8, 7, 8, 7, 8), (6, 7, 7, 5, 7), (8, 8, 9, 7, 8), (7, 6, 6, 6, 6)),
            Provar("DEMPRVA2", -1, 8, (8, 7, 8, 8, 8), (7, 7, 7, 8, 8), (8, 8, 8, 7, 9), (9, 7, 8, 8, 8)));
        db.AddRange(
            new Autoavaliacao { Rendimento = Autonomia.Sozinho, BoasPraticas = Autonomia.Sozinho, Registro = Autonomia.ComAjuda, Aprendi = "Calcular quanto se perde na casca.", Falta = "Preencher a ficha sem ajuda.", Simulado = true },
            new Autoavaliacao { Rendimento = Autonomia.ComAjuda, BoasPraticas = Autonomia.Sozinho, Registro = Autonomia.ComAjuda, Aprendi = "Higienizar com a medida certa de cloro.", Simulado = true },
            new Autoavaliacao { Rendimento = Autonomia.AindaNao, BoasPraticas = Autonomia.ComAjuda, Registro = Autonomia.Sozinho, Falta = "Fazer a conta do rendimento.", Simulado = true });
        // Contato e prazo de exemplo. Quem responde pelos dados e a base legal ficam em branco, como em um sistema novo.
        await db.GravarAjusteAsync(BancoExtensoes.ChaveContato, "privacidade@exemplo.test (contato de exemplo)", ct);
        await db.GravarAjusteAsync(BancoExtensoes.ChavePrazo, "30", ct);

        Custo Gasto(int dias, CategoriaCusto categoria, string descricao, int centavos, OrigemCusto origem) => new() { Data = Dia(dias), Categoria = categoria, Descricao = descricao, ValorCentavos = centavos, Origem = origem, Simulado = true };
        db.AddRange(
            Gasto(-40, CategoriaCusto.Equipamento, "Medidor de pH", 28_900, OrigemCusto.Programa), Gasto(-38, CategoriaCusto.Embalagens, "Potes de vidro com tampa, 48 unidades", 14_400, OrigemCusto.Escola),
            Gasto(-9, CategoriaCusto.Ingredientes, "Vinagre, sal e temperos", 6_250, OrigemCusto.Escola), Gasto(-7, CategoriaCusto.Transporte, "Combustível para duas retiradas", 9_000, OrigemCusto.Equipe),
            Gasto(-3, CategoriaCusto.Impressao, "Fichas da oficina", 1_800, OrigemCusto.Escola));
        var riscos = MatrizDeRiscos.Inicial().ToArray();
        (riscos[3].Situacao, riscos[3].OQueFoiFeito) = (SituacaoRisco.Aconteceu, "O picles de chuchu parou em pH 4,8. O lote foi descartado e a receita voltou para ajuste.");
        db.AddRange(riscos);
        // A lista sugerida, com exemplos de como fica quando algo anda. O resto continua em aberto, como em um sistema novo.
        var pendencias = PendenciasIniciais.Criar();
        (pendencias[3].Situacao, pendencias[3].Prazo) = (SituacaoPendencia.Andamento, Dia(12));
        (pendencias[5].Situacao, pendencias[5].Decisao, pendencias[5].ResolvidaEm) = (SituacaoPendencia.Resolvida, "Texto de exemplo. Cópia toda sexta, em pendrive cifrado, no armário da coordenação.", Dia(-6));
        (pendencias[8].Titulo, pendencias[8].Situacao, pendencias[8].Decisao, pendencias[8].ResolvidaEm, pendencias[8].NoAviso) = ("Como conferimos quem pede os próprios dados", SituacaoPendencia.Resolvida, "Texto de exemplo. Ligamos para o contato que já está no cadastro.", Dia(-6), true);
        db.AddRange(pendencias);
        foreach (var (campo, texto) in new[]
        {
            ("resumo", "Texto de exemplo. Em doze meses, o laboratório recebeu frutas e hortaliças fora do padrão, conferiu cada lote e dividiu o que estava bom entre doação e aula."),
            ("aprendizados", "Pesar antes e depois de limpar mudou a forma de cozinhar da turma.\nA conta do rendimento ainda é o ponto mais difícil e precisa de mais uma aula."),
            ("replicacao", "Uma cozinha com balança, medidor de pH e geladeira.\nUma pessoa docente responsável pela triagem.\nPelo menos um feirante e uma instituição com anuência assinada."),
        })
            await db.GravarAjusteAsync($"final.teste.{campo}", texto, ct);
        await db.GravarAjusteAsync(ReceitasService.ChaveLiberado, "sim", ct);
        await db.GravarAjusteAsync(ReceitasService.ChaveLicenca, nameof(LicencaLivro.ByNc), ct);
        await db.SaveChangesAsync(ct);

        // Turma de exemplo: menos acertos antes, mais acertos depois.
        var oficina = await db.Oficinas.SingleAsync(o => o.AvaliacaoCodigo == "DEMAVAL2", ct);
        string[] p = [.. Questionario.Perguntas.Select(x => x.Id)];
        db.AddRange(
            new Avaliacao { OficinaId = oficina.Id, Momento = Momento.Antes, Certas = [p[2], p[5]], Preparo = Preparo.AindaNao }, new Avaliacao { OficinaId = oficina.Id, Momento = Momento.Antes, Certas = [p[0], p[2], p[3]], Preparo = Preparo.EmParte },
            new Avaliacao { OficinaId = oficina.Id, Momento = Momento.Antes, Certas = [p[2], p[3], p[5]], Preparo = Preparo.EmParte }, new Avaliacao { OficinaId = oficina.Id, Momento = Momento.Depois, Certas = [.. p[..5]], Preparo = Preparo.Sim, Comentario = "Mais tempo para a parte prática." },
            new Avaliacao { OficinaId = oficina.Id, Momento = Momento.Depois, Certas = [.. p], Preparo = Preparo.Sim }, new Avaliacao { OficinaId = oficina.Id, Momento = Momento.Depois, Certas = [p[0], p[1], p[2], p[3], p[5]], Preparo = Preparo.EmParte });
        await db.SaveChangesAsync(ct);
    }
}
