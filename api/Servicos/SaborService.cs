using Microsoft.EntityFrameworkCore;
using RedeSolidaria.Contratos;
using RedeSolidaria.Dados;
using RedeSolidaria.Dominio;

namespace RedeSolidaria.Servicos;

public interface ISaborService
{
    Task<IReadOnlyList<ProvaResponse>> ListarAsync(CancellationToken ct);
    Task<int> SalvarAsync(int? id, SalvarProvaRequest r, CancellationToken ct);
    /// <summary>Fecha antes do prazo, para ver as notas ainda na aula. Não dá para abrir de novo.</summary>
    Task EncerrarAsync(int id, CancellationToken ct);
    Task CorrigirLiberacaoAsync(int id, string? liberadoPor, CancellationToken ct);
    Task ExcluirAsync(int id, CancellationToken ct);
    Task<ProvaPublicaResponse> AbrirAsync(string codigo, CancellationToken ct);
    Task ProvarAsync(string codigo, ProvarRequest r, CancellationToken ct);
    Task<AutoavaliacaoResponse> AutoavaliacaoAsync(CancellationToken ct);
    Task AbrirAutoavaliacaoAsync(CancellationToken ct);
    Task FecharAutoavaliacaoAsync(CancellationToken ct);
    Task ApagarAutoavaliacaoAsync(CancellationToken ct);
    Task<AutoavaliacaoAbertaResponse> AbrirQuestionarioAsync(string codigo, CancellationToken ct);
    Task AutoavaliarAsync(string codigo, AutoavaliarRequest r, CancellationToken ct);
}

/// <summary>Prova de sabor dos protótipos e autoavaliação dos estudantes. As duas são voluntárias e sem nome.</summary>
public sealed class SaborService(Banco db, Contexto quem, Relogio relogio, LimiteTentativas limite) : ISaborService
{
    public const int NotaMaxima = 9;
    private const int MaximoPessoas = 200;

    private IQueryable<Prova> Provas => db.Provas.Include(p => p.Notas).Include(p => p.Prototipo!).ThenInclude(p => p.Ensaio!).ThenInclude(e => e.Ingredientes);

    // ---------- Provas de sabor ----------

    public async Task<IReadOnlyList<ProvaResponse>> ListarAsync(CancellationToken ct) =>
        [.. (await Provas.AsNoTracking().Where(p => p.Prototipo!.Ensaio!.Simulado == quem.Simulado).ToListAsync(ct)).OrderByDescending(p => p.Data).ThenByDescending(p => p.Id).Select(Ver)];

    private ProvaResponse Ver(Prova p)
    {
        var n = p.Notas;
        var encerrada = Encerrada(p);
        var mostra = Anonimato.Mostra(n.Count, encerrada);
        return new(p.Id, p.PrototipoId, p.Prototipo!.Codigo, p.Prototipo.Nome, p.Data, p.Tipo, p.Codigo, p.Pessoas, p.LiberadoPor, p.AprovacaoCep, p.LancarAte, encerrada, n.Count,
            mostra ? new(n.Average(x => x.Aparencia), n.Average(x => x.Aroma), n.Average(x => x.Sabor), n.Average(x => x.Textura), n.Average(x => x.Geral)) : null,
            mostra ? [.. Enumerable.Range(1, NotaMaxima).Select(i => n.Count(x => x.Geral == i))] : [],
            mostra ? [.. n.Where(x => x.Comentario is not null).Select(x => x.Comentario!).Order(StringComparer.Create(Regras.PtBr, true))] : []);
    }

    private bool Encerrada(Prova p) => p.EncerradaEm is not null || p.Notas.Count >= p.Pessoas || relogio.Agora > p.LancarAte;

    private Task<Prova> DoCadernoAsync(int id, CancellationToken ct) => Provas.Where(p => p.Id == id && p.Prototipo!.Ensaio!.Simulado == quem.Simulado).AcharAsync("Prova não encontrada.", ct);

    public async Task EncerrarAsync(int id, CancellationToken ct)
    {
        var x = await DoCadernoAsync(id, ct);
        if (Encerrada(x)) throw new RegraException("Esta prova já está encerrada.", 409);
        if (x.Notas.Count < Anonimato.Minimo) throw new RegraException($"Espere pelo menos {Anonimato.Minimo} respostas. Com menos, o resultado não aparece, para ninguém ser identificado.", 409);
        x.EncerradaEm = relogio.Agora;
        db.Auditar(quem, relogio, "encerrou prova de sabor", x.Prototipo!.Codigo);
    }

    public async Task<int> SalvarAsync(int? id, SalvarProvaRequest r, CancellationToken ct)
    {
        var x = id is { } n ? await DoCadernoAsync(n, ct) : null;
        if (x?.Notas.Count > 0) throw new RegraException("Esta prova já tem respostas e não pode mais mudar.", 409);
        var p = await db.Prototipos.Include(y => y.Ensaio).FirstOrDefaultAsync(y => y.Id == r.PrototipoId && y.Ensaio!.Simulado == quem.Simulado, ct)
            ?? throw new RegraException("Escolha o protótipo que vai ser provado.", campo: "prototipoId");
        var tipo = Regras.Escolha(r.Tipo, "tipo", "Quem vai provar");
        Liberado(p, tipo);
        if (r.Data is not { } data) throw new RegraException("Dia e hora: informe quando vai ser a prova.", campo: "data");
        relogio.Perto(data, "data", "Dia e hora");
        if (data.AddHours(Projeto.HorasParaLancar) < relogio.Agora) throw new RegraException($"Dia e hora: o prazo de {Projeto.HorasParaLancar} horas para lançar as fichas já passou.", campo: "data");
        var pessoas = Regras.Inteiro(r.Pessoas, "pessoas", "Quantas pessoas") ?? 0;
        if (pessoas is < Anonimato.Minimo or > MaximoPessoas) throw new RegraException($"Quantas pessoas: informe de {Anonimato.Minimo} a {MaximoPessoas}. Com menos, as notas mostrariam a opinião de alguém.", campo: "pessoas");
        var liberado = Regras.Texto(r.LiberadoPor, "liberadoPor", "Quem liberou", 120);
        var cep = tipo == TipoProva.Convidados ? Regras.Texto(r.AprovacaoCep, "aprovacaoCep", "Parecer do comitê de ética", 120) : null;

        x ??= db.Provas.Add(new Prova { Codigo = Regras.NovoCodigo(8), LiberadoPor = liberado }).Entity;
        (x.PrototipoId, x.Data, x.Tipo, x.Pessoas, x.LiberadoPor, x.AprovacaoCep) = (p.Id, data, tipo, pessoas, liberado, cep);
        await db.SaveChangesAsync(ct);
        db.Auditar(quem, relogio, "marcou prova de sabor", p.Codigo);
        return x.Id;
    }

    /// <summary>Com notas, a prova não muda mais. O nome de quem liberou, sim: a pessoa pode pedir para corrigir ou tirar.</summary>
    public async Task CorrigirLiberacaoAsync(int id, string? liberadoPor, CancellationToken ct)
    {
        var x = await DoCadernoAsync(id, ct);
        x.LiberadoPor = Regras.Texto(liberadoPor, "liberadoPor", "Quem liberou", 120);
        db.Auditar(quem, relogio, "corrigiu quem liberou a prova", x.Prototipo!.Codigo);
    }

    /// <summary>Ninguém prova o que ainda não tem ficha completa e controle atingido.</summary>
    private static void Liberado(Prototipo p, TipoProva tipo)
    {
        var e = p.Ensaio!;
        if (!p.FichaCompleta) throw new RegraException("Complete a ficha técnica antes: quem prova precisa conhecer os ingredientes e os alergênicos.", campo: "prototipoId");
        var s = Regras.AvaliarSeguranca(e.Familia, e.Ph, e.Umidade, e.AtividadeAgua);
        if (s.Nivel == NivelSeguranca.NaoServir || (s.Nivel == NivelSeguranca.Atencao && e.Familia != Familia.Molhos)) throw new RegraException($"Este protótipo não pode ser servido. {s.Texto}", campo: "prototipoId");
        if (tipo == TipoProva.Convidados && p.Uso != UsoPrototipo.PodeAvancar)
            throw new RegraException("Este protótipo é só educativo. Para convidados, ele precisa de validação técnica registrada na ficha.", campo: "tipo");
    }

    public async Task ExcluirAsync(int id, CancellationToken ct)
    {
        var x = await DoCadernoAsync(id, ct);
        db.Provas.Remove(x);
        db.Auditar(quem, relogio, x.Notas.Count > 0 ? "excluiu prova de sabor e as notas" : "excluiu prova de sabor", x.Prototipo!.Codigo);
    }

    private async Task<Prova> AbertaAsync(string codigo, CancellationToken ct)
    {
        var limpo = codigo.Trim().ToUpperInvariant();
        var x = await Provas.Where(p => p.Codigo == limpo).AcharAsync("Prova não encontrada. Confira o código com a equipe.", ct);
        if (x.EncerradaEm is not null) throw new RegraException("A equipe já encerrou esta prova.", 409);
        relogio.ConferirLancamento(x.Data, x.LancarAte, "da prova");
        Liberado(x.Prototipo!, x.Tipo); // Vale de novo na hora: a ficha pode ter mudado depois de a prova ser marcada.
        return x;
    }

    public async Task<ProvaPublicaResponse> AbrirAsync(string codigo, CancellationToken ct)
    {
        var x = await AbertaAsync(codigo, ct);
        var p = x.Prototipo!;
        return new(p.Nome, p.Ensaio!.Simulado, x.Tipo, [.. p.Ensaio.Ingredientes.OrderBy(i => i.Id).Select(i => i.Nome).Distinct()], p.Alergenicos!);
    }

    public async Task ProvarAsync(string codigo, ProvarRequest r, CancellationToken ct)
    {
        limite.Usar($"provar:{quem.Origem}", 200, TimeSpan.FromHours(1)); // A turma inteira responde pela mesma rede.
        var x = await AbertaAsync(codigo, ct);
        if (!r.Aceite) throw new RegraException("Confirme que leu os ingredientes e quer participar.", campo: "aceite");
        static int Nota(int? valor, string campo, string rotulo) => valor is >= 1 and <= NotaMaxima ? valor.Value : throw new RegraException($"{rotulo}: escolha uma nota de 1 a {NotaMaxima}.", campo: campo);
        var n = new Nota
        {
            ProvaId = x.Id, Aparencia = Nota(r.Aparencia, "aparencia", "Aparência"), Aroma = Nota(r.Aroma, "aroma", "Cheiro"), Sabor = Nota(r.Sabor, "sabor", "Sabor"),
            Textura = Nota(r.Textura, "textura", "Textura"), Geral = Nota(r.Geral, "geral", "No geral"), Comentario = Regras.Opcional(r.Comentario, "comentario", "Comentário", 500),
        };
        if (x.Notas.Count >= x.Pessoas) throw new RegraException("Já chegaram as notas de todas as pessoas desta prova. Fale com a equipe se faltou a sua.", 409);
        db.Notas.Add(n);
    }

    // ---------- Autoavaliação dos estudantes ----------

    private static string Chave(bool simulado) => simulado ? "autoavaliacao.teste" : "autoavaliacao.oficial";

    public async Task<AutoavaliacaoResponse> AutoavaliacaoAsync(CancellationToken ct)
    {
        var a = await db.Autoavaliacoes.AsNoTracking().Where(x => x.Simulado == quem.Simulado).ToListAsync(ct);
        var codigo = await db.LerAjusteAsync(Chave(quem.Simulado), ct);
        var mostra = Anonimato.Mostra(a.Count, string.IsNullOrEmpty(codigo));
        AutonomiaResponse? Contar(Func<Autoavaliacao, Autonomia> qual) =>
            mostra ? new(a.Count(x => qual(x) == Autonomia.Sozinho), a.Count(x => qual(x) == Autonomia.ComAjuda), a.Count(x => qual(x) == Autonomia.AindaNao)) : null;
        IReadOnlyList<string> Textos(Func<Autoavaliacao, string?> qual) => mostra ? [.. a.Select(qual).OfType<string>().Order(StringComparer.Create(Regras.PtBr, true))] : [];
        return new(string.IsNullOrEmpty(codigo) ? null : codigo, await EstudantesAsync(quem.Simulado, ct), a.Count, Contar(x => x.Rendimento), Contar(x => x.BoasPraticas), Contar(x => x.Registro),
            Textos(x => x.Aprendi), Textos(x => x.Falta));
    }

    private Task<int> EstudantesAsync(bool simulado, CancellationToken ct) => db.Estudantes.CountAsync(e => e.Simulado == simulado, ct);

    public async Task AbrirAutoavaliacaoAsync(CancellationToken ct)
    {
        if (await EstudantesAsync(quem.Simulado, ct) == 0) throw new RegraException("Cadastre os estudantes antes: o número deles é o limite de respostas.", 409);
        if (string.IsNullOrEmpty(await db.LerAjusteAsync(Chave(quem.Simulado), ct)) && await db.Autoavaliacoes.CountAsync(x => x.Simulado == quem.Simulado, ct) >= Anonimato.Minimo)
            throw new RegraException("O resultado desta turma já apareceu. Uma resposta nova seria descoberta pela diferença. Para fazer outra rodada, anote o resultado e apague as respostas.", 409);
        await db.GravarAjusteAsync(Chave(quem.Simulado), Regras.NovoCodigo(8), ct);
        db.Auditar(quem, relogio, "abriu a autoavaliação dos estudantes");
    }

    public async Task FecharAutoavaliacaoAsync(CancellationToken ct)
    {
        await db.GravarAjusteAsync(Chave(quem.Simulado), "", ct);
        db.Auditar(quem, relogio, "fechou a autoavaliação dos estudantes");
    }

    public async Task ApagarAutoavaliacaoAsync(CancellationToken ct)
    {
        await db.Autoavaliacoes.Where(x => x.Simulado == quem.Simulado).ExecuteDeleteAsync(ct);
        db.Auditar(quem, relogio, "apagou as respostas da autoavaliação");
    }

    private async Task<bool> CadernoDoCodigoAsync(string codigo, CancellationToken ct)
    {
        var limpo = codigo.Trim().ToUpperInvariant();
        foreach (var simulado in (bool[])[false, true])
            if (limpo.Length > 0 && await db.LerAjusteAsync(Chave(simulado), ct) == limpo) return simulado;
        throw new RegraException("Este questionário está fechado. Confira o código com a equipe.", 404);
    }

    public async Task<AutoavaliacaoAbertaResponse> AbrirQuestionarioAsync(string codigo, CancellationToken ct) => new(await CadernoDoCodigoAsync(codigo, ct));

    public async Task AutoavaliarAsync(string codigo, AutoavaliarRequest r, CancellationToken ct)
    {
        limite.Usar($"autoavaliar:{quem.Origem}", 200, TimeSpan.FromHours(1));
        var simulado = await CadernoDoCodigoAsync(codigo, ct);
        var a = new Autoavaliacao
        {
            Rendimento = Regras.Escolha(r.Rendimento, "rendimento", "Rendimento"), BoasPraticas = Regras.Escolha(r.BoasPraticas, "boasPraticas", "Boas práticas"),
            Registro = Regras.Escolha(r.Registro, "registro", "Registro"), Aprendi = Regras.Opcional(r.Aprendi, "aprendi", "O que aprendi", 500),
            Falta = Regras.Opcional(r.Falta, "falta", "O que ainda é difícil", 500), Simulado = simulado,
        };
        if (await db.Autoavaliacoes.CountAsync(x => x.Simulado == simulado, ct) >= await EstudantesAsync(simulado, ct))
            throw new RegraException("Já chegaram as respostas de todos os estudantes. Fale com a equipe se faltou a sua.", 409);
        db.Autoavaliacoes.Add(a);
    }
}
