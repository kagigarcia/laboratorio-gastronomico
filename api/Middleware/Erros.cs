using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RedeSolidaria.Dominio;

namespace RedeSolidaria.Middleware;

/// <summary>Transforma as regras do projeto em mensagens claras (Problem Details) e esconde detalhes de erros internos.</summary>
internal sealed class ErrosHandler(ILogger<ErrosHandler> log) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception erro, CancellationToken ct)
    {
        if (erro is OperationCanceledException && http.RequestAborted.IsCancellationRequested) return true;
        var (status, texto, campo) = erro switch
        {
            RegraException r => (r.Status, r.Message, r.Campo),
            BadHttpRequestException { StatusCode: StatusCodes.Status413PayloadTooLarge } => (StatusCodes.Status413PayloadTooLarge, "O envio é grande demais. O limite por arquivo é 10 MB.", null),
            BadHttpRequestException b => (b.StatusCode, "Os dados enviados não puderam ser lidos. Confira os campos e tente de novo.", null),
            DbUpdateException => (StatusCodes.Status409Conflict, "O registro não foi salvo porque os dados não fecham. Atualize a página e tente de novo.", null),
            _ => (StatusCodes.Status500InternalServerError, "Erro interno. Tente de novo em instantes.", null),
        };
        if (erro is not (RegraException or BadHttpRequestException)) log.LogError(erro, "Falha ao atender {Metodo} {Caminho}", http.Request.Method, http.Request.Path);
        http.Response.StatusCode = status;
        var problema = new ProblemDetails { Status = status, Detail = texto };
        if (campo is not null) problema.Extensions["campo"] = campo;
        await http.Response.WriteAsJsonAsync(problema, options: null, "application/problem+json", ct);
        return true;
    }
}
