using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using RedeSolidaria.Contratos;
using RedeSolidaria.Dados;
using RedeSolidaria.Dominio;

namespace RedeSolidaria.Servicos;

public interface IAvisoService
{
    /// <summary>O que está valendo agora.</summary>
    Task<PrivacidadeResponse> LerAsync(CancellationToken ct);
    Task SalvarAsync(ContatoRequest r, CancellationToken ct);
    /// <summary>Confere se a pessoa autorizou lendo o aviso que está valendo. Devolve a versão, para guardar com a autorização.</summary>
    Task<string> ConferirVersaoAsync(string? lida, CancellationToken ct);
    /// <summary>Guarda o aviso que vai deixar de valer e abre a versão seguinte. Precisa vir antes de a mudança ir para o banco.</summary>
    Task TrocarVersaoAsync(CancellationToken ct);
    /// <summary>Chamado quando o sistema abre: se uma atualização trouxe outro texto do site, o aviso ganha uma versão nova.</summary>
    Task AcompanharTextoDoSiteAsync(string texto, CancellationToken ct);
    Task<IReadOnlyList<AvisoAnteriorResponse>> AnterioresAsync(CancellationToken ct);
    Task ExcluirAnteriorAsync(string versao, CancellationToken ct);
}

/// <summary>O aviso de privacidade. O texto fixo está no site; aqui fica o que só a escola pode decidir e o que valia em cada data.</summary>
public sealed class AvisoService(Banco db, Contexto quem, Relogio relogio, Ambiente ambiente) : IAvisoService
{
    /// <summary>Um campo do aviso: onde fica guardado, o nome dele na tela e como sai do pedido.</summary>
    private sealed record Parte(string Chave, string Campo, string Rotulo, int Maximo, Func<ContatoRequest, string?> Ler);

    private static readonly Parte[] Partes =
    [
        new(BancoExtensoes.ChaveContato, "contato", "Contato", 200, r => r.Contato),
        new(BancoExtensoes.ChaveResponsavel, "responsavel", "Quem responde pelos dados", 200, r => r.Responsavel),
        new(BancoExtensoes.ChaveEncarregado, "encarregado", "Encarregado de dados", 200, r => r.Encarregado),
        new(BancoExtensoes.ChaveBaseLegal, "baseLegal", "Por que a lei permite", 600, r => r.BaseLegal),
        new(BancoExtensoes.ChavePrazo, "prazoDias", "Prazo", 10, r => r.PrazoDias?.ToString(CultureInfo.InvariantCulture)),
        new(BancoExtensoes.ChaveIdadeMinima, "idadeMinima", "Idade mínima", 10, r => r.IdadeMinima?.ToString(CultureInfo.InvariantCulture)),
        .. Projeto.Publicos.SelectMany(p => new Parte[]
        {
            new(BancoExtensoes.ChaveGuardaDe(p), $"guarda-{p}", "Até quando guardar", 600, r => r.Usos?.GetValueOrDefault(p)?.Guarda),
            new(BancoExtensoes.ChaveBaseDe(p), $"base-{p}", "Por que a lei permite", 600, r => r.Usos?.GetValueOrDefault(p)?.BaseLegal),
        }),
    ];

    public async Task<PrivacidadeResponse> LerAsync(CancellationToken ct)
    {
        var a = await db.Ajustes.AsNoTracking().Where(x => x.Valor != "" && (x.Chave == BancoExtensoes.ChaveContato || x.Chave.StartsWith(BancoExtensoes.PrefixoPrivacidade))).ToDictionaryAsync(x => x.Chave, x => x.Valor, ct);
        string? Ler(string chave) => a.GetValueOrDefault(chave);
        int? Numero(string chave) => int.TryParse(Ler(chave), CultureInfo.InvariantCulture, out var n) ? n : null;
        var usos = Projeto.Publicos.Select(p => (Publico: p, Uso: new UsoDosDados(Ler(BancoExtensoes.ChaveBaseDe(p)), Ler(BancoExtensoes.ChaveGuardaDe(p))))).Where(x => x.Uso.BaseLegal is not null || x.Uso.Guarda is not null);
        var decisoes = await db.Pendencias.AsNoTracking().Where(p => p.NoAviso && p.Situacao == SituacaoPendencia.Resolvida && p.Decisao != null).OrderBy(p => p.Id).Select(p => new DecisaoPublicaResponse(p.Titulo, p.Decisao!)).ToListAsync(ct);
        return new(Ler(BancoExtensoes.ChaveContato), Ler(BancoExtensoes.ChaveResponsavel), Ler(BancoExtensoes.ChaveBaseLegal), Numero(BancoExtensoes.ChavePrazo), Ler(BancoExtensoes.ChaveEncarregado), Numero(BancoExtensoes.ChaveIdadeMinima),
            usos.ToDictionary(x => x.Publico, x => x.Uso), decisoes, MaisNova(Ler(BancoExtensoes.ChaveVersaoAviso)), await db.RecebeEnviosAsync(ambiente, ct));
    }

    /// <summary>A escola decide; o sistema só publica o que ela informou. Campo vazio aparece no aviso como algo que ainda falta.</summary>
    public async Task SalvarAsync(ContatoRequest r, CancellationToken ct)
    {
        if (r.PrazoDias is < 5 or > 1825) throw new RegraException("Prazo: use de 5 dias a 5 anos (1825 dias). Antes disso, a equipe ainda pode estar lançando a chamada.", campo: "prazoDias");
        if (r.IdadeMinima is < 5 or > 18) throw new RegraException("Idade mínima: use de 5 a 18 anos. Com 18, só entra adulto.", campo: "idadeMinima");
        if (r.Usos?.Keys.Any(k => !Projeto.Publicos.Contains(k)) == true) throw new RegraException("Esta parte não existe no aviso de privacidade.");

        var atuais = await db.Ajustes.AsNoTracking().Where(x => x.Chave == BancoExtensoes.ChaveContato || x.Chave.StartsWith(BancoExtensoes.PrefixoPrivacidade)).ToDictionaryAsync(x => x.Chave, x => x.Valor, ct);
        List<(Parte Parte, string Antes, string Agora)> mudou = [];
        foreach (var p in Partes)
        {
            var (atual, agora) = (atuais.GetValueOrDefault(p.Chave, ""), Regras.Opcional(p.Ler(r), p.Campo, p.Rotulo, p.Maximo) ?? "");
            if (r.Antes is { } a)
            {
                var lido = Regras.Opcional(p.Ler(a), p.Campo, p.Rotulo, p.Maximo) ?? "";
                // Quem salvou não mexeu neste campo: vale o que outra pessoa pode ter escrito enquanto a tela estava aberta.
                if (agora == lido) continue;
                if (lido != atual && agora != atual) throw new RegraException($"{p.Rotulo}: outra pessoa mudou este campo depois que você abriu a tela. Confira o que está valendo antes de salvar de novo.", 409, p.Campo);
            }
            if (agora != atual) mudou.Add((p, atual, agora));
        }
        var contato = mudou.Where(m => m.Parte.Campo == "contato").Select(m => m.Agora).FirstOrDefault(atuais.GetValueOrDefault(BancoExtensoes.ChaveContato, ""));
        if (contato.Length < 8) throw new RegraException(contato.Length == 0 ? "Contato: preencha este campo." : "Contato: escreva um telefone com DDD, um e-mail ou o setor e onde ele fica.", campo: "contato");
        if (mudou.Count == 0) return;

        await TrocarVersaoAsync(ct);
        foreach (var (p, _, agora) in mudou) await db.GravarAjusteAsync(p.Chave, agora, ct);
        // Os textos ficam nas versões anteriores. No histórico, que não se apaga, só os números.
        var numeros = mudou.Where(m => m.Parte.Campo is "prazoDias" or "idadeMinima").Select(m => $"{(m.Parte.Campo == "prazoDias" ? "prazo dos contatos, em dias," : "idade mínima")} de {Ou(m.Antes)} para {Ou(m.Agora)}");
        db.Auditar(quem, relogio, "alterou os dados do aviso de privacidade", string.Join("; ", numeros) is { Length: > 0 } t ? t : null);
        static string Ou(string v) => v.Length == 0 ? "vazio" : v;
    }

    public async Task<string> ConferirVersaoAsync(string? lida, CancellationToken ct)
    {
        var atual = MaisNova(await db.LerAjusteAsync(BancoExtensoes.ChaveVersaoAviso, ct));
        return lida is null || lida == atual ? atual : throw new RegraException("O aviso de privacidade mudou agora há pouco. Leia de novo e marque outra vez.", 409, "consentimento");
    }

    public async Task TrocarVersaoAsync(CancellationToken ct) => await TrocarAsync(await LerAsync(ct), ct);

    public async Task AcompanharTextoDoSiteAsync(string texto, CancellationToken ct)
    {
        var anterior = await db.LerAjusteAsync(BancoExtensoes.ChaveTextoDoSite, ct);
        if (anterior == texto) return;
        await using var t = await db.Database.BeginTransactionAsync(ct);
        await db.GravarAjusteAsync(BancoExtensoes.ChaveTextoDoSite, texto, ct);
        // Na primeira vez não há texto antigo. Depois, quem autorizou leu a versão que valia com ele, e não com o de agora.
        if (anterior is not null)
        {
            var valia = MaisNova(await db.LerAjusteAsync(BancoExtensoes.ChaveVersaoAviso, ct), anterior);
            await TrocarAsync(await LerAsync(ct) with { Versao = valia }, ct);
            db.Auditar(quem, relogio, "publicou outro texto do aviso de privacidade, vindo de uma atualização do sistema", $"no lugar da versão {valia}");
            await db.GravarTrilhaAsync(quem, relogio, ct);
        }
        await db.SaveChangesAsync(ct);
        await t.CommitAsync(ct);
    }

    private async Task TrocarAsync(PrivacidadeResponse a, CancellationToken ct)
    {
        // Antes de o site receber envios, ninguém autorizou nada com este aviso.
        if (a.RecebeEnvios && !await db.AvisosAnteriores.AnyAsync(x => x.Versao == a.Versao, ct))
            db.AvisosAnteriores.Add(new() { Versao = a.Versao, TrocadoEm = relogio.Agora, Conteudo = JsonSerializer.Serialize(new ConteudoDoAviso(a.BaseLegal, a.PrazoDias, a.IdadeMinima, a.Usos, a.Decisoes), JsonSerializerOptions.Web) });
        await db.GravarAjusteAsync(BancoExtensoes.ChaveVersaoAviso, Seguinte(a.Versao, relogio.Hoje), ct);
    }

    public async Task<IReadOnlyList<AvisoAnteriorResponse>> AnterioresAsync(CancellationToken ct) =>
        [.. (await db.AvisosAnteriores.AsNoTracking().OrderByDescending(x => x.Id).ToListAsync(ct)).Select(x => new AvisoAnteriorResponse(x.Versao, x.TrocadoEm, JsonSerializer.Deserialize<ConteudoDoAviso>(x.Conteudo, JsonSerializerOptions.Web)!))];

    public async Task ExcluirAnteriorAsync(string versao, CancellationToken ct)
    {
        db.AvisosAnteriores.Remove(await db.AvisosAnteriores.Where(x => x.Versao == versao).AcharAsync("Versão não encontrada.", ct));
        db.Auditar(quem, relogio, "excluiu versão anterior do aviso de privacidade", versao);
    }

    /// <summary>O aviso muda com o texto do sistema ou com o que a escola escreve. Vale a data mais nova.</summary>
    private static string MaisNova(string? daEscola, string doSite = Projeto.VersaoAviso) => string.CompareOrdinal(daEscola, doSite) > 0 ? daEscola! : doSite;

    /// <summary>A versão é a data. A segunda mudança do mesmo dia vira "2027-01-15-2", para dois textos nunca terem a mesma versão.</summary>
    internal static string Seguinte(string atual, DateOnly hoje)
    {
        var dia = hoje.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (string.CompareOrdinal(dia, atual) > 0) return dia;
        return $"{atual[..10]}-{(atual.Length > 11 ? int.Parse(atual[11..], CultureInfo.InvariantCulture) : 1) + 1}";
    }
}
