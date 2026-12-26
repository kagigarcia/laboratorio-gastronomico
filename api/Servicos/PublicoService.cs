using System.Globalization;
using Microsoft.EntityFrameworkCore;
using RedeSolidaria.Contratos;
using RedeSolidaria.Dados;
using RedeSolidaria.Dominio;

namespace RedeSolidaria.Servicos;

public interface IPublicoService
{
    Task<SiteResponse> SiteAsync(CancellationToken ct);
    Task<OfertaCriadaResponse> OfertarAsync(CriarOfertaRequest r, CancellationToken ct);
    Task<AcompanhamentoResponse> AcompanharAsync(string codigo, CancellationToken ct);
    Task<InscricaoCriadaResponse> InscreverAsync(int oficinaId, InscreverRequest r, bool peloSite, CancellationToken ct);
}

public sealed class PublicoService(Banco db, Contexto quem, Relogio relogio, LimiteTentativas limite, IIndicadoresService indicadores, CodigoInicial codigoInicial, IReceitasService receitas, IIntegrantesService integrantes, OpcoesLoginOficial oficial, IAvisoService aviso, Ambiente ambiente) : IPublicoService
{
    private static readonly ProjetoResponse Fixo = new(
        Projeto.Nome, Projeto.Instituicao, Projeto.Programa, [], Projeto.MetaKg, Projeto.MetaOperacoes, Projeto.MetaPessoas,
        [], Projeto.Cronograma, Projeto.Criterios, Projeto.Familias, Projeto.Metas, new Dictionary<string, int>());

    public async Task<SiteResponse> SiteAsync(CancellationToken ct)
    {
        var modo = await db.ModoAsync(ct);
        var demo = modo == Modo.Demonstracao;
        var usuario = quem.UsuarioId is { } id ? await db.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id, ct) : null;
        var ultima = await db.Publicacoes.AsNoTracking().OrderByDescending(p => p.Mes).FirstOrDefaultAsync(ct);
        var oficinas = await db.Oficinas.AsNoTracking().Include(o => o.Inscricoes)
            .Where(o => (o.Situacao == SituacaoOficina.Planejada || o.Situacao == SituacaoOficina.Aberta) && (demo || !o.Simulado)).ToListAsync(ct);
        var fichas = await db.Prototipos.AsNoTracking().Include(p => p.Ensaio).Where(p => p.Publicado && (demo || !p.Ensaio!.Simulado)).OrderBy(p => p.Id).ToListAsync(ct);
        var materiais = (await indicadores.EntregasAsync(ct))
            .Where(e => e.Publica && e.Situacao == SituacaoEntrega.Concluida && EhLink(e.Evidencia)).Select(e => new MaterialResponse(e.Titulo, e.Evidencia!));

        // Relatório e livro citam quem coordena, ensina e estagia; estudantes e apoio ficam na página da equipe.
        var equipe = (await integrantes.PublicosAsync(ct)).Integrantes.Where(i => i.Papel <= PapelIntegrante.Estagiario).Select(i => i.Nome);
        var alvos = await db.AlvosAsync(ct);
        // Os marcos acompanham a última publicação: o que veio depois dela ainda não é público.
        var marcos = ultima is null ? [] : (await indicadores.MarcosAsync(Relogio.Dia(ultima.PublicadaEm), ct)).Select(m => m.Kg * 1000 <= ultima.MassaG ? m : m with { Em = null });
        return new(Fixo with { Equipe = [.. equipe], Meses = Projeto.Meses(await db.InicioAsync(ct)), Alvos = Projeto.Ajustaveis.ToDictionary(m => m.Key, m => alvos.GetValueOrDefault(m.Key, m.Value.Proposta)) }, modo, await aviso.LerAsync(ct),
            codigoInicial.Valor is not null && !await db.Usuarios.AnyAsync(ct),
            usuario is null ? null : new(usuario.Id, usuario.Nome, usuario.Email, usuario.Perfil, usuario.ChaveOficial is not null, quem.PelaConta, quem.Provisoria),
            ultima is null ? null : GestaoService.Ver(ultima), [.. marcos],
            [.. oficinas.Where(AindaVem).OrderBy(o => o.Data ?? DateTimeOffset.MaxValue).Select(o => new OficinaPublicaResponse(o.Id, o.Titulo, o.Descricao, o.Data, o.Local,
                o.Vagas is { } v ? (v - o.Inscricoes.Count) switch { <= 0 => SituacaoVagas.Esgotadas, <= PoucasVagas => SituacaoVagas.Ultimas, _ => SituacaoVagas.Ha } : null, o.Situacao == SituacaoOficina.Aberta, o.Simulado))],
            [.. fichas.Select(p => new FichaPublicaResponse(p.Id, p.Codigo, p.Nome, p.Ensaio!.Familia, p.Porcoes, p.Ensaio.PesoFinalG, p.ModoPreparo!,
                p.PontosControle!, p.Alergenicos!, p.Limitacoes, p.Uso))],
            [.. materiais], await receitas.PublicadasAsync(demo, ct), await db.LerAjusteAsync(ReceitasService.ChaveLiberado, ct) == "sim", await db.Paradas.AnyAsync(p => p.Publicada, ct), oficial.Ligado ? oficial.Nome : null);
    }

    private const int PoucasVagas = 5, PorContato = 3;

    public async Task<OfertaCriadaResponse> OfertarAsync(CriarOfertaRequest r, CancellationToken ct)
    {
        await db.ExigirEnviosAsync(ambiente, ct);
        // A senha provisória só serve para escolher outra: quem criou o acesso também a conhece.
        if (r.EmPapel && (quem.UsuarioId is null || quem.ReceptorId is not null || quem.Provisoria)) throw new RegraException("Para passar uma ficha em papel, entre com a senha da equipe.", campo: "emPapel");
        // Depois de uma feira, a equipe pode ter uma pilha de fichas para passar.
        if (!r.EmPapel) limite.Usar($"oferta:{quem.Origem}", 20, TimeSpan.FromHours(1));
        if (!r.Consentimento) throw new RegraException(r.EmPapel ? "Só passe a ficha que está assinada por quem doou." : "É preciso ler o aviso de privacidade e autorizar o uso do contato.", campo: "consentimento");
        var versao = r.EmPapel ? null : await aviso.ConferirVersaoAsync(r.VersaoAviso, ct);
        var caixa = Regras.Caixa(r.Produtos);
        var oferta = new Oferta
        {
            Acompanhamento = Regras.NovoCodigo(10),
            Alimento = caixa.Count > 0 ? Regras.NomeDaCaixa(caixa) : Regras.Texto(r.Alimento ?? r.Produtos?.FirstOrDefault(), "alimento", "O que você tem para doar", 80),
            Produtos = caixa,
            QuantidadeG = Regras.Peso(r.QuantidadeG, "quantidadeG", "Quantidade"),
            Condicao = Regras.Escolha(r.Condicao, "condicao", "Como está o alimento"),
            RetirarAte = relogio.Futuro(r.RetirarAte, "retirarAte", "Retirar até"),
            Local = Regras.Texto(r.Local, "local", "Local de retirada"),
            Nome = Regras.Texto(r.Nome, "nome", "Seu nome", 120),
            Contato = Regras.Contato(r.Contato),
            ConsentimentoEm = relogio.Agora, VersaoAviso = versao, EmPapel = r.EmPapel, CriadaEm = relogio.Agora,
            Simulado = await db.ModoAsync(ct) == Modo.Demonstracao,
        };
        db.Ofertas.Add(oferta);
        await db.SaveChangesAsync(ct);
        db.Auditar(quem, relogio, oferta.EmPapel ? "passou oferta da ficha em papel" : "recebeu oferta pelo site", RedeService.Protocolo(oferta.Id));
        return new(RedeService.Protocolo(oferta.Id), oferta.Acompanhamento, oferta.Simulado);
    }

    public async Task<AcompanhamentoResponse> AcompanharAsync(string codigo, CancellationToken ct)
    {
        var chave = codigo.Trim().ToUpperInvariant();
        var o = await db.Ofertas.AsNoTracking().Include(x => x.Lotes).ThenInclude(l => l.Usos).Where(x => x.Acompanhamento == chave)
            .AcharAsync("Não encontramos uma doação com este código. Confira se digitou tudo.", ct);
        var lotes = o.Lotes.OrderBy(l => l.Id).ToList();
        List<EtapaResponse> etapas = [new("Oferta enviada", "A equipe do laboratório recebeu seu aviso.", EstadoEtapa.Feita, o.CriadaEm)];
        AcompanhamentoResponse Fim(string resumo, bool encerrado = false, IReadOnlyList<ProdutoAcompanhadoResponse>? caixa = null) =>
            new(RedeService.Protocolo(o.Id), lotes.Count == 1 ? lotes[0].Alimento : o.Alimento, lotes.Count == 0 ? o.QuantidadeG : lotes.Sum(l => l.RecebidoG), o.Simulado, encerrado, resumo, etapas, caixa ?? []);

        if (o.Situacao == SituacaoOferta.Recusada)
        {
            etapas.Add(new("Não foi possível receber", o.Motivo ?? "A equipe não pôde receber este alimento.", EstadoEtapa.Interrompida, null));
            return Fim("Desta vez não deu, mas obrigado por oferecer.", true);
        }
        if (lotes.Count == 0)
        {
            etapas.Add(new("Entrega e pesagem", "A equipe vai entrar em contato para combinar a retirada.", EstadoEtapa.Atual, null));
            etapas.Add(new("Triagem", "Cinco perguntas de segurança decidem o que pode ser aproveitado.", EstadoEtapa.Futura, null));
            etapas.Add(new("Destino", "Doação para uma instituição ou uso na cozinha do curso.", EstadoEtapa.Futura, null));
            return Fim("Estamos combinando a retirada com você.");
        }
        if (lotes.Count == 1)
        {
            var (resumo, encerrado) = Percorrer(lotes[0], etapas);
            return Fim(resumo, encerrado);
        }
        List<ProdutoAcompanhadoResponse> caixa = [.. lotes.Select(l =>
        {
            List<EtapaResponse> proprias = [];
            var (resumo, encerrado) = Percorrer(l, proprias);
            return new ProdutoAcompanhadoResponse(l.Alimento, l.RecebidoG, encerrado, resumo, proprias);
        })];
        var todos = caixa.All(p => p.Encerrado);
        etapas.Add(new("Caixa recebida", $"{Regras.Kg(lotes.Sum(l => l.RecebidoG))} na balança. Cada produto foi pesado separado e segue seu próprio caminho.", EstadoEtapa.Feita, Meio(lotes[0].RecebidoEm)));
        return Fim(todos ? "O caminho de todos os produtos da caixa terminou. Obrigado!" : "Sua caixa chegou. Veja abaixo onde está cada produto.", todos, caixa);
    }

    /// <summary>Etapas de um lote, da pesagem ao destino.</summary>
    private static (string Resumo, bool Encerrado) Percorrer(Lote l, List<EtapaResponse> etapas)
    {
        etapas.Add(new("Recebido e pesado", $"{Regras.Kg(l.RecebidoG)} na balança.", EstadoEtapa.Feita, Meio(l.RecebidoEm)));
        if (l.Situacao == SituacaoLote.Anulado)
        {
            etapas.Add(new("Registro anulado", "Houve um erro de registro. A equipe pode explicar.", EstadoEtapa.Interrompida, null));
            return ("Este registro foi anulado pela equipe.", true);
        }
        if (l.TriadoEm is null)
        {
            etapas.Add(new("Triagem", "A equipe está conferindo o alimento.", EstadoEtapa.Atual, null));
            etapas.Add(new("Destino", "Doação para uma instituição ou uso na cozinha do curso.", EstadoEtapa.Futura, null));
            return ("Seu alimento chegou e está na triagem.", false);
        }
        if (l.AprovadoG == 0)
        {
            etapas.Add(new("Triagem", "O alimento não passou nos critérios de segurança.", EstadoEtapa.Interrompida, l.TriadoEm));
            return ("Desta vez não foi possível aproveitar. Obrigado por oferecer.", true);
        }
        etapas.Add(new("Triagem", l.RecusadoG > 0 ? $"{Regras.Kg(l.AprovadoG!.Value)} aprovados e {Regras.Kg(l.RecusadoG.Value)} separados." : "Tudo aprovado.", EstadoEtapa.Feita, l.TriadoEm));
        if (l.Situacao == SituacaoLote.Confirmado)
        {
            etapas.Add(new("Entregue", $"Uma instituição recebeu {Regras.Kg(l.EntregueG!.Value)} e confirmou o peso.", EstadoEtapa.Feita, l.ConfirmadoEm));
            return ("Seu alimento chegou a quem precisa. Obrigado!", true);
        }
        if (l.Destino == Destino.Pedagogico && l.UsadoG > 0)
        {
            etapas.Add(new("Usado na cozinha", $"{Regras.Kg(l.UsadoG)} viraram aula e receita.", EstadoEtapa.Feita, null));
            return ("Seu alimento virou aprendizado na cozinha do curso. Obrigado!", true);
        }
        if (l.Situacao == SituacaoLote.SemDestino)
        {
            etapas.Add(new("Sem destino", "O alimento não chegou a ser aproveitado a tempo.", EstadoEtapa.Interrompida, null));
            return ("Não conseguimos dar destino a este lote.", true);
        }
        etapas.Add(new("Destino", l switch
        {
            { Destino: Destino.Pedagogico } => "Separado para uso na cozinha do curso.",
            { Situacao: SituacaoLote.Reservado } => "Uma instituição reservou e vai retirar.",
            _ => "Esperando uma instituição reservar.",
        }, EstadoEtapa.Atual, null));
        return ("Aprovado na triagem. Falta pouco.", false);
    }

    /// <summary>Depois do dia, a oficina sai do site e só a equipe inclui quem veio.</summary>
    private bool AindaVem(Oficina o) => o.Data is not { } d || Relogio.Dia(d) >= relogio.Hoje;

    public async Task<InscricaoCriadaResponse> InscreverAsync(int oficinaId, InscreverRequest r, bool peloSite, CancellationToken ct)
    {
        if (peloSite) await db.ExigirEnviosAsync(ambiente, ct);
        // Vem antes dos outros campos: quem não pode participar não precisa contar mais nada sobre si nem sobre o responsável.
        var idade = r.Menor == true ? await db.IdadeMinimaAsync(ct) : null;
        if (idade >= 18) throw new RegraException("As oficinas são para quem tem 18 anos ou mais.", campo: "menor");
        if (!r.Consentimento) throw new RegraException("É preciso ler o aviso de privacidade e autorizar o uso dos dados.", campo: "consentimento");
        var versao = peloSite ? await aviso.ConferirVersaoAsync(r.VersaoAviso, ct) : null;
        var o = await db.Oficinas.Include(x => x.Inscricoes).Where(x => x.Id == oficinaId && (peloSite || x.Simulado == quem.Simulado)).AcharAsync("Oficina não encontrada.", ct);
        if (peloSite && (o.Situacao != SituacaoOficina.Aberta || !AindaVem(o) || (o.Simulado && await db.ModoAsync(ct) == Modo.Real)))
            throw new RegraException("As inscrições desta oficina não estão abertas.");
        if (o.Situacao == SituacaoOficina.Cancelada) throw new RegraException("Esta oficina foi cancelada.");
        relogio.ConferirFimDoPrazo(o.LancarAte);
        var d = DadosDaInscricao.Ler(r.Nome, r.Contato, r.Menor, r.Responsavel, r.ContatoResponsavel, obrigatorio: peloSite);
        if (idade is not null && !(r.IdadeConfirmada >= idade)) throw new RegraException($"As oficinas são para quem tem {idade} anos ou mais. Confirme a idade.", campo: "idadeConfirmada");
        if (o.Vagas is { } v && o.Inscricoes.Count >= v) throw new RegraException("As vagas desta oficina acabaram.", 409);
        if (peloSite)
        {
            // Vem antes da conta por contato: quem só recebeu "aguarde" não pode ficar barrado até o dia da oficina.
            limite.Usar($"oficina:{quem.Origem}", 40, TimeSpan.FromHours(1)); // Uma turma inteira pode se inscrever pela mesma rede.
            // Um mesmo contato não enche a oficina de nomes falsos. A conta é só do que chegou desta rede, com o nome repetido junto:
            // olhar a lista da oficina revelaria, pela recusa, quem já está nela. O contato entra embaralhado, e a conta some quando o sistema reinicia.
            var contato = Regras.ChaveContato(d.ContatoResponsavel ?? d.Contato!);
            var ate = (o.Data ?? relogio.Agora).AddDays(1) - relogio.Agora;
            if (limite.Contar($"inscrever:{o.Id}:{quem.Origem}:{contato.GetHashCode(StringComparison.Ordinal)}", ate) > PorContato)
                throw new RegraException($"Este contato já enviou {PorContato} inscrições para esta oficina. Para incluir mais pessoas, fale com a equipe.", 409, d.ContatoResponsavel is null ? "contato" : "contatoResponsavel");
        }
        if (o.Inscricoes.Any(i => i.ChaveNome == d.Chave))
            // Pelo site, a resposta não diz se o nome já estava na lista: seria um jeito de descobrir quem vai à oficina.
            return peloSite ? new(null, o.Titulo) : throw new RegraException("Já existe uma inscrição com este nome nesta oficina.", 409, "nome");
        var i = new Inscricao
        {
            Nome = d.Nome, ChaveNome = d.Chave, Contato = d.Contato, Menor = d.Menor, Responsavel = d.Responsavel, ContatoResponsavel = d.ContatoResponsavel,
            ConsentimentoEm = relogio.Agora, PeloSite = peloSite, VersaoAviso = versao,
        };
        o.Inscricoes.Add(i);
        db.Auditar(quem, relogio, peloSite ? "recebeu inscrição pelo site" : "incluiu participante", $"oficina {o.Id}");
        await db.SaveChangesAsync(ct);
        return new(peloSite ? null : i.Id, o.Titulo);
    }

    private static bool EhLink(string? v) => Uri.TryCreate(v, UriKind.Absolute, out var u) && (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp);
    private static DateTimeOffset Meio(DateOnly d) => new(d, new TimeOnly(12, 0), TimeSpan.FromHours(-3));
}
