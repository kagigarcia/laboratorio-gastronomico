using Microsoft.EntityFrameworkCore;
using RedeSolidaria.Contratos;
using RedeSolidaria.Dados;
using RedeSolidaria.Dominio;

namespace RedeSolidaria.Servicos;

public interface IDadosPessoaisService
{
    Task<IReadOnlyList<OndeApareceResponse>> BuscarAsync(string? texto, CancellationToken ct);
}

/// <summary>
/// Quando alguém pede para ver, corrigir ou apagar os próprios dados, mostra onde eles estão, nos dois cadernos.
/// Procura nos campos de nome e contato. Textos livres, como relatórios e observações, a equipe precisa ler.
/// </summary>
public sealed class DadosPessoaisService(Banco db, Contexto quem, Relogio relogio) : IDadosPessoaisService
{
    private const int Maximo = 200;

    public async Task<IReadOnlyList<OndeApareceResponse>> BuscarAsync(string? texto, CancellationToken ct)
    {
        var t = Regras.Texto(texto, "texto", "Nome ou contato", 120);
        if (t.Length < 3) throw new RegraException("Escreva pelo menos 3 letras.", campo: "texto");
        var nome = Regras.ChaveNome(t);
        // O número pode vir do WhatsApp, com +55, ou com o zero do DDD.
        var numero = t.Any(char.IsLetter) || t.Contains('@') ? "" : Regras.ChaveContato(t).TrimStart('0');
        if (numero.Length < 8) numero = "";
        List<OndeApareceResponse> l = [];
        bool Bate(string v) => numero.Length > 0 ? string.Concat(v.Where(char.IsAsciiDigit)).Contains(numero, StringComparison.Ordinal) : Regras.ChaveNome(v).Contains(nome, StringComparison.Ordinal);
        void Ver(string onde, string registro, bool? simulado, string link, params string?[] campos)
        {
            var achados = campos.OfType<string>().Where(Bate).Distinct().ToList();
            if (achados.Count > 0) l.Add(new(onde, registro, string.Join(" · ", achados), simulado is { } s ? s ? "teste" : "oficial" : null, link));
        }

        foreach (var x in await db.Ofertas.AsNoTracking().Where(x => x.Nome != null || x.Contato != null).ToListAsync(ct)) Ver("Oferta de alimento", RedeService.Protocolo(x.Id), x.Simulado, $"/equipe/ofertas?abrir={x.Id}", x.Nome, x.Contato, x.Local);
        foreach (var x in await db.Ofertantes.AsNoTracking().ToListAsync(ct)) Ver("Quem doa", x.Codigo, x.Simulado, "/equipe/parceiros", x.Nome, x.Contato, x.Local, x.AnuenciaEvidencia);
        foreach (var x in await db.Receptores.AsNoTracking().ToListAsync(ct)) Ver("Instituição", x.Codigo, x.Simulado, "/equipe/parceiros", x.Nome, x.Contato, x.RtNome, x.RtRegistro, x.AnuenciaEvidencia);
        foreach (var o in await db.Oficinas.AsNoTracking().Include(o => o.Inscricoes).ToListAsync(ct))
            foreach (var x in o.Inscricoes) Ver("Inscrição em oficina", o.Titulo, o.Simulado, $"/equipe/formacao/{o.Id}", x.Nome, x.Contato, x.Responsavel, x.ContatoResponsavel);
        foreach (var x in await db.Estudantes.AsNoTracking().ToListAsync(ct)) Ver("Estudante", $"estudante {x.Id}", x.Simulado, "/equipe/estudantes", x.Nome, x.Autorizacao);
        foreach (var x in await db.Atividades.AsNoTracking().Include(a => a.Estudantes).ToListAsync(ct)) Ver("Atividade", $"atividade {x.Id}, supervisão", x.Estudantes.FirstOrDefault()?.Simulado, "/equipe/estudantes", x.Supervisao);
        foreach (var x in await db.Ensaios.AsNoTracking().ToListAsync(ct)) Ver("Ficha de ensaio", x.Codigo, x.Simulado, $"/equipe/ensaios/{x.Id}", x.Responsavel);
        foreach (var x in await db.Prototipos.AsNoTracking().Include(p => p.Ensaio).ToListAsync(ct)) Ver("Protótipo", x.Codigo, x.Ensaio!.Simulado, $"/equipe/prototipos/{x.Id}", x.Responsavel);
        foreach (var x in await db.Provas.AsNoTracking().Include(p => p.Prototipo!).ThenInclude(p => p.Ensaio).ToListAsync(ct)) Ver("Prova de sabor", x.Prototipo!.Codigo, x.Prototipo.Ensaio!.Simulado, $"/equipe/sabor/{x.Id}", x.LiberadoPor);
        foreach (var x in await db.Receitas.AsNoTracking().ToListAsync(ct)) Ver("Receita ou dica", x.Titulo, x.Simulado, $"/equipe/receitas/{x.Id}", x.Autor, x.Titulo);
        foreach (var x in await db.Relatorios.AsNoTracking().ToListAsync(ct)) Ver("Relatório mensal", $"relatório {x.Id}", x.Simulado, $"/equipe/relatorios/{x.Id}", x.Bolsista);
        foreach (var x in await db.Integrantes.AsNoTracking().ToListAsync(ct)) Ver("Quem faz", $"integrante {x.Id}", null, "/equipe/quem-faz", x.Nome, x.Responsavel, x.AutorizacaoOnde);
        foreach (var x in await db.Usuarios.AsNoTracking().ToListAsync(ct)) Ver("Acesso ao sistema", $"acesso {x.Id}", null, "#acessos", x.Nome, x.Email);
        foreach (var x in await db.Pendencias.AsNoTracking().ToListAsync(ct)) Ver("Pendência, quem decide", $"pendência {x.Id}", null, $"/equipe/pendencias?abrir={x.Id}", x.QuemDecide);
        Ver("Aviso de privacidade", "ajustes", null, "#aviso", await db.LerAjusteAsync(BancoExtensoes.ChaveContato, ct), await db.LerAjusteAsync(BancoExtensoes.ChaveResponsavel, ct), await db.LerAjusteAsync(BancoExtensoes.ChaveEncarregado, ct));
        foreach (var x in await db.Paradas.AsNoTracking().ToListAsync(ct)) Ver("Roteiro, crédito da foto", x.Ingrediente, null, $"/equipe/roteiro/{x.Id}", x.CreditoFoto);
        foreach (var x in (await db.Anexos.AsNoTracking().Select(a => new { a.Tipo, a.Alvo, a.Nome }).ToListAsync(ct)).Where(a => Bate(a.Nome)))
        {
            var (link, simulado) = await OndeFicaAsync(x.Tipo, x.Alvo, ct);
            Ver("Nome de arquivo", AnexosService.Rotulo(x.Tipo, x.Alvo), simulado, link, x.Nome);
        }

        // Quem procurou fica registrado; o que foi procurado, não.
        db.Auditar(quem, relogio, "procurou os dados de uma pessoa", $"{l.Count} {(l.Count == 1 ? "resultado" : "resultados")}");
        return [.. l.Take(Maximo)];
    }

    /// <summary>A tela e o caderno em que um arquivo aparece.</summary>
    private async Task<(string Link, bool? Simulado)> OndeFicaAsync(TipoAnexo tipo, string alvo, CancellationToken ct)
    {
        var id = int.TryParse(alvo, out var n) ? n : 0;
        return tipo switch
        {
            TipoAnexo.Lote => ($"/equipe/lotes/{alvo}", await db.Lotes.Where(x => x.Id == id).Select(x => (bool?)x.Simulado).FirstOrDefaultAsync(ct)),
            TipoAnexo.Oficina => ($"/equipe/formacao/{alvo}", await db.Oficinas.Where(x => x.Id == id).Select(x => (bool?)x.Simulado).FirstOrDefaultAsync(ct)),
            TipoAnexo.Ensaio => ($"/equipe/ensaios/{alvo}", await db.Ensaios.Where(x => x.Id == id).Select(x => (bool?)x.Simulado).FirstOrDefaultAsync(ct)),
            TipoAnexo.Prototipo => ($"/equipe/prototipos/{alvo}", await db.Prototipos.Where(x => x.Id == id).Select(x => (bool?)x.Ensaio!.Simulado).FirstOrDefaultAsync(ct)),
            TipoAnexo.Receita => ($"/equipe/receitas/{alvo}", await db.Receitas.Where(x => x.Id == id).Select(x => (bool?)x.Simulado).FirstOrDefaultAsync(ct)),
            TipoAnexo.Custo => ("/equipe/custos", await db.Custos.Where(x => x.Id == id).Select(x => (bool?)x.Simulado).FirstOrDefaultAsync(ct)),
            TipoAnexo.Ofertante => ("/equipe/parceiros", await db.Ofertantes.Where(x => x.Id == id).Select(x => (bool?)x.Simulado).FirstOrDefaultAsync(ct)),
            TipoAnexo.Receptor => ("/equipe/parceiros", await db.Receptores.Where(x => x.Id == id).Select(x => (bool?)x.Simulado).FirstOrDefaultAsync(ct)),
            TipoAnexo.Parada => ($"/equipe/roteiro/{alvo}", null),
            TipoAnexo.Entrega => ($"/equipe/cronograma?abrir={alvo}", null),
            TipoAnexo.Pendencia => ($"/equipe/pendencias?abrir={alvo}", null),
            _ => ("/equipe/quem-faz", null),
        };
    }
}
