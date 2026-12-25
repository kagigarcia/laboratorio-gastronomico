using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using RedeSolidaria.Contratos;
using RedeSolidaria.Dados;
using RedeSolidaria.Servicos;

namespace RedeSolidaria.Endpoints;

/// <summary>Site aberto e entrada no sistema.</summary>
internal static class SiteEndpoints
{
    public static void MapSite(this RouteGroupBuilder api)
    {
        var g = api.MapGroup("").WithTags("Site");
        g.MapGet("/site", async (IPublicoService s, CancellationToken ct) => TypedResults.Ok(await s.SiteAsync(ct))).WithSummary("Dados para abrir o site");
        g.MapPost("/ofertas", async (CriarOfertaRequest r, IPublicoService s, CancellationToken ct) =>
        {
            var o = await s.OfertarAsync(r, ct);
            return TypedResults.Created($"/api/acompanhar/{o.Acompanhamento}", o);
        }).WithSummary("Oferece um alimento");
        g.MapGet("/acompanhar/{codigo}", async (string codigo, IPublicoService s, CancellationToken ct) => TypedResults.Ok(await s.AcompanharAsync(codigo, ct))).WithSummary("Mostra o caminho do alimento doado");
        g.MapPost("/oficinas/{id:int}/inscricoes", async (int id, InscreverRequest r, IPublicoService s, CancellationToken ct) =>
            TypedResults.Created((string?)null, await s.InscreverAsync(id, r, peloSite: true, ct))).WithSummary("Inscreve uma pessoa em oficina aberta");

        g.MapPost("/receitas", async (EnviarReceitaRequest r, IReceitasService s, CancellationToken ct) => { await s.EnviarAsync(r, ct); return TypedResults.Accepted((string?)null); }).WithSummary("Envia receita ou dica para a equipe revisar");
        g.MapGet("/livro", async (IReceitasService s, CancellationToken ct) => TypedResults.Ok(await s.LivroPublicoAsync(ct))).WithSummary("Livro de receitas, quando a coordenação abre");
        g.MapGet("/livro/fotos/{id:int}", async (int id, HttpResponse resposta, IReceitasService s, CancellationToken ct) => EquipeEndpoints.Arquivo(await s.FotoAsync(id, ct), resposta)).WithSummary("Foto de uma receita publicada");
        g.MapGet("/avaliacoes/{codigo}", async (string codigo, IAvaliacaoService s, CancellationToken ct) => TypedResults.Ok(await s.AbrirAsync(codigo, ct))).WithSummary("Abre o questionário de uma oficina");
        g.MapPost("/avaliacoes/{codigo}", async (string codigo, ResponderRequest r, IAvaliacaoService s, CancellationToken ct) => TypedResults.Created((string?)null, await s.ResponderAsync(codigo, r, ct))).WithSummary("Responde sem se identificar");

        var a = api.MapGroup("").WithTags("Acesso");
        a.MapPost("/configuracao", async (ConfigurarRequest r, IAcessoService s, HttpContext http, CancellationToken ct) => await AbrirAsync(http, await s.ConfigurarAsync(r, ct)))
            .WithSummary("Cria o primeiro acesso da coordenação");
        a.MapPost("/sessao", async (EntrarRequest r, IAcessoService s, HttpContext http, CancellationToken ct) => await AbrirAsync(http, await s.EntrarAsync(r, ct))).WithSummary("Entra no sistema");
        a.MapDelete("/sessao", async (HttpContext http) =>
        {
            await http.SignOutAsync();
            return TypedResults.NoContent();
        }).WithSummary("Sai do sistema");
        a.MapPut("/sessao/senha", async (TrocarSenhaRequest r, IAcessoService s, HttpContext http, CancellationToken ct) => await AbrirAsync(http, await s.TrocarSenhaAsync(r, ct)))
            .RequireAuthorization().WithSummary("Troca a própria senha e encerra as outras sessões");
    }

    private static async Task<IResult> AbrirAsync(HttpContext http, Usuario u)
    {
        ClaimsPrincipal pessoa = AcessoService.Pessoa(u);
        await http.SignInAsync(pessoa);
        return TypedResults.Ok(new SessaoResponse(u.Id, u.Nome, u.Email, u.Perfil));
    }
}
