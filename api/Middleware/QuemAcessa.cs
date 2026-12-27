using System.Net;
using Microsoft.AspNetCore.HttpOverrides;

namespace RedeSolidaria.Middleware;

/// <summary>
/// Anota se o servidor de entrada disse o endereço de quem acessa. O ajuste do ASP.NET Core apaga o aviso depois de usar e marca a mudança mesmo quando ele não veio.
/// Precisa ser o primeiro da fila: com o IIS na frente, o ASP.NET Core faz esse ajuste sozinho, antes de tudo o que está em Program.cs.
/// </summary>
public sealed class QuemAcessa : IStartupFilter
{
    private const string Anotado = "endereco-avisado";

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> seguinte) => app =>
    {
        app.Use((http, proximo) =>
        {
            http.Request.Headers.Remove(ForwardedHeadersDefaults.XOriginalForHeaderName);
            http.Items[Anotado] = IPEndPoint.TryParse(http.Request.Headers[ForwardedHeadersDefaults.XForwardedForHeaderName].ToString().Split(',')[^1].Trim(), out _);
            return proximo(http);
        });
        seguinte(app);
    };

    /// <summary>O aviso veio com um endereço, e de um servidor de entrada em que o sistema confia.</summary>
    public static bool Avisado(HttpContext http) => http.Items[Anotado] is true && http.Request.Headers.ContainsKey(ForwardedHeadersDefaults.XOriginalForHeaderName);
}
