using Microsoft.EntityFrameworkCore;
using RedeSolidaria.Contratos;
using RedeSolidaria.Dados;
using RedeSolidaria.Dominio;

namespace RedeSolidaria.Servicos;

public interface IEncerramentoService
{
    Task<CustosResponse> CustosAsync(CancellationToken ct);
    Task<int> SalvarCustoAsync(int? id, SalvarCustoRequest r, CancellationToken ct);
    Task ExcluirCustoAsync(int id, CancellationToken ct);
    Task<IReadOnlyList<RiscoResponse>> RiscosAsync(CancellationToken ct);
    Task CriarMatrizAsync(CancellationToken ct);
    Task<int> SalvarRiscoAsync(int? id, SalvarRiscoRequest r, CancellationToken ct);
    Task ExcluirRiscoAsync(int id, CancellationToken ct);
    Task<RelatorioFinalResponse> RelatorioFinalAsync(CancellationToken ct);
    Task SalvarTextosAsync(TextosFinais r, CancellationToken ct);
}

/// <summary>Custos, riscos e o relatório técnico final, com o que outra escola precisa saber para repetir o projeto.</summary>
public sealed class EncerramentoService(Banco db, Contexto quem, Relogio relogio, IIndicadoresService indicadores, ILaboratorioService laboratorio, IAvaliacaoService avaliacao, ISaborService sabor, IAuditoriaService auditoria)
    : IEncerramentoService
{
    private const int CustoMaximo = 100_000_000; // R$ 1 milhão: acima disso, quase sempre é vírgula esquecida.

    // ---------- Custos ----------

    public async Task<CustosResponse> CustosAsync(CancellationToken ct)
    {
        var l = await db.Custos.AsNoTracking().Where(c => c.Simulado == quem.Simulado).OrderByDescending(c => c.Data).ThenByDescending(c => c.Id).ToListAsync(ct);
        var anexos = await db.Anexos.Where(a => a.Tipo == TipoAnexo.Custo).GroupBy(a => a.Alvo).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.N, ct);
        return new([.. l.Select(c => new CustoResponse(c.Id, c.Data, c.Categoria, c.Descricao, c.ValorCentavos, c.Origem, anexos.GetValueOrDefault(c.Id.ToString(System.Globalization.CultureInfo.InvariantCulture))))], Resumir(l));
    }

    private static ResumoCustosResponse Resumir(List<Custo> l)
    {
        long Soma(IEnumerable<Custo> x) => x.Sum(c => (long)c.ValorCentavos);
        var total = Soma(l);
        var equipamento = Soma(l.Where(c => c.Categoria == CategoriaCusto.Equipamento));
        var meses = l.Count == 0 ? 0 : (l.Max(c => c.Data).Year - l.Min(c => c.Data).Year) * 12 + l.Max(c => c.Data).Month - l.Min(c => c.Data).Month + 1;
        return new(total, equipamento, meses, meses == 0 ? null : (total - equipamento) / meses,
            [.. l.GroupBy(c => c.Categoria).Select(g => new CustoCategoriaResponse(g.Key, Soma(g))).OrderByDescending(c => c.ValorCentavos).ThenBy(c => c.Categoria)],
            [.. l.GroupBy(c => c.Origem).Select(g => new CustoOrigemResponse(g.Key, Soma(g))).OrderByDescending(c => c.ValorCentavos).ThenBy(c => c.Origem)]);
    }

    public async Task<int> SalvarCustoAsync(int? id, SalvarCustoRequest r, CancellationToken ct)
    {
        var descricao = Regras.Texto(r.Descricao, "descricao", "O que foi");
        var c = id is null ? new Custo { Descricao = descricao, Simulado = quem.Simulado } : await db.Custos.Where(x => x.Id == id && x.Simulado == quem.Simulado).AcharAsync("Custo não encontrado.", ct);
        c.Descricao = descricao;
        c.Data = relogio.AteHoje(r.Data, "data", "Data");
        c.Categoria = Regras.Escolha(r.Categoria, "categoria", "Tipo de gasto");
        c.Origem = Regras.Escolha(r.Origem, "origem", "Quem pagou");
        c.ValorCentavos = r.ValorCentavos is > 0 and <= CustoMaximo ? r.ValorCentavos.Value : throw new RegraException("Valor: informe quanto custou, em reais.", campo: "valorCentavos");
        if (id is null) db.Custos.Add(c);
        await db.SaveChangesAsync(ct);
        db.Auditar(quem, relogio, "salvou custo", $"custo {c.Id}");
        return c.Id;
    }

    public async Task ExcluirCustoAsync(int id, CancellationToken ct)
    {
        var c = await db.Custos.Where(x => x.Id == id && x.Simulado == quem.Simulado).AcharAsync("Custo não encontrado.", ct);
        db.Custos.Remove(c);
        await db.ApagarAnexosAsync(TipoAnexo.Custo, id, ct);
        db.Auditar(quem, relogio, "excluiu custo", $"custo {c.Id}");
    }

    // ---------- Riscos ----------

    public async Task<IReadOnlyList<RiscoResponse>> RiscosAsync(CancellationToken ct) =>
        [.. (await db.Riscos.AsNoTracking().ToListAsync(ct)).OrderBy(r => r.Situacao == SituacaoRisco.Superado).ThenByDescending(r => ((int)r.Probabilidade + 1) * ((int)r.Impacto + 1)).ThenBy(r => r.Id)
            .Select(r => new RiscoResponse(r.Id, r.Descricao, r.Probabilidade, r.Impacto, r.Resposta, r.Situacao, r.OQueFoiFeito))];

    public async Task CriarMatrizAsync(CancellationToken ct)
    {
        if (await db.Riscos.AnyAsync(ct)) throw new RegraException("A matriz já tem riscos.", 409);
        db.Riscos.AddRange(MatrizDeRiscos.Inicial());
        db.Auditar(quem, relogio, "criou a matriz de riscos a partir da proposta");
    }

    public async Task<int> SalvarRiscoAsync(int? id, SalvarRiscoRequest r, CancellationToken ct)
    {
        var descricao = Regras.Texto(r.Descricao, "descricao", "O que pode dar errado", 300);
        var resposta = Regras.Texto(r.Resposta, "resposta", "O que fazer", 1000);
        var x = id is null ? new Risco { Descricao = descricao, Resposta = resposta } : await db.Riscos.Where(y => y.Id == id).AcharAsync("Risco não encontrado.", ct);
        (x.Descricao, x.Resposta) = (descricao, resposta);
        x.Probabilidade = Regras.Escolha(r.Probabilidade, "probabilidade", "Chance de acontecer");
        x.Impacto = Regras.Escolha(r.Impacto, "impacto", "Tamanho do problema");
        x.Situacao = Regras.Escolha(r.Situacao, "situacao", "Situação");
        x.OQueFoiFeito = Regras.Opcional(r.OQueFoiFeito, "oQueFoiFeito", "O que foi feito", 1000);
        if (x.Situacao == SituacaoRisco.Aconteceu && x.OQueFoiFeito is null) throw new RegraException("Conte o que a equipe fez quando aconteceu.", campo: "oQueFoiFeito");
        if (id is null) db.Riscos.Add(x);
        await db.SaveChangesAsync(ct);
        db.Auditar(quem, relogio, "salvou risco", $"risco {x.Id}");
        return x.Id;
    }

    public async Task ExcluirRiscoAsync(int id, CancellationToken ct)
    {
        var x = await db.Riscos.Where(y => y.Id == id).AcharAsync("Risco não encontrado.", ct);
        db.Riscos.Remove(x);
        db.Auditar(quem, relogio, "excluiu risco", $"risco {x.Id}");
    }

    // ---------- Relatório final ----------

    private static string Chave(bool simulado, string campo) => $"final.{(simulado ? "teste" : "oficial")}.{campo}";

    public async Task<RelatorioFinalResponse> RelatorioFinalAsync(CancellationToken ct)
    {
        async Task<string?> Ler(string campo) => await db.LerAjusteAsync(Chave(quem.Simulado, campo), ct) is { Length: > 0 } t ? t : null;
        var textos = new TextosFinais { Resumo = await Ler("resumo"), Aprendizados = await Ler("aprendizados"), Falhas = await Ler("falhas"), Replicacao = await Ler("replicacao"), Proximos = await Ler("proximos") };
        var c = await indicadores.CalcularAsync(quem.Simulado, ct);
        var lab = await laboratorio.TudoAsync(ct);
        var notas = await db.Estudantes.AsNoTracking().Where(e => e.Simulado == quem.Simulado && e.NotaAntes != null && e.NotaDepois != null).ToListAsync(ct);
        // Nota dada em aula serve para a turma ajustar a receita. Só a prova com convidados, aprovada pelo comitê de ética, sai como resultado.
        var provas = (await sabor.ListarAsync(ct)).Reverse().Select(p => p with { Comentarios = [], Medias = p.Tipo == TipoProva.Convidados ? p.Medias : null, Notas = [] });
        return new(textos, quem.Simulado, relogio.Hoje, c.Indicadores, c.Massa, await indicadores.EntregasAsync(ct), [.. lab.Ensaios.Reverse()], lab.Prototipos, [.. provas],
            await avaliacao.PeriodoAsync(DateOnly.MinValue, DateOnly.MaxValue, ct), GestaoService.Aprendizagem(notas),
            // O que cada estudante escreveu fica na tela da equipe. No relatório saem só as contagens.
            notas.Count >= Anonimato.Minimo ? notas.Count(e => e.NotaDepois <= e.NotaAntes) : null, await sabor.AutoavaliacaoAsync(ct) with { Aprendi = [], Falta = [] }, (await CustosAsync(ct)).Resumo, await RiscosAsync(ct), await auditoria.UltimoAsync(ct));
    }

    public async Task SalvarTextosAsync(TextosFinais r, CancellationToken ct)
    {
        foreach (var (campo, rotulo, valor) in new[]
        {
            ("resumo", "Resumo", r.Resumo), ("aprendizados", "O que aprendemos", r.Aprendizados), ("falhas", "O que não funcionou", r.Falhas),
            ("replicacao", "Como repetir em outra escola", r.Replicacao), ("proximos", "Próximos passos", r.Proximos),
        })
            await db.GravarAjusteAsync(Chave(quem.Simulado, campo), Regras.Opcional(valor, campo, rotulo, 5000) ?? "", ct);
        db.Auditar(quem, relogio, "salvou os textos do relatório final");
    }
}
