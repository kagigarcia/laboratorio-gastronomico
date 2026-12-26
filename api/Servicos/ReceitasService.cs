using Microsoft.EntityFrameworkCore;
using RedeSolidaria.Contratos;
using RedeSolidaria.Dados;
using RedeSolidaria.Dominio;

namespace RedeSolidaria.Servicos;

public interface IReceitasService
{
    Task<IReadOnlyList<ReceitaResponse>> ListarAsync(CancellationToken ct);
    Task<IReadOnlyList<ReceitaPublicaResponse>> PublicadasAsync(bool comTeste, CancellationToken ct);
    Task EnviarAsync(EnviarReceitaRequest r, CancellationToken ct);
    Task<int> SalvarAsync(int? id, SalvarReceitaRequest r, CancellationToken ct);
    Task ExcluirAsync(int id, CancellationToken ct);
    Task<AnexoArquivo> FotoAsync(int anexoId, CancellationToken ct);
    Task<LivroReceitasResponse> LivroPublicoAsync(CancellationToken ct);
    Task<LivroReceitasResponse> LivroDaEquipeAsync(CancellationToken ct);
    Task SalvarLivroAsync(SalvarLivroRequest r, CancellationToken ct);
}

/// <summary>Receitas, dicas e o livro que reúne tudo com os protótipos do laboratório.</summary>
public sealed class ReceitasService(Banco db, Contexto quem, Relogio relogio, LimiteTentativas limite, IAvisoService aviso, Ambiente ambiente) : IReceitasService
{
    public const string ChaveLiberado = "livro.liberado";
    private const string ChaveTitulo = "livro.titulo";
    private const string ChaveApresentacao = "livro.apresentacao";
    private const string ChaveAgradecimentos = "livro.agradecimentos";
    private const string ChaveReferencias = "livro.referencias";
    public const string ChaveLicenca = "livro.licenca";
    private const string TituloPadrao = "Nada se perde: receitas da Rede Solidária";
    private const string ApresentacaoPadrao =
        "Uma cenoura torta tem o mesmo sabor de uma reta. Uma banana muito madura rende o melhor bolo. Este livro reúne receitas e dicas para aproveitar por inteiro frutas e hortaliças que costumam ficar para trás.\n" +
        "As receitas nasceram no laboratório de gastronomia, nas oficinas e na cozinha de quem participou do projeto.";

    private const string Fora = " As fotos e as marcas da escola e do governo ficam fora da licença.";
    public static readonly IReadOnlyDictionary<LicencaLivro, LicencaResponse> Licencas = new LicencaResponse[]
    {
        new(LicencaLivro.ByNc, "CC BY-NC 4.0", "Você pode copiar, distribuir e adaptar este livro, desde que cite a fonte e não o venda." + Fora, "https://creativecommons.org/licenses/by-nc/4.0/deed.pt-br"),
        new(LicencaLivro.ByNcSa, "CC BY-NC-SA 4.0", "Você pode copiar, distribuir e adaptar este livro, desde que cite a fonte, não o venda e use esta mesma licença no que criar." + Fora, "https://creativecommons.org/licenses/by-nc-sa/4.0/deed.pt-br"),
        new(LicencaLivro.ByNcNd, "CC BY-NC-ND 4.0", "Você pode copiar e distribuir este livro inteiro, desde que cite a fonte, não o venda e não mude o conteúdo." + Fora, "https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br"),
    }.ToDictionary(l => l.Id);

    // ---------- Receitas e dicas ----------

    public async Task<IReadOnlyList<ReceitaResponse>> ListarAsync(CancellationToken ct)
    {
        var l = await db.Receitas.AsNoTracking().Where(r => r.Simulado == quem.Simulado).ToListAsync(ct);
        var fotos = await FotosAsync(TipoAnexo.Receita, ct);
        return [.. l.OrderBy(r => r.Situacao).ThenByDescending(r => r.Id).Select(r => new ReceitaResponse(r.Id, r.Situacao, r.PeloSite, r.CriadaEm, r.AutorizadoEm, Ver(r, fotos), r.VersaoAviso))];
    }

    public async Task<IReadOnlyList<ReceitaPublicaResponse>> PublicadasAsync(bool comTeste, CancellationToken ct) => await PublicadasAsync(db.Receitas.Where(r => comTeste || !r.Simulado), ct);

    private async Task<IReadOnlyList<ReceitaPublicaResponse>> PublicadasAsync(IQueryable<Receita> receitas, CancellationToken ct)
    {
        var l = await receitas.AsNoTracking().Where(r => r.Situacao == SituacaoReceita.Publicada).ToListAsync(ct);
        var fotos = await FotosAsync(TipoAnexo.Receita, ct);
        return [.. l.OrderBy(r => r.Categoria).ThenBy(r => r.Titulo, StringComparer.Create(Regras.PtBr, true)).Select(r => Ver(r, fotos))];
    }

    private static ReceitaPublicaResponse Ver(Receita r, Dictionary<string, int> fotos) => new(r.Id, r.Tipo, r.Titulo, r.Categoria, r.Alimento, r.Porcoes, r.Minutos, r.Ingredientes, r.Preparo,
        r.Aproveita, r.Alergenicos, r.Guardar, r.Autor, Foto(fotos, r.Id));

    private static int? Foto(Dictionary<string, int> fotos, int id) => fotos.TryGetValue(id.ToString(System.Globalization.CultureInfo.InvariantCulture), out var f) ? f : null;

    /// <summary>A primeira foto de cada registro.</summary>
    private Task<Dictionary<string, int>> FotosAsync(TipoAnexo tipo, CancellationToken ct) => db.Anexos.Where(a => a.Tipo == tipo && a.Formato != Regras.Pdf)
        .GroupBy(a => a.Alvo).Select(g => new { g.Key, Id = g.Min(a => a.Id) }).ToDictionaryAsync(g => g.Key, g => g.Id, ct);

    public async Task EnviarAsync(EnviarReceitaRequest r, CancellationToken ct)
    {
        await db.ExigirEnviosAsync(ambiente, ct);
        limite.Usar($"receita:{quem.Origem}", 20, TimeSpan.FromHours(1));
        if (!r.Consentimento) throw new RegraException("É preciso autorizar a publicação para enviar.", campo: "consentimento");
        var x = new Receita
        {
            Titulo = "", Preparo = "", PeloSite = true, Situacao = SituacaoReceita.Enviada, CriadaEm = relogio.Agora, AutorizadoEm = relogio.Agora, VersaoAviso = await aviso.ConferirVersaoAsync(r.VersaoAviso, ct),
            Simulado = await db.ModoAsync(ct) == Modo.Demonstracao,
        };
        Preencher(x, r);
        db.Receitas.Add(x);
        await db.SaveChangesAsync(ct);
        // O título é texto livre e pode ter um nome ("Bolo da dona Ana"). O histórico não se apaga, então guarda só o número.
        db.Auditar(quem, relogio, "recebeu receita ou dica pelo site", $"receita {x.Id}");
    }

    public async Task<int> SalvarAsync(int? id, SalvarReceitaRequest r, CancellationToken ct)
    {
        var x = id is null ? db.Receitas.Add(new Receita { Titulo = "", Preparo = "", CriadaEm = relogio.Agora, Simulado = quem.Simulado }).Entity
            : await db.Receitas.Where(y => y.Id == id && y.Simulado == quem.Simulado).AcharAsync("Receita não encontrada.", ct);
        var autor = x.Autor;
        Preencher(x, r);
        // Quem autorizou foi a pessoa com aquele nome. Trocou o nome, precisa de outra autorização.
        if (x.Autor != autor || x.Autor is null) x.AutorizadoEm = null;
        if (r.Autorizado && x.Autor is not null) x.AutorizadoEm ??= relogio.Agora;
        if (r.Publicar && x.Autor is not null && x.AutorizadoEm is null) throw new RegraException("Para publicar com um nome, confirme que a pessoa autorizou por escrito. Sem autorização, deixe o nome em branco.", campo: "autorizado");
        if (r.Publicar && x.Tipo == TipoReceita.Receita)
        {
            if (x.Categoria is null) throw new RegraException("Para publicar, escolha o tipo de prato.", campo: "categoria");
            if (x.Alergenicos is null) throw new RegraException("Para publicar, informe os alergênicos. Se não houver, escreva “nenhum”.", campo: "alergenicos");
        }
        x.Situacao = r.Publicar ? SituacaoReceita.Publicada : SituacaoReceita.Rascunho;
        await db.SaveChangesAsync(ct);
        db.Auditar(quem, relogio, r.Publicar ? "publicou receita ou dica" : "salvou receita ou dica", $"receita {x.Id}");
        return x.Id;
    }

    private static void Preencher(Receita x, EnviarReceitaRequest r)
    {
        x.Tipo = Regras.Escolha(r.Tipo, "tipo", "O que você vai registrar");
        var receita = x.Tipo == TipoReceita.Receita;
        x.Titulo = Regras.Texto(r.Titulo, "titulo", receita ? "Nome da receita" : "Título da dica", 120);
        x.Ingredientes = receita ? Regras.Texto(r.Ingredientes, "ingredientes", "Ingredientes", 3000) : null;
        x.Preparo = Regras.Texto(r.Preparo, "preparo", receita ? "Modo de preparo" : "A dica", 6000);
        x.Categoria = receita && r.Categoria is not null ? Regras.Escolha(r.Categoria, "categoria", "Tipo de prato") : null;
        x.Porcoes = receita ? Regras.Inteiro(r.Porcoes, "porcoes", "Porções") : null;
        x.Minutos = receita ? Regras.Inteiro(r.Minutos, "minutos", "Tempo de preparo") : null;
        x.Alimento = Regras.Opcional(r.Alimento, "alimento", "Alimento principal", 80);
        x.Aproveita = Regras.Opcional(r.Aproveita, "aproveita", "O que aproveita");
        x.Alergenicos = receita ? Regras.Opcional(r.Alergenicos, "alergenicos", "Alergênicos", 300) : null;
        x.Guardar = Regras.Opcional(r.Guardar, "guardar", "Como guardar", 500);
        x.Autor = Regras.Opcional(r.Autor, "autor", "Quem enviou", 120);
    }

    public async Task ExcluirAsync(int id, CancellationToken ct)
    {
        var x = await db.Receitas.Where(y => y.Id == id && y.Simulado == quem.Simulado).AcharAsync("Receita não encontrada.", ct);
        if (x.Situacao != SituacaoReceita.Enviada && !quem.Coordenacao) throw new RegraException("Só a coordenação exclui receitas já aceitas.", 403);
        db.Receitas.Remove(x);
        await db.ApagarAnexosAsync(TipoAnexo.Receita, id, ct);
        db.Auditar(quem, relogio, "excluiu receita ou dica", $"receita {id}");
    }

    /// <summary>Só a foto escolhida para o livro sai para o site, e só depois de o conteúdo ser publicado.</summary>
    public async Task<AnexoArquivo> FotoAsync(int anexoId, CancellationToken ct)
    {
        var a = await db.Anexos.AsNoTracking().Where(x => x.Id == anexoId && x.Formato != Regras.Pdf && (x.Tipo == TipoAnexo.Receita || x.Tipo == TipoAnexo.Prototipo)).AcharAsync("Foto não encontrada.", ct);
        var id = int.Parse(a.Alvo, System.Globalization.CultureInfo.InvariantCulture);
        var teste = await db.ModoAsync(ct) == Modo.Demonstracao;
        var publica = a.Tipo == TipoAnexo.Receita
            ? await db.Receitas.AnyAsync(r => r.Id == id && r.Situacao == SituacaoReceita.Publicada && (teste || !r.Simulado), ct)
            : await db.Prototipos.AnyAsync(p => p.Id == id && p.Publicado && (teste || !p.Ensaio!.Simulado), ct);
        if (!publica || Foto(await FotosAsync(a.Tipo, ct), id) != a.Id) throw new RegraException("Foto não encontrada.", 404);
        // O nome original do arquivo pode identificar alguém; para o site ele não importa.
        return new("receita", a.Formato, a.Conteudo);
    }

    // ---------- Livro ----------

    public async Task<LivroReceitasResponse> LivroPublicoAsync(CancellationToken ct)
    {
        if (await db.LerAjusteAsync(ChaveLiberado, ct) != "sim") throw new RegraException("O livro ainda está sendo escrito. Enquanto isso, veja as receitas em Aprender.", 404);
        var livro = await LivroAsync(null, ct);
        return livro.Receitas.Count + livro.Fichas.Count > 0 ? livro : throw new RegraException("O livro ainda não tem receitas publicadas.", 404);
    }

    public Task<LivroReceitasResponse> LivroDaEquipeAsync(CancellationToken ct) => LivroAsync(quem.Simulado, ct);

    /// <param name="caderno">Caderno da equipe; vazio para o site, que mostra o de teste só antes da operação real.</param>
    private async Task<LivroReceitasResponse> LivroAsync(bool? caderno, CancellationToken ct)
    {
        var teste = caderno ?? await db.ModoAsync(ct) == Modo.Demonstracao;
        var somente = caderno is not null;
        var textos = await PublicadasAsync(db.Receitas.Where(r => r.Simulado == teste || (!somente && !r.Simulado)), ct);
        var prototipos = await db.Prototipos.AsNoTracking().Include(p => p.Ensaio!).ThenInclude(e => e.Ingredientes)
            .Where(p => p.Publicado && (p.Ensaio!.Simulado == teste || (!somente && !p.Ensaio.Simulado))).ToListAsync(ct);
        var licoes = await db.Ensaios.AsNoTracking().Where(e => e.LicaoNoLivro && e.Licao != null && (e.Simulado == teste || (!somente && !e.Simulado))).OrderBy(e => e.Data).ThenBy(e => e.Id).ToListAsync(ct);
        var fotos = await FotosAsync(TipoAnexo.Prototipo, ct);
        return new(
            await db.LerAjusteAsync(ChaveTitulo, ct) ?? TituloPadrao, await db.LerAjusteAsync(ChaveApresentacao, ct) ?? ApresentacaoPadrao,
            await db.LerAjusteAsync(ChaveAgradecimentos, ct) is { Length: > 0 } a ? a : null, await db.LerAjusteAsync(ChaveReferencias, ct) is { Length: > 0 } f ? f : null,
            await db.LerAjusteAsync(ChaveLiberado, ct) == "sim", teste, relogio.Hoje.Year,
            [.. textos.Where(r => r.Tipo == TipoReceita.Receita)],
            [.. prototipos.OrderBy(p => p.Ensaio!.Familia).ThenBy(p => p.Nome, StringComparer.Create(Regras.PtBr, true)).Select(p => new FichaLivroResponse(p.Id, p.Codigo, p.Nome, p.Ensaio!.Familia, p.Porcoes,
                p.Ensaio.PesoFinalG, [.. p.Ensaio.Ingredientes.OrderBy(i => i.Id).Select(i => new IngredienteLivroResponse(i.Nome, i.LiquidoG))], p.ModoPreparo!, p.PontosControle!, p.Alergenicos!,
                p.Armazenamento, p.Limitacoes, p.Uso, Foto(fotos, p.Id)))],
            [.. textos.Where(r => r.Tipo == TipoReceita.Dica)],
            [.. licoes.Select(e => new LicaoLivroResponse(e.Id, e.Nome, e.Familia, e.Licao!, e.Ajustes))],
            Enum.TryParse<LicencaLivro>(await db.LerAjusteAsync(ChaveLicenca, ct), out var licenca) ? Licencas[licenca] : null);
    }

    public async Task SalvarLivroAsync(SalvarLivroRequest r, CancellationToken ct)
    {
        var titulo = Regras.Texto(r.Titulo, "titulo", "Título do livro", 90);
        var apresentacao = Regras.Texto(r.Apresentacao, "apresentacao", "Apresentação", 3000);
        var agradecimentos = Regras.Opcional(r.Agradecimentos, "agradecimentos", "Agradecimentos", 2000);
        var referencias = Regras.Opcional(r.Referencias, "referencias", "Referências", 3000);
        LicencaLivro? licenca = r.Licenca is null ? null : Regras.Escolha(r.Licenca, "licenca", "Licença");
        if (r.Liberado)
        {
            var livro = await LivroAsync(null, ct);
            if (livro.Receitas.Count + livro.Fichas.Count == 0) throw new RegraException("Publique pelo menos uma receita antes de abrir o livro no site.", campo: "liberado");
        }
        await db.GravarAjusteAsync(ChaveTitulo, titulo, ct);
        await db.GravarAjusteAsync(ChaveApresentacao, apresentacao, ct);
        await db.GravarAjusteAsync(ChaveAgradecimentos, agradecimentos ?? "", ct);
        await db.GravarAjusteAsync(ChaveReferencias, referencias ?? "", ct);
        await db.GravarAjusteAsync(ChaveLicenca, licenca?.ToString() ?? "", ct);
        await db.GravarAjusteAsync(ChaveLiberado, r.Liberado ? "sim" : "não", ct);
        db.Auditar(quem, relogio, r.Liberado ? "salvou o livro, aberto no site" : "salvou o livro, só para a equipe");
    }
}
