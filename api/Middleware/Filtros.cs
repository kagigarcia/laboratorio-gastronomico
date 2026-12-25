using RedeSolidaria.Dados;
using RedeSolidaria.Dominio;
using RedeSolidaria.Servicos;

namespace RedeSolidaria.Middleware;

/// <summary>
/// Cada gravação roda inteira em uma transação que já começa com a trava de escrita do SQLite.
/// Assim, dois pedidos simultâneos nunca reservam o mesmo lote nem contam o mesmo peso.
/// </summary>
internal sealed class GravacaoFilter(Banco db) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext c, EndpointFilterDelegate proximo)
    {
        if (HttpMethods.IsGet(c.HttpContext.Request.Method)) return await proximo(c);
        var ct = c.HttpContext.RequestAborted;
        await using var t = await db.Database.BeginTransactionAsync(ct);
        var resposta = await proximo(c);
        await db.SaveChangesAsync(ct);
        await t.CommitAsync(ct);
        return resposta;
    }
}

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
