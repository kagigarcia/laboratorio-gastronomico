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

public sealed class PublicoService(Banco db, Contexto quem, Relogio relogio, LimiteTentativas limite, IIndicadoresService indicadores, CodigoInicial codigoInicial, IReceitasService receitas) : IPublicoService
{
    private static readonly ProjetoResponse Fixo = new(
        Projeto.Nome, Projeto.Instituicao, Projeto.Programa, Projeto.Equipe, Projeto.MetaKg, Projeto.MetaOperacoes, Projeto.MetaPessoas,
        Projeto.Meses, Projeto.Cronograma, Projeto.Criterios, Projeto.Familias, Projeto.Metas);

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

        return new(Fixo, modo, await db.LerAjusteAsync(BancoExtensoes.ChaveContato, ct),
            codigoInicial.Valor is not null && !await db.Usuarios.AnyAsync(ct),
            usuario is null ? null : new(usuario.Id, usuario.Nome, usuario.Email, usuario.Perfil),
            ultima is null ? null : GestaoService.Ver(ultima),
            [.. oficinas.OrderBy(o => o.Data ?? DateTimeOffset.MaxValue).Select(o => new OficinaPublicaResponse(o.Id, o.Titulo, o.Descricao, o.Data, o.Local,
                o.Vagas is { } v ? Math.Max(0, v - o.Inscricoes.Count) : null, o.Situacao == SituacaoOficina.Aberta))],
            [.. fichas.Select(p => new FichaPublicaResponse(p.Id, p.Codigo, p.Nome, p.Ensaio!.Familia, p.Porcoes, p.Ensaio.PesoFinalG, p.ModoPreparo!,
                p.PontosControle!, p.Alergenicos!, p.Limitacoes, p.Uso))],
            [.. materiais], await receitas.PublicadasAsync(demo, ct), await db.LerAjusteAsync(ReceitasService.ChaveLiberado, ct) == "sim");
    }

    public async Task<OfertaCriadaResponse> OfertarAsync(CriarOfertaRequest r, CancellationToken ct)
    {
        limite.Usar($"oferta:{quem.Origem}", 20, TimeSpan.FromHours(1));
        if (!r.Consentimento) throw new RegraException("É preciso ler o aviso de privacidade e autorizar o uso do contato.", campo: "consentimento");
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
            ConsentimentoEm = relogio.Agora, CriadaEm = relogio.Agora,
            Simulado = await db.ModoAsync(ct) == Modo.Demonstracao,
        };
        db.Ofertas.Add(oferta);
        await db.SaveChangesAsync(ct);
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

    public async Task<InscricaoCriadaResponse> InscreverAsync(int oficinaId, InscreverRequest r, bool peloSite, CancellationToken ct)
    {
        if (peloSite) limite.Usar($"oficina:{quem.Origem}", 20, TimeSpan.FromHours(1));
        if (!r.Consentimento) throw new RegraException("É preciso ler o aviso de privacidade e autorizar o uso dos dados.", campo: "consentimento");
        var o = await db.Oficinas.Include(x => x.Inscricoes).Where(x => x.Id == oficinaId).AcharAsync("Oficina não encontrada.", ct);
        if (peloSite && (o.Situacao != SituacaoOficina.Aberta || (o.Simulado && await db.ModoAsync(ct) == Modo.Real)))
            throw new RegraException("As inscrições desta oficina não estão abertas.");
        if (o.Situacao == SituacaoOficina.Cancelada) throw new RegraException("Esta oficina foi cancelada.");
        var nome = Regras.Texto(r.Nome, "nome", "Nome completo", 120);
        if (!nome.Contains(' ')) throw new RegraException("Nome completo: escreva nome e sobrenome.", campo: "nome");
        var chave = Regras.ChaveNome(nome);
        if (o.Inscricoes.Any(i => i.ChaveNome == chave)) throw new RegraException("Já existe uma inscrição com este nome nesta oficina.", 409, "nome");
        if (o.Vagas is { } v && o.Inscricoes.Count >= v) throw new RegraException("As vagas desta oficina acabaram.", 409);
        var i = new Inscricao
        {
            Nome = nome, ChaveNome = chave, Contato = peloSite || !string.IsNullOrWhiteSpace(r.Contato) ? Regras.Contato(r.Contato) : null, Menor = r.Menor,
            Responsavel = r.Menor ? Regras.Texto(r.Responsavel, "responsavel", "Responsável que autoriza", 120) : null, ConsentimentoEm = relogio.Agora,
        };
        o.Inscricoes.Add(i);
        await db.SaveChangesAsync(ct);
        return new(i.Id, o.Titulo);
    }

    private static bool EhLink(string? v) => Uri.TryCreate(v, UriKind.Absolute, out var u) && (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp);
    private static DateTimeOffset Meio(DateOnly d) => new(d, new TimeOnly(12, 0), TimeSpan.FromHours(-3));
}
