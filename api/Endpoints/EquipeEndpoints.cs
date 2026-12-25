using RedeSolidaria.Contratos;
using RedeSolidaria.Servicos;

namespace RedeSolidaria.Endpoints;

/// <summary>Ofertas, lotes, parceiros, laboratório e formação. Só para a equipe.</summary>
internal static class EquipeEndpoints
{
    public static void MapRede(this RouteGroupBuilder e)
    {
        var o = e.MapGroup("/ofertas").WithTags("Ofertas");
        o.MapGet("", async (IRedeService s, CancellationToken ct) => TypedResults.Ok(await s.OfertasAsync(ct))).WithSummary("Lista as ofertas");
        o.MapPost("/{id:int}/ofertante", async (int id, IRedeService s, CancellationToken ct) => Criado("parceiros", await s.CadastrarOfertanteDaOfertaAsync(id, ct))).WithSummary("Cadastra quem ofereceu");
        o.MapPost("/{id:int}/lote", async (int id, ReceberOfertaRequest r, IRedeService s, CancellationToken ct) => Criado("lotes", await s.ReceberAsync(id, r, ct))).WithSummary("Recebe, pesa e cria o lote");
        o.MapPost("/{id:int}/recusa", async (int id, MotivoRequest r, IRedeService s, CancellationToken ct) => { await s.RecusarOfertaAsync(id, r.Motivo, ct); return TypedResults.NoContent(); })
            .WithSummary("Recusa a oferta e apaga o contato");

        var l = e.MapGroup("/lotes").WithTags("Lotes");
        l.MapGet("", async (IRedeService s, CancellationToken ct) => TypedResults.Ok(await s.LivroAsync(ct))).WithSummary("Livro de lotes e balanço de massa");
        l.MapGet("/planilha", async (IRedeService s, Contexto quem, Relogio relogio, CancellationToken ct) =>
            TypedResults.File(await s.PlanilhaAsync(ct), "text/csv; charset=utf-8", $"livro-de-lotes{(quem.Simulado ? "-TESTE" : "")}-{relogio.Hoje:yyyy-MM-dd}.csv")).WithSummary("Baixa a planilha de lotes");
        l.MapGet("/{id:int}", async (int id, IRedeService s, CancellationToken ct) => TypedResults.Ok(await s.LoteAsync(id, ct))).WithSummary("Mostra um lote");
        l.MapPost("/{id:int}/triagem", async (int id, TriagemRequest r, IRedeService s, CancellationToken ct) => TypedResults.Ok(await s.TriarAsync(id, r, ct))).WithSummary("Registra a triagem");
        l.MapDelete("/{id:int}/triagem", async (int id, IRedeService s, CancellationToken ct) => TypedResults.Ok(await s.ReabrirAsync(id, ct))).RequireAuthorization("Coordenacao").WithSummary("Reabre a triagem");
        l.MapPost("/{id:int}/reserva", async (int id, ReservarRequest r, IRedeService s, CancellationToken ct) => TypedResults.Ok(await s.ReservarAsync(id, r.ReceptorId, ct))).WithSummary("Reserva para uma instituição");
        l.MapDelete("/{id:int}/reserva", async (int id, IRedeService s, CancellationToken ct) => TypedResults.Ok(await s.LiberarAsync(id, ct))).WithSummary("Cancela a reserva");
        l.MapPost("/{id:int}/confirmacao", async (int id, ConfirmarRequest r, IRedeService s, CancellationToken ct) => TypedResults.Ok(await s.ConfirmarAsync(id, r, ct))).WithSummary("Confirma a entrega com termo assinado");
        l.MapPost("/{id:int}/encerramento", async (int id, MotivoRequest r, IRedeService s, CancellationToken ct) => TypedResults.Ok(await s.EncerrarAsync(id, r.Motivo, ct))).WithSummary("Encerra sem destino comprovado");
        l.MapPost("/{id:int}/anulacao", async (int id, MotivoRequest r, IRedeService s, CancellationToken ct) => TypedResults.Ok(await s.AnularAsync(id, r.Motivo, ct))).RequireAuthorization("Coordenacao").WithSummary("Anula um registro errado");

        var p = e.MapGroup("").WithTags("Parceiros");
        p.MapGet("/parceiros", async (IRedeService s, CancellationToken ct) => TypedResults.Ok(await s.ParceirosAsync(ct))).WithSummary("Lista os parceiros");
        var c = p.MapGroup("").RequireAuthorization("Coordenacao");
        c.MapPost("/ofertantes", async (SalvarOfertanteRequest r, IRedeService s, CancellationToken ct) => Criado("parceiros", await s.SalvarOfertanteAsync(null, r, ct))).WithSummary("Cadastra ofertante");
        c.MapPut("/ofertantes/{id:int}", async (int id, SalvarOfertanteRequest r, IRedeService s, CancellationToken ct) => TypedResults.Ok(await s.SalvarOfertanteAsync(id, r, ct))).WithSummary("Altera ofertante");
        c.MapDelete("/ofertantes/{id:int}/dados", async (int id, IRedeService s, CancellationToken ct) => { await s.ApagarDadosAsync(id, ct); return TypedResults.NoContent(); }).WithSummary("Apaga os dados pessoais e mantém os pesos");
        c.MapPost("/receptores", async (SalvarReceptorRequest r, IRedeService s, CancellationToken ct) => Criado("parceiros", await s.SalvarReceptorAsync(null, r, ct))).WithSummary("Cadastra instituição receptora");
        c.MapPut("/receptores/{id:int}", async (int id, SalvarReceptorRequest r, IRedeService s, CancellationToken ct) => TypedResults.Ok(await s.SalvarReceptorAsync(id, r, ct))).WithSummary("Altera instituição receptora");
    }

    public static void MapLaboratorio(this RouteGroupBuilder e)
    {
        var g = e.MapGroup("").WithTags("Laboratório");
        g.MapGet("/laboratorio", async (ILaboratorioService s, CancellationToken ct) => TypedResults.Ok(await s.TudoAsync(ct))).WithSummary("Ensaios, protótipos e lotes da cozinha");
        g.MapPost("/ensaios", async (SalvarEnsaioRequest r, ILaboratorioService s, CancellationToken ct) => Criado("laboratorio", await s.SalvarEnsaioAsync(null, r, ct))).WithSummary("Registra um ensaio");
        g.MapPut("/ensaios/{id:int}", async (int id, SalvarEnsaioRequest r, ILaboratorioService s, CancellationToken ct) => TypedResults.Ok(await s.SalvarEnsaioAsync(id, r, ct))).WithSummary("Altera um ensaio");
        g.MapDelete("/ensaios/{id:int}", async (int id, ILaboratorioService s, CancellationToken ct) => { await s.ExcluirEnsaioAsync(id, ct); return TypedResults.NoContent(); })
            .RequireAuthorization("Coordenacao").WithSummary("Exclui um ensaio");
        g.MapPost("/prototipos", async (CriarPrototipoRequest r, ILaboratorioService s, CancellationToken ct) => Criado("laboratorio", await s.CriarPrototipoAsync(r.EnsaioId, ct))).WithSummary("Transforma um ensaio promissor em protótipo");
        g.MapPut("/prototipos/{id:int}", async (int id, SalvarPrototipoRequest r, ILaboratorioService s, CancellationToken ct) => TypedResults.Ok(await s.SalvarPrototipoAsync(id, r, ct))).WithSummary("Altera a ficha técnica");
    }

    public static void MapGestao(this RouteGroupBuilder e)
    {
        var g = e.MapGroup("").WithTags("Gestão");
        g.MapGet("/painel", async (IGestaoService s, CancellationToken ct) => TypedResults.Ok(await s.PainelAsync(ct))).WithSummary("Tarefas, indicadores e entregas");
        g.MapPut("/entregas/{id}", async (string id, SalvarEntregaRequest r, IGestaoService s, CancellationToken ct) => { await s.SalvarEntregaAsync(id, r, ct); return TypedResults.NoContent(); }).WithSummary("Atualiza uma entrega");

        var f = e.MapGroup("").WithTags("Formação");
        f.MapGet("/formacao", async (IGestaoService s, CancellationToken ct) => TypedResults.Ok(await s.FormacaoAsync(ct))).WithSummary("Oficinas, estudantes e atividades");
        f.MapPost("/oficinas", async (SalvarOficinaRequest r, IGestaoService s, CancellationToken ct) => Criado("formacao", new(await s.SalvarOficinaAsync(null, r, ct), ""))).WithSummary("Cria oficina");
        f.MapPut("/oficinas/{id:int}", async (int id, SalvarOficinaRequest r, IGestaoService s, CancellationToken ct) => TypedResults.Ok(new CriadoResponse(await s.SalvarOficinaAsync(id, r, ct), ""))).WithSummary("Altera oficina");
        f.MapPost("/oficinas/{id:int}/inscricoes", async (int id, InscreverRequest r, IPublicoService s, CancellationToken ct) => TypedResults.Created((string?)null, await s.InscreverAsync(id, r, peloSite: false, ct))).WithSummary("Inclui participante");
        f.MapPut("/oficinas/{id:int}/presenca", async (int id, PresencaRequest r, IGestaoService s, CancellationToken ct) => { await s.SalvarPresencaAsync(id, r.Presentes ?? [], ct); return TypedResults.NoContent(); }).WithSummary("Registra a chamada");
        f.MapPost("/atividades", async (CriarAtividadeRequest r, IGestaoService s, CancellationToken ct) => Criado("formacao", new(await s.CriarAtividadeAsync(r, ct), ""))).WithSummary("Registra atividade supervisionada");
        var fc = f.MapGroup("").RequireAuthorization("Coordenacao");
        fc.MapDelete("/oficinas/{id:int}/contatos", async (int id, IGestaoService s, CancellationToken ct) => { await s.ApagarContatosAsync(id, ct); return TypedResults.NoContent(); }).WithSummary("Apaga os contatos da oficina");
        fc.MapPost("/estudantes", async (SalvarEstudanteRequest r, IGestaoService s, CancellationToken ct) => Criado("formacao", new(await s.SalvarEstudanteAsync(null, r, ct), ""))).WithSummary("Cadastra estudante");
        fc.MapPut("/estudantes/{id:int}", async (int id, SalvarEstudanteRequest r, IGestaoService s, CancellationToken ct) => TypedResults.Ok(new CriadoResponse(await s.SalvarEstudanteAsync(id, r, ct), ""))).WithSummary("Altera estudante");
        fc.MapDelete("/atividades/{id:int}", async (int id, IGestaoService s, CancellationToken ct) => { await s.ExcluirAtividadeAsync(id, ct); return TypedResults.NoContent(); }).WithSummary("Exclui atividade");

        var r = e.MapGroup("/relatorios").WithTags("Relatórios");
        r.MapGet("", async (IGestaoService s, CancellationToken ct) => TypedResults.Ok(await s.RelatoriosAsync(ct))).WithSummary("Lista os relatórios");
        r.MapGet("/{id:int}", async (int id, IGestaoService s, CancellationToken ct) => TypedResults.Ok(await s.RelatorioAsync(id, ct))).WithSummary("Relatório com as tabelas preenchidas");
        r.MapPost("", async (SalvarRelatorioRequest q, IGestaoService s, CancellationToken ct) => Criado("relatorios", new(await s.SalvarRelatorioAsync(null, q, ct), ""))).WithSummary("Cria relatório");
        r.MapPut("/{id:int}", async (int id, SalvarRelatorioRequest q, IGestaoService s, CancellationToken ct) => TypedResults.Ok(new CriadoResponse(await s.SalvarRelatorioAsync(id, q, ct), ""))).WithSummary("Altera relatório");
    }

    public static void MapCoordenacao(this RouteGroupBuilder e)
    {
        var g = e.MapGroup("").RequireAuthorization("Coordenacao").WithTags("Coordenação");
        g.MapPost("/publicacoes", async (IGestaoService s, CancellationToken ct) => { await s.PublicarAsync(ct); return TypedResults.NoContent(); }).WithSummary("Publica os totais reais no site");
        g.MapPut("/modo", async (ModoRequest r, IGestaoService s, CancellationToken ct) => { await s.MudarModoAsync(r.Modo, ct); return TypedResults.NoContent(); }).WithSummary("Inicia ou suspende a operação real");
        g.MapPut("/contato", async (ContatoRequest r, IGestaoService s, CancellationToken ct) => { await s.SalvarContatoAsync(r.Contato, ct); return TypedResults.NoContent(); }).WithSummary("Contato do aviso de privacidade");
        g.MapGet("/usuarios", async (IAcessoService s, CancellationToken ct) => TypedResults.Ok(await s.ListarAsync(ct))).WithSummary("Lista os acessos");
        g.MapPost("/usuarios", async (CriarUsuarioRequest r, IAcessoService s, CancellationToken ct) => Criado("usuarios", new((await s.CriarAsync(r, ct)).Id, ""))).WithSummary("Cria acesso");
        g.MapPut("/usuarios/{id:int}/ativo", async (int id, AtivarRequest r, IAcessoService s, CancellationToken ct) => { await s.AtivarAsync(id, r.Ativo, ct); return TypedResults.NoContent(); }).WithSummary("Liga ou desliga um acesso");
        g.MapGet("/auditoria", async (IAcessoService s, CancellationToken ct) => TypedResults.Ok(await s.AuditoriaAsync(ct))).WithSummary("Últimas 100 ações");
    }

    /// <summary>Área da instituição receptora.</summary>
    public static void MapReceptor(this RouteGroupBuilder api)
    {
        var g = api.MapGroup("/receptor").RequireAuthorization("Receptor").WithTags("Receptor");
        g.MapGet("", async (IRedeService s, CancellationToken ct) => TypedResults.Ok(await s.AreaReceptorAsync(ct))).WithSummary("Lotes disponíveis, reservados e recebidos");
        g.MapPost("/lotes/{id:int}/reserva", async (int id, IRedeService s, CancellationToken ct) => { await s.ReceptorReservarAsync(id, ct); return TypedResults.NoContent(); }).WithSummary("Reserva um lote");
        g.MapDelete("/lotes/{id:int}/reserva", async (int id, IRedeService s, CancellationToken ct) => { await s.ReceptorCancelarAsync(id, ct); return TypedResults.NoContent(); }).WithSummary("Desiste da reserva");
        g.MapPost("/lotes/{id:int}/confirmacao", async (int id, ConfirmarRequest r, IRedeService s, CancellationToken ct) => { await s.ReceptorConfirmarAsync(id, r, ct); return TypedResults.NoContent(); }).WithSummary("Confirma o peso recebido");
    }

    private static Microsoft.AspNetCore.Http.HttpResults.Created<CriadoResponse> Criado(string recurso, CriadoResponse r) => TypedResults.Created($"/api/equipe/{recurso}/{r.Id}", r);
}
