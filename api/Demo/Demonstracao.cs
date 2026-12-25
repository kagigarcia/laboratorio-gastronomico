using Microsoft.AspNetCore.Identity;
using RedeSolidaria.Dados;
using RedeSolidaria.Dominio;
using RedeSolidaria.Servicos;

namespace RedeSolidaria.Demo;

/// <summary>Dados inventados para conhecer o sistema. Tudo fica marcado como simulado.</summary>
internal static class Demonstracao
{
    /// <summary>Acessos de exemplo. Só existem no banco da demonstração, que é recriado a cada início.</summary>
    public static readonly (Perfil Perfil, string Email, string Senha)[] Acessos =
    [
        (Perfil.Coordenacao, "coordenacao@demo.test", "demo-coordenacao"),
        (Perfil.Equipe, "equipe@demo.test", "demo-equipe-01"),
        (Perfil.Receptor, "receptor@demo.test", "demo-receptor"),
    ];

    public static async Task SemearAsync(Banco db, Relogio relogio, CancellationToken ct = default)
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
        var hasher = new PasswordHasher<Usuario>();
        var usuarios = Acessos.Select(a =>
        {
            var u = new Usuario
            {
                Nome = a.Perfil switch { Perfil.Coordenacao => "Coordenação Demo", Perfil.Equipe => "Equipe Demo", _ => "Instituição Exemplo" },
                Email = a.Email, Perfil = a.Perfil, Selo = Guid.NewGuid().ToString("N"), Receptor = a.Perfil == Perfil.Receptor ? rc[0] : null,
            };
            u.SenhaHash = hasher.HashPassword(u, a.Senha);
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

        var novas = new[] { Ofertar("Repolho", 7_500, Condicao.Excedente, 0, null), Ofertar("Inhame", 11_000, Condicao.ForaPadrao, 0, null) };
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
                Processo = "1. Higienizar.\n2. Cortar.\n3. Cobrir com salmoura ácida.\n4. Medir o pH de equilíbrio.", PesoFinalG = 1_430, Ph = 4.8, Ajustes = "pH acima do limite: aumentar a acidificação.",
                Ingredientes = [new() { Nome = "Chuchu", BrutoG = 1_200, LiquidoG = 1_010 }, new() { Nome = "Vinagre", BrutoG = 500, LiquidoG = 500 }],
            },
        ];
        db.AddRange(ensaios);
        db.Add(new Prototipo
        {
            Ensaio = ensaios[0], Nome = "Farinha de banana-da-terra", Porcoes = 23, Responsavel = "Equipe de exemplo", Publicado = true, CustoCentavos = 420, CriadoEm = Dia(-6),
            ModoPreparo = "1. Higienize as bananas por 10 minutos em água clorada a 200 ppm e enxágue.\n2. Descasque e corte em fatias finas.\n3. Desidrate até as fatias quebrarem ao dobrar.\n4. Moa, peneire e embale seco e fechado.",
            PontosControle = "Umidade final entre 8% e 10%. Descartar se houver grumos, mofo ou odor.", Alergenicos = "Verificar contato cruzado com trigo no moinho.",
            Limitacoes = "Receita de demonstração do sistema, sem validação técnica.", Procedimento = "Registrar lote, peso bruto e líquido, tempo de secagem e umidade final.",
        });

        Inscricao Pessoa(string nome, bool presente = false) => new() { Nome = nome, ChaveNome = Regras.ChaveNome(nome), ConsentimentoEm = agora, Presente = presente };
        db.AddRange(
            new Oficina { Titulo = "Aproveitamento integral de hortaliças", Descricao = "Talos, cascas e folhas em preparos do dia a dia.", Data = Hora(-5, 14), Local = Projeto.Instituicao, Vagas = 15, Situacao = SituacaoOficina.Realizada, Simulado = true,
                Inscricoes = [Pessoa("Ana Exemplo", true), Pessoa("Bruno Exemplo", true), Pessoa("Carla Exemplo", true), Pessoa("Davi Exemplo")] },
            new Oficina { Titulo = "Secagem de frutas fora do padrão", Descricao = "Higienização, corte e desidratação de frutas maduras ou tortinhas.", Data = Hora(20, 14), Local = Projeto.Instituicao, Vagas = 20, Situacao = SituacaoOficina.Aberta, Simulado = true,
                Inscricoes = [Pessoa("Ana Exemplo"), Pessoa("Elisa Exemplo")] });

        Estudante[] turma = [.. "ABC".Select((c, i) => new Estudante { Nome = $"Estudante Exemplo {c}", Turma = "Gastronomia", Autorizacao = "Autorização de exemplo", Bolsista = i == 0, NotaAntes = 5 + i, NotaDepois = 8, Simulado = true })];
        db.Add(new Atividade { Data = Dia(-7), Descricao = "Ensaio de farinha de banana-da-terra", Supervisao = "Professora de exemplo", Estudantes = [.. turma] });
        db.Add(new EntregaRegistro { Id = "diagnostico", Situacao = SituacaoEntrega.Andamento, Observacao = "Exemplo de entrega em andamento." });
        await db.SaveChangesAsync(ct);
    }
}
