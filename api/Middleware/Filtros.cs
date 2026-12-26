using RedeSolidaria.Dados;
using RedeSolidaria.Dominio;
using RedeSolidaria.Servicos;

namespace RedeSolidaria.Middleware;

/// <summary>
/// Cada gravação roda inteira em uma transação que já começa com a trava de escrita do SQLite.
/// Assim, dois pedidos simultâneos nunca reservam o mesmo lote nem contam o mesmo peso.
/// O histórico entra na mesma transação: ou ficam os dados e o registro, ou nenhum dos dois.
/// As rotas marcadas com <see cref="TransacaoPropria"/> ficam de fora: conferir uma senha demora de propósito e pararia o sistema inteiro.
/// </summary>
internal sealed class GravacaoFilter(Banco db, Contexto quem, Relogio relogio) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext c, EndpointFilterDelegate proximo)
    {
        if (HttpMethods.IsGet(c.HttpContext.Request.Method)) return await proximo(c);
        var ct = c.HttpContext.RequestAborted;
        await using var t = c.HttpContext.GetEndpoint()?.Metadata.GetMetadata<TransacaoPropria>() is null ? await db.Database.BeginTransactionAsync(ct) : null;
        try
        {
            var resposta = await proximo(c);
            if (t is null) return resposta;
            await db.GravarTrilhaAsync(quem, relogio, ct);
            await t.CommitAsync(ct);
            await t.DisposeAsync();
            if (db.ApagouDados || HttpMethods.IsDelete(c.HttpContext.Request.Method)) await db.EsvaziarAuxiliarAsync(ct);
            return resposta;
        }
        catch (RegraException e) when (e.Tentativa is not null)
        {
            // O pedido é desfeito, mas a tentativa fica no histórico.
            if (t is not null)
            {
                await t.RollbackAsync(ct);
                await t.DisposeAsync();
            }
            db.ChangeTracker.Clear();
            db.Esquecer();
            await db.AuditarAgoraAsync(quem, relogio, e.Tentativa, e.TentativaAlvo, ct);
            throw;
        }
    }
}

/// <summary>Marca uma rota que abre a própria transação, curta, só na hora de gravar.</summary>
internal sealed record TransacaoPropria;

/// <summary>Lê o caderno escolhido pela equipe. Sem escolha, usa o de teste enquanto a operação real não começou.</summary>
internal sealed class CadernoFilter(Banco db, Contexto quem) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext c, EndpointFilterDelegate proximo)
    {
        quem.Simulado = c.HttpContext.Request.Query["caderno"].ToString() switch
        {
            "teste" => true,
            "oficial" => false,
            _ => await db.ModoAsync(c.HttpContext.RequestAborted) == Modo.Demonstracao,
        };
        return await proximo(c);
    }
}
