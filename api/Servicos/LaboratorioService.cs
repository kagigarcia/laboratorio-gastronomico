using Microsoft.EntityFrameworkCore;
using RedeSolidaria.Contratos;
using RedeSolidaria.Dados;
using RedeSolidaria.Dominio;

namespace RedeSolidaria.Servicos;

public interface ILaboratorioService
{
    Task<LaboratorioResponse> TudoAsync(CancellationToken ct);
    Task<IReadOnlyList<EnsaioResponse>> EnsaiosDoPeriodoAsync(DateOnly de, DateOnly ate, CancellationToken ct);
    Task<CriadoResponse> SalvarEnsaioAsync(int? id, SalvarEnsaioRequest r, CancellationToken ct);
    Task ExcluirEnsaioAsync(int id, CancellationToken ct);
    Task<CriadoResponse> CriarPrototipoAsync(int? ensaioId, CancellationToken ct);
    Task<CriadoResponse> SalvarPrototipoAsync(int id, SalvarPrototipoRequest r, CancellationToken ct);
}

/// <summary>Fichas de ensaio e protótipos.</summary>
public sealed class LaboratorioService(Banco db, Contexto quem, Relogio relogio) : ILaboratorioService
{
    private IQueryable<Ensaio> Ensaios => db.Ensaios.Include(e => e.Ingredientes).ThenInclude(i => i.Lote).Include(e => e.Prototipo);

    public async Task<LaboratorioResponse> TudoAsync(CancellationToken ct)
    {
        var ensaios = await Ensaios.AsNoTracking().Where(e => e.Simulado == quem.Simulado).OrderByDescending(e => e.Data).ThenByDescending(e => e.Id).ToListAsync(ct);
        var lotes = await db.Lotes.AsNoTracking().Include(l => l.Usos).Where(l => l.Simulado == quem.Simulado && l.Situacao == SituacaoLote.EmEnsaio).OrderBy(l => l.Id).ToListAsync(ct);
        return new([.. ensaios.Select(Ver)],
            [.. ensaios.Where(e => e.Prototipo is not null).OrderBy(e => e.Prototipo!.Id).Select(e => Ver(e.Prototipo!, e))],
            [.. lotes.Where(l => l.SaldoG > 0).Select(l => new LoteCozinhaResponse(l.Id, l.Codigo, l.Alimento, l.SaldoG))]);
    }

    public async Task<IReadOnlyList<EnsaioResponse>> EnsaiosDoPeriodoAsync(DateOnly de, DateOnly ate, CancellationToken ct) =>
        [.. (await Ensaios.AsNoTracking().Where(e => e.Simulado == quem.Simulado && e.Data >= de && e.Data <= ate).OrderBy(e => e.Data).ToListAsync(ct)).Select(Ver)];

    private static EnsaioResponse Ver(Ensaio e)
    {
        var liquido = e.Ingredientes.Sum(i => i.LiquidoG);
        return new(e.Id, e.Codigo, e.Nome, e.Familia, e.Data, e.Processo,
            [.. e.Ingredientes.OrderBy(i => i.Id).Select(i => new IngredienteResponse(i.LoteId, i.Lote?.Codigo, i.Nome, i.BrutoG, i.LiquidoG, i.ProntoG,
                (double)i.BrutoG / i.LiquidoG, i.ProntoG is { } p ? (double)p / i.LiquidoG : null))],
            e.Ingredientes.Sum(i => i.BrutoG), liquido, e.PesoFinalG, e.PesoFinalG is { } f && liquido > 0 ? (double)f / liquido : null,
            e.Ph, e.Umidade, e.AtividadeAgua, Regras.AvaliarSeguranca(e.Familia, e.Ph, e.Umidade, e.AtividadeAgua), e.Sensorial, e.Ajustes, e.Alergenicos,
            e.Fotos, e.Responsavel, e.Resultado, e.Prototipo?.Id, e.Prototipo?.Codigo, e.Licao, e.LicaoNoLivro);
    }

    private static PrototipoResponse Ver(Prototipo p, Ensaio e) => new(p.Id, p.Codigo, p.Nome, e.Id, e.Familia, p.Porcoes, p.ModoPreparo, p.PontosControle,
        p.Alergenicos, p.Armazenamento, p.CustoCentavos, p.Procedimento, p.Limitacoes, p.Embalagem, p.Uso, p.Validacao, p.Responsavel, p.Publicado, p.FichaCompleta);

    private Task<Ensaio> EnsaioAsync(int? id, CancellationToken ct) => Ensaios.Where(e => e.Id == id && e.Simulado == quem.Simulado).AcharAsync("Ensaio não encontrado.", ct);

    public async Task<CriadoResponse> SalvarEnsaioAsync(int? id, SalvarEnsaioRequest r, CancellationToken ct)
    {
        var atual = id is null ? null : await EnsaioAsync(id, ct);
        var simulado = quem.Simulado;
        var ingredientes = await LerIngredientesAsync(r.Ingredientes ?? [], atual, simulado, ct);
        var familia = Regras.Escolha(r.Familia, "familia", "Tipo de preparo");
        var e = atual ?? new Ensaio { Nome = "", Processo = "", Responsavel = "", Simulado = simulado };
        e.Nome = Regras.Texto(r.Nome, "nome", "Nome da preparação", 120);
        e.Familia = familia;
        e.Data = relogio.AteHoje(r.Data, "data", "Data");
        e.Processo = Regras.Texto(r.Processo, "processo", "Processo", 5000);
        e.PesoFinalG = r.PesoFinalG is null ? null : Regras.Peso(r.PesoFinalG, "pesoFinalG", "Peso final");
        e.Ph = Regras.Medida(r.Ph, "ph", "pH", 14);
        e.Umidade = Regras.Medida(r.Umidade, "umidade", "Umidade", 100);
        e.AtividadeAgua = Regras.Medida(r.AtividadeAgua, "atividadeAgua", "Atividade de água", 1);
        e.Sensorial = Regras.Opcional(r.Sensorial, "sensorial", "Observações sensoriais", 2000);
        e.Ajustes = Regras.Opcional(r.Ajustes, "ajustes", "Ajustes", 2000);
        e.Alergenicos = Regras.Opcional(r.Alergenicos, "alergenicos", "Alergênicos", 300);
        e.Fotos = Regras.Opcional(r.Fotos, "fotos", "Fotos", 500);
        e.Responsavel = Regras.Texto(r.Responsavel, "responsavel", "Responsável", 120);
        e.Resultado = Regras.Escolha(r.Resultado, "resultado", "Resultado");
        e.Licao = Regras.Opcional(r.Licao, "licao", "O que não deu certo e por quê", 2000);
        e.LicaoNoLivro = r.LicaoNoLivro && e.Licao is not null;
        if (e.Prototipo is { } p)
        {
            if (e.Resultado == ResultadoEnsaio.Descartado) throw new RegraException("Este ensaio originou um protótipo e não pode ser marcado como descartado.", campo: "resultado");
            if (p.Uso == UsoPrototipo.PodeAvancar) Regras.ExigirSeguranca(e.Familia, Regras.AvaliarSeguranca(e.Familia, e.Ph, e.Umidade, e.AtividadeAgua));
        }
        db.Ingredientes.RemoveRange(e.Ingredientes);
        e.Ingredientes = ingredientes;
        if (atual is null) db.Ensaios.Add(e);
        await db.SaveChangesAsync(ct);
        db.Auditar(quem, relogio, "salvou ficha de ensaio", e.Codigo);
        return new(e.Id, e.Codigo);
    }

    private async Task<List<Ingrediente>> LerIngredientesAsync(IReadOnlyList<IngredienteRequest> lista, Ensaio? atual, bool simulado, CancellationToken ct)
    {
        if (lista.Count is 0 or > 40 || lista.Any(i => i is null)) throw new RegraException("Informe os ingredientes do ensaio.", campo: "ingredientes");
        var ids = lista.Select(i => i.LoteId).OfType<int>().Distinct().ToList();
        var lotes = await db.Lotes.Include(l => l.Usos).Where(l => ids.Contains(l.Id)).ToDictionaryAsync(l => l.Id, ct);
        var antigos = atual?.Ingredientes.Select(i => i.LoteId).ToHashSet() ?? [];
        List<Ingrediente> saida = [];
        foreach (var (n, i) in lista.Index())
        {
            var campo = $"ingredientes.{n}";
            var nome = Regras.Texto(i.Nome, $"{campo}.nome", $"Ingrediente {n + 1}", 80);
            var bruto = Regras.Peso(i.BrutoG, $"{campo}.brutoG", $"{nome}, peso bruto");
            var liquido = Regras.Peso(i.LiquidoG, $"{campo}.liquidoG", $"{nome}, peso líquido");
            if (liquido > bruto) throw new RegraException($"{nome}: o peso líquido não pode ser maior que o bruto.", campo: $"{campo}.liquidoG");
            if (i.LoteId is { } loteId)
            {
                if (!lotes.TryGetValue(loteId, out var l) || l.Simulado != simulado) throw new RegraException("Lote não encontrado neste caderno.", 404);
                if (l.Destino != Destino.Pedagogico || (l.Situacao != SituacaoLote.EmEnsaio && !antigos.Contains(l.Id)))
                    throw new RegraException($"{l.Codigo} não está liberado para uso na cozinha.", campo: $"{campo}.loteId");
            }
            saida.Add(new Ingrediente { Nome = nome, LoteId = i.LoteId, BrutoG = bruto, LiquidoG = liquido,
                ProntoG = i.ProntoG is null ? null : Regras.Peso(i.ProntoG, $"{campo}.prontoG", $"{nome}, peso pronto") });
        }
        foreach (var uso in saida.Where(i => i.LoteId is not null).GroupBy(i => i.LoteId!.Value))
        {
            var l = lotes[uso.Key];
            var saldo = l.AprovadoG!.Value - l.Usos.Where(u => u.EnsaioId != atual?.Id).Sum(u => u.BrutoG);
            if (uso.Sum(u => u.BrutoG) > saldo) throw new RegraException($"{l.Codigo} só tem {Regras.Kg(saldo)} disponíveis. O mesmo peso não pode ser usado duas vezes.", campo: "ingredientes");
        }
        return saida;
    }

    public async Task ExcluirEnsaioAsync(int id, CancellationToken ct)
    {
        var e = await EnsaioAsync(id, ct);
        if (e.Prototipo is not null) throw new RegraException("Este ensaio originou um protótipo e não pode ser excluído.", 409);
        db.Ensaios.Remove(e);
        await db.ApagarAnexosAsync(TipoAnexo.Ensaio, e.Id, ct);
        db.Auditar(quem, relogio, "excluiu ficha de ensaio", e.Codigo);
    }

    public async Task<CriadoResponse> CriarPrototipoAsync(int? ensaioId, CancellationToken ct)
    {
        var e = await EnsaioAsync(ensaioId, ct);
        if (e.Resultado != ResultadoEnsaio.Promissor) throw new RegraException("Só ensaios marcados como promissores viram protótipo.");
        if (e.Prototipo is not null) throw new RegraException("Este ensaio já originou um protótipo.", 409);
        var p = new Prototipo { Ensaio = e, Nome = e.Nome, Alergenicos = e.Alergenicos, Responsavel = e.Responsavel, CriadoEm = relogio.Hoje };
        db.Prototipos.Add(p);
        await db.SaveChangesAsync(ct);
        db.Auditar(quem, relogio, "criou protótipo", p.Codigo);
        return new(p.Id, p.Codigo);
    }

    public async Task<CriadoResponse> SalvarPrototipoAsync(int id, SalvarPrototipoRequest r, CancellationToken ct)
    {
        var p = await db.Prototipos.Include(x => x.Ensaio).Where(x => x.Id == id && x.Ensaio!.Simulado == quem.Simulado).AcharAsync("Protótipo não encontrado.", ct);
        var e = p.Ensaio!;
        p.Nome = Regras.Texto(r.Nome, "nome", "Nome", 120);
        p.Porcoes = Regras.Inteiro(r.Porcoes, "porcoes", "Porções");
        p.ModoPreparo = Regras.Opcional(r.ModoPreparo, "modoPreparo", "Modo de preparo", 5000);
        p.PontosControle = Regras.Opcional(r.PontosControle, "pontosControle", "Pontos de controle", 3000);
        p.Alergenicos = Regras.Opcional(r.Alergenicos, "alergenicos", "Alergênicos", 300);
        p.Armazenamento = Regras.Opcional(r.Armazenamento, "armazenamento", "Armazenamento e validade", 500);
        p.CustoCentavos = r.CustoCentavos is < 0 or > 1_000_000 ? throw new RegraException("Custo técnico: confira o valor.", campo: "custoCentavos") : r.CustoCentavos;
        p.Procedimento = Regras.Opcional(r.Procedimento, "procedimento", "Procedimento", 5000);
        p.Limitacoes = Regras.Opcional(r.Limitacoes, "limitacoes", "Limitações", 2000);
        p.Embalagem = Regras.Opcional(r.Embalagem, "embalagem", "Embalagem demonstrativa", 1000);
        p.Validacao = Regras.Opcional(r.Validacao, "validacao", "Validação técnica", 500);
        p.Responsavel = Regras.Opcional(r.Responsavel, "responsavel", "Responsável", 120);
        p.Uso = Regras.Escolha<UsoPrototipo>(r.Uso, "uso", "Conclusão");
        p.Publicado = r.Publicado;
        if (p.Uso == UsoPrototipo.PodeAvancar)
        {
            Regras.ExigirSeguranca(e.Familia, Regras.AvaliarSeguranca(e.Familia, e.Ph, e.Umidade, e.AtividadeAgua));
            if (p.Validacao is null) throw new RegraException("Para marcar que pode avançar, informe a evidência da validação técnica.", campo: "validacao");
        }
        if (p.Armazenamento is not null && p.Validacao is null)
            throw new RegraException("Armazenamento e validade só entram na ficha quando houver validação técnica.", campo: "armazenamento");
        if (p.Publicado && !p.FichaCompleta) throw new RegraException("Para publicar a ficha, preencha modo de preparo, pontos de controle e alergênicos.", campo: "publicado");
        db.Auditar(quem, relogio, "salvou protótipo", p.Codigo);
        return new(p.Id, p.Codigo);
    }
}
