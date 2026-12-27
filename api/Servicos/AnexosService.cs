using Microsoft.EntityFrameworkCore;
using RedeSolidaria.Contratos;
using RedeSolidaria.Dados;
using RedeSolidaria.Dominio;

namespace RedeSolidaria.Servicos;

public interface IAnexosService
{
    Task<IReadOnlyList<AnexoResponse>> ListarAsync(TipoAnexo tipo, string alvo, CancellationToken ct);
    Task<AnexoResponse> GuardarAsync(TipoAnexo tipo, string alvo, string? nome, Stream arquivo, CancellationToken ct);
    Task<AnexoArquivo> AbrirAsync(int id, CancellationToken ct);
    Task ExcluirAsync(int id, CancellationToken ct);
}

/// <summary>
/// Fotos e documentos, guardados dentro do banco: entram na cópia de segurança e somem junto com o registro.
/// Termos de parceiros só abrem para a coordenação.
/// </summary>
public sealed class AnexosService(Banco db, Contexto quem, Relogio relogio, LimiteTentativas limite, Ambiente ambiente) : IAnexosService
{
    public const int TamanhoMaximo = 10_000_000;
    private const int PorRegistro = 20;
    /// <summary>A demonstração pode estar aberta por um link de teste, no computador de alguém: não pode encher o disco.</summary>
    public const long NaDemonstracao = 200_000_000;

    public async Task<IReadOnlyList<AnexoResponse>> ListarAsync(TipoAnexo tipo, string alvo, CancellationToken ct)
    {
        await ConferirAsync(tipo, alvo, ct);
        return await db.Anexos.AsNoTracking().Where(a => a.Tipo == tipo && a.Alvo == alvo).OrderBy(a => a.Id)
            .Select(a => new AnexoResponse(a.Id, a.Nome, a.Formato != Regras.Pdf, a.Tamanho, a.EnviadoEm, a.EnviadoPor!.Nome, quem.Coordenacao || a.EnviadoPorId == quem.UsuarioId)).ToListAsync(ct);
    }

    public async Task<AnexoResponse> GuardarAsync(TipoAnexo tipo, string alvo, string? nome, Stream arquivo, CancellationToken ct)
    {
        await ConferirAsync(tipo, alvo, ct);
        ConferirLiberacao(tipo, alvo);
        if (await db.Anexos.CountAsync(a => a.Tipo == tipo && a.Alvo == alvo, ct) >= PorRegistro)
            throw new RegraException($"Este registro já tem {PorRegistro} arquivos. Exclua um para incluir outro.", 409, "arquivo");
        if (ambiente.Demo && await db.Anexos.SumAsync(a => (long)a.Tamanho, ct) >= NaDemonstracao)
            throw new RegraException("A demonstração chegou ao limite de arquivos. Exclua algum para incluir outro.", 409, "arquivo");
        using var memoria = new MemoryStream();
        await arquivo.CopyToAsync(memoria, ct);
        if (memoria.Length > TamanhoMaximo) throw new RegraException("O arquivo é grande demais. O limite é 10 MB.", 413, "arquivo");
        var bytes = memoria.ToArray();
        var (formato, extensao) = Regras.FormatoDoArquivo(bytes) ?? throw new RegraException("Use uma foto (JPG, PNG ou WebP) ou um PDF.", 415, "arquivo");
        if (formato == Regras.Pdf && tipo is TipoAnexo.Integrante or TipoAnexo.Marca or TipoAnexo.Parada) throw new RegraException("Aqui só vale imagem: JPG, PNG ou WebP.", 415, "arquivo");
        if (formato != Regras.Pdf) bytes = Imagens.Limpar(bytes, formato);
        var a = new Anexo
        {
            Tipo = tipo, Alvo = alvo, Nome = Regras.NomeDeArquivo(nome, extensao), Formato = formato, Tamanho = bytes.Length, Conteudo = bytes, EnviadoEm = relogio.Agora, EnviadoPorId = quem.UsuarioId,
        };
        db.Anexos.Add(a);
        // O nome do arquivo pode ter o nome de uma pessoa; o histórico guarda só o registro.
        db.Auditar(quem, relogio, "anexou arquivo", Rotulo(tipo, alvo));
        await db.SaveChangesAsync(ct);
        return new(a.Id, a.Nome, formato != Regras.Pdf, a.Tamanho, a.EnviadoEm, null, true);
    }

    public async Task<AnexoArquivo> AbrirAsync(int id, CancellationToken ct)
    {
        var a = await db.Anexos.AsNoTracking().Where(x => x.Id == id).AcharAsync("Arquivo não encontrado.", ct);
        await ConferirAsync(a.Tipo, a.Alvo, ct);
        if (a.Tipo is TipoAnexo.Ofertante or TipoAnexo.Receptor) await db.AuditarAgoraAsync(quem, relogio, "abriu termo de parceiro", Rotulo(a.Tipo, a.Alvo), ct);
        // Lotes e oficinas guardam termos assinados e listas de presença. A tela abre as fotos sozinha, então cada arquivo conta uma vez por hora para cada pessoa.
        else if (a.Tipo is TipoAnexo.Lote or TipoAnexo.Oficina && limite.Contar($"viu:{quem.UsuarioId}:{a.Id}", TimeSpan.FromHours(1)) == 1) await db.AuditarAgoraAsync(quem, relogio, "abriu arquivo", Rotulo(a.Tipo, a.Alvo), ct);
        return new(a.Nome, a.Formato, a.Conteudo);
    }

    public async Task ExcluirAsync(int id, CancellationToken ct)
    {
        var a = await db.Anexos.AsNoTracking().Where(x => x.Id == id).Select(x => new { x.Tipo, x.Alvo, x.EnviadoPorId }).AcharAsync("Arquivo não encontrado.", ct);
        await ConferirAsync(a.Tipo, a.Alvo, ct);
        ConferirLiberacao(a.Tipo, a.Alvo);
        if (!quem.Coordenacao && a.EnviadoPorId != quem.UsuarioId) throw new RegraException("Só a coordenação ou quem enviou pode excluir este arquivo.", 403);
        if (a.Tipo == TipoAnexo.Entrega && await db.Entregas.AnyAsync(e => e.Id == a.Alvo && e.Situacao == SituacaoEntrega.Concluida && e.Evidencia == null, ct)
            && await db.Anexos.CountAsync(x => x.Tipo == a.Tipo && x.Alvo == a.Alvo, ct) == 1)
            throw new RegraException("Este arquivo é a única evidência de uma entrega concluída. Anexe outro ou escreva a evidência antes de excluir.", 409);
        await db.Anexos.Where(x => x.Id == id).ExecuteDeleteAsync(ct);
        db.Auditar(quem, relogio, "excluiu arquivo", Rotulo(a.Tipo, a.Alvo));
    }

    private void ConferirAcesso(TipoAnexo tipo)
    {
        if (tipo is TipoAnexo.Ofertante or TipoAnexo.Receptor && !quem.Coordenacao) throw new RegraException("Só a coordenação vê os termos dos parceiros.", 403);
        if (tipo is TipoAnexo.Integrante or TipoAnexo.Marca && !quem.Coordenacao) throw new RegraException("Só a coordenação cuida das fotos da equipe e das marcas.", 403);
        if (tipo == TipoAnexo.Pendencia && !quem.Coordenacao) throw new RegraException("Só a coordenação vê os documentos das pendências.", 403);
    }

    private void ConferirLiberacao(TipoAnexo tipo, string alvo)
    {
        if (tipo == TipoAnexo.Entrega && !quem.Coordenacao && Projeto.Entregas.Any(e => e.Id == alvo && e.Libera))
            throw new RegraException("Só a coordenação atualiza as entregas que liberam a operação real.", 403);
    }

    private async Task ConferirAsync(TipoAnexo tipo, string alvo, CancellationToken ct)
    {
        ConferirAcesso(tipo);
        // O número precisa estar escrito de um jeito só ("7", nunca "07"), para o anexo ser achado de novo.
        var id = int.TryParse(alvo, out var n) && n.ToString(System.Globalization.CultureInfo.InvariantCulture) == alvo ? n : 0;
        var existe = tipo switch
        {
            TipoAnexo.Entrega => Projeto.Entregas.Any(e => e.Id == alvo),
            TipoAnexo.Ensaio => await db.Ensaios.AnyAsync(e => e.Id == id && e.Simulado == quem.Simulado, ct),
            TipoAnexo.Lote => await db.Lotes.AnyAsync(l => l.Id == id && l.Simulado == quem.Simulado, ct),
            TipoAnexo.Oficina => await db.Oficinas.AnyAsync(o => o.Id == id && o.Simulado == quem.Simulado, ct),
            TipoAnexo.Ofertante => await db.Ofertantes.AnyAsync(o => o.Id == id && o.Simulado == quem.Simulado, ct),
            TipoAnexo.Receptor => await db.Receptores.AnyAsync(r => r.Id == id && r.Simulado == quem.Simulado, ct),
            TipoAnexo.Receita => await db.Receitas.AnyAsync(r => r.Id == id && r.Simulado == quem.Simulado, ct),
            TipoAnexo.Prototipo => await db.Prototipos.AnyAsync(p => p.Id == id && p.Ensaio!.Simulado == quem.Simulado, ct),
            TipoAnexo.Integrante => await db.Integrantes.AnyAsync(i => i.Id == id, ct),
            TipoAnexo.Marca => alvo == "projeto",
            TipoAnexo.Parada => await db.Paradas.AnyAsync(p => p.Id == id, ct),
            TipoAnexo.Custo => await db.Custos.AnyAsync(c => c.Id == id && c.Simulado == quem.Simulado, ct),
            TipoAnexo.Pendencia => await db.Pendencias.AnyAsync(p => p.Id == id, ct),
            _ => false,
        };
        if (!existe) throw new RegraException("Registro não encontrado neste caderno.", 404);
    }

    internal static string Rotulo(TipoAnexo tipo, string alvo) => tipo switch
    {
        TipoAnexo.Entrega => Projeto.Entregas.First(e => e.Id == alvo).Titulo,
        TipoAnexo.Ensaio => $"EN-{int.Parse(alvo):00}",
        TipoAnexo.Lote => $"LT-{int.Parse(alvo):000}",
        TipoAnexo.Oficina => $"oficina {alvo}",
        TipoAnexo.Ofertante => $"OF-{int.Parse(alvo):00}",
        TipoAnexo.Receita => $"receita {alvo}",
        TipoAnexo.Prototipo => $"PT-{int.Parse(alvo):00}",
        TipoAnexo.Integrante => $"integrante {alvo}",
        TipoAnexo.Marca => "marcas do site",
        TipoAnexo.Parada => $"parada {alvo} do roteiro",
        TipoAnexo.Custo => $"custo {alvo}",
        TipoAnexo.Pendencia => $"pendência {alvo}",
        _ => $"RC-{int.Parse(alvo):00}",
    };
}

public static class AnexosExtensoes
{
    /// <summary>Apaga os arquivos de um registro que está sendo excluído.</summary>
    public static Task ApagarAnexosAsync(this Banco db, TipoAnexo tipo, int alvo, CancellationToken ct)
    {
        var a = alvo.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return db.Anexos.Where(x => x.Tipo == tipo && x.Alvo == a).ExecuteDeleteAsync(ct);
    }
}
