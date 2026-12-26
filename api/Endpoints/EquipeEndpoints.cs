using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using RedeSolidaria.Contratos;
using RedeSolidaria.Dominio;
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
        o.MapPost("/{id:int}/recusa", async (int id, MotivoRequest r, IRedeService s, CancellationToken ct) => TypedResults.Ok(await s.RecusarOfertaAsync(id, r.Motivo, ct)))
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
        c.MapDelete("/receptores/{id:int}/dados", async (int id, IRedeService s, CancellationToken ct) => { await s.ApagarDadosDoReceptorAsync(id, ct); return TypedResults.NoContent(); }).WithSummary("Apaga o contato e o responsável técnico da instituição");
        c.MapPut("/ofertas/{id:int}/contato", async (int id, CorrigirOfertaRequest r, IRedeService s, CancellationToken ct) => { await s.CorrigirOfertaAsync(id, r, ct); return TypedResults.NoContent(); }).WithSummary("Corrige nome, contato e local de uma oferta nova");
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

    public static void MapReceitas(this RouteGroupBuilder e)
    {
        var g = e.MapGroup("").WithTags("Receitas");
        g.MapGet("/receitas", async (IReceitasService s, CancellationToken ct) => TypedResults.Ok(await s.ListarAsync(ct))).WithSummary("Receitas e dicas, com as enviadas pelo site primeiro");
        g.MapPost("/receitas", async (SalvarReceitaRequest r, IReceitasService s, CancellationToken ct) => Criado("receitas", new(await s.SalvarAsync(null, r, ct), ""))).WithSummary("Cadastra receita ou dica");
        g.MapPut("/receitas/{id:int}", async (int id, SalvarReceitaRequest r, IReceitasService s, CancellationToken ct) => TypedResults.Ok(new CriadoResponse(await s.SalvarAsync(id, r, ct), ""))).WithSummary("Revisa e publica");
        g.MapDelete("/receitas/{id:int}", async (int id, IReceitasService s, CancellationToken ct) => { await s.ExcluirAsync(id, ct); return TypedResults.NoContent(); }).WithSummary("Exclui receita ou dica");
        g.MapGet("/livro", async (IReceitasService s, CancellationToken ct) => TypedResults.Ok(await s.LivroDaEquipeAsync(ct))).WithSummary("Prévia do livro de receitas");
        g.MapPut("/livro", async (SalvarLivroRequest r, IReceitasService s, CancellationToken ct) => { await s.SalvarLivroAsync(r, ct); return TypedResults.NoContent(); }).RequireAuthorization("Coordenacao").WithSummary("Textos do livro e abertura no site");
    }

    public static void MapRoteiro(this RouteGroupBuilder e)
    {
        var g = e.MapGroup("/roteiro").WithTags("Roteiro");
        g.MapGet("", async (IRoteiroService s, CancellationToken ct) => TypedResults.Ok(await s.ListarAsync(ct))).WithSummary("Paradas do roteiro, com o que falta conferir");
        g.MapPost("", async (SalvarParadaRequest r, IRoteiroService s, CancellationToken ct) => Criado("roteiro", new(await s.SalvarAsync(null, r, ct), ""))).WithSummary("Inclui uma parada");
        g.MapPut("/{id:int}", async (int id, SalvarParadaRequest r, IRoteiroService s, CancellationToken ct) => TypedResults.Ok(new CriadoResponse(await s.SalvarAsync(id, r, ct), ""))).WithSummary("Altera, publica ou tira do site");
        g.MapPut("/ordem", async (OrdenarParadasRequest r, IRoteiroService s, CancellationToken ct) => { await s.OrdenarAsync(r.Ids ?? [], ct); return TypedResults.NoContent(); }).WithSummary("Muda a ordem das paradas");
        g.MapPost("/modelo", async (IRoteiroService s, CancellationToken ct) => { await s.CriarModeloAsync(ct); return TypedResults.NoContent(); }).WithSummary("Cria cinco paradas prontas para revisar");
        g.MapDelete("/{id:int}", async (int id, IRoteiroService s, CancellationToken ct) => { await s.ExcluirAsync(id, ct); return TypedResults.NoContent(); }).RequireAuthorization("Coordenacao").WithSummary("Exclui uma parada e as fotos dela");
    }

    public static void MapSabor(this RouteGroupBuilder e)
    {
        var g = e.MapGroup("/provas").WithTags("Sabor");
        g.MapGet("", async (ISaborService s, CancellationToken ct) => TypedResults.Ok(await s.ListarAsync(ct))).WithSummary("Provas de sabor, com médias depois do encerramento e a partir de três respostas");
        g.MapPost("", async (SalvarProvaRequest r, ISaborService s, CancellationToken ct) => Criado("provas", new(await s.SalvarAsync(null, r, ct), ""))).WithSummary("Marca uma prova");
        g.MapPut("/{id:int}", async (int id, SalvarProvaRequest r, ISaborService s, CancellationToken ct) => TypedResults.Ok(new CriadoResponse(await s.SalvarAsync(id, r, ct), ""))).WithSummary("Altera uma prova que ainda não tem respostas");
        g.MapPut("/{id:int}/liberacao", async (int id, CorrigirLiberacaoRequest r, ISaborService s, CancellationToken ct) => { await s.CorrigirLiberacaoAsync(id, r.LiberadoPor, ct); return TypedResults.NoContent(); }).RequireAuthorization("Coordenacao").WithSummary("Corrige o nome de quem liberou, mesmo com notas");
        g.MapPost("/{id:int}/encerramento", async (int id, ISaborService s, CancellationToken ct) => { await s.EncerrarAsync(id, ct); return TypedResults.NoContent(); }).WithSummary("Encerra antes do prazo e mostra o resultado");
        g.MapDelete("/{id:int}", async (int id, ISaborService s, CancellationToken ct) => { await s.ExcluirAsync(id, ct); return TypedResults.NoContent(); }).RequireAuthorization("Coordenacao").WithSummary("Exclui uma prova e as notas dela");

        var a = e.MapGroup("/autoavaliacao").WithTags("Sabor");
        a.MapGet("", async (ISaborService s, CancellationToken ct) => TypedResults.Ok(await s.AutoavaliacaoAsync(ct))).WithSummary("Autoavaliação da turma, sem nomes");
        a.MapPost("/codigo", async (ISaborService s, CancellationToken ct) => { await s.AbrirAutoavaliacaoAsync(ct); return TypedResults.NoContent(); }).WithSummary("Abre o questionário com um código novo");
        a.MapDelete("/codigo", async (ISaborService s, CancellationToken ct) => { await s.FecharAutoavaliacaoAsync(ct); return TypedResults.NoContent(); }).WithSummary("Fecha o questionário");
        a.MapDelete("", async (ISaborService s, CancellationToken ct) => { await s.ApagarAutoavaliacaoAsync(ct); return TypedResults.NoContent(); }).RequireAuthorization("Coordenacao").WithSummary("Apaga as respostas");
    }

    public static void MapEncerramento(this RouteGroupBuilder e)
    {
        var g = e.MapGroup("").WithTags("Relatório final");
        g.MapGet("/custos", async (IEncerramentoService s, CancellationToken ct) => TypedResults.Ok(await s.CustosAsync(ct))).WithSummary("Gastos e totais");
        g.MapPost("/custos", async (SalvarCustoRequest r, IEncerramentoService s, CancellationToken ct) => Criado("custos", new(await s.SalvarCustoAsync(null, r, ct), ""))).WithSummary("Registra um gasto");
        g.MapPut("/custos/{id:int}", async (int id, SalvarCustoRequest r, IEncerramentoService s, CancellationToken ct) => TypedResults.Ok(new CriadoResponse(await s.SalvarCustoAsync(id, r, ct), ""))).WithSummary("Altera um gasto");
        g.MapDelete("/custos/{id:int}", async (int id, IEncerramentoService s, CancellationToken ct) => { await s.ExcluirCustoAsync(id, ct); return TypedResults.NoContent(); }).RequireAuthorization("Coordenacao").WithSummary("Exclui um gasto e o comprovante");
        g.MapGet("/riscos", async (IEncerramentoService s, CancellationToken ct) => TypedResults.Ok(await s.RiscosAsync(ct))).WithSummary("Matriz de riscos, do mais grave para o menos grave");
        g.MapPost("/riscos", async (SalvarRiscoRequest r, IEncerramentoService s, CancellationToken ct) => Criado("riscos", new(await s.SalvarRiscoAsync(null, r, ct), ""))).WithSummary("Inclui um risco");
        g.MapPost("/riscos/modelo", async (IEncerramentoService s, CancellationToken ct) => { await s.CriarMatrizAsync(ct); return TypedResults.NoContent(); }).WithSummary("Cria a matriz com os riscos da proposta");
        g.MapPut("/riscos/{id:int}", async (int id, SalvarRiscoRequest r, IEncerramentoService s, CancellationToken ct) => TypedResults.Ok(new CriadoResponse(await s.SalvarRiscoAsync(id, r, ct), ""))).WithSummary("Altera um risco");
        g.MapDelete("/riscos/{id:int}", async (int id, IEncerramentoService s, CancellationToken ct) => { await s.ExcluirRiscoAsync(id, ct); return TypedResults.NoContent(); }).RequireAuthorization("Coordenacao").WithSummary("Exclui um risco");
        g.MapGet("/pendencias", async (IPendenciasService s, CancellationToken ct) => TypedResults.Ok(await s.ListarAsync(ct))).WithSummary("O que falta decidir ou providenciar, com o que está em aberto primeiro");
        g.MapGet("/relatorio-final", async (IEncerramentoService s, CancellationToken ct) => TypedResults.Ok(await s.RelatorioFinalAsync(ct))).WithSummary("Relatório técnico final, com as tabelas preenchidas");
        g.MapPut("/relatorio-final", async (TextosFinais r, IEncerramentoService s, CancellationToken ct) => { await s.SalvarTextosAsync(r, ct); return TypedResults.NoContent(); }).WithSummary("Salva os textos do relatório final");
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
        f.MapDelete("/inscricoes/{id:int}", async (int id, IGestaoService s, CancellationToken ct) => { await s.RetirarInscricaoAsync(id, ct); return TypedResults.NoContent(); }).WithSummary("Retira da lista quem não esteve presente");
        f.MapPut("/inscricoes/{id:int}/autorizacoes", async (int id, AutorizacoesRequest r, IGestaoService s, CancellationToken ct) => { await s.MarcarAutorizacoesAsync(id, r, ct); return TypedResults.NoContent(); }).WithSummary("Marca a ficha assinada pelo responsável e o uso da imagem");
        f.MapPut("/oficinas/{id:int}/presenca", async (int id, PresencaRequest r, IGestaoService s, CancellationToken ct) => { await s.SalvarPresencaAsync(id, r.Presentes ?? [], ct); return TypedResults.NoContent(); }).WithSummary("Registra a chamada");
        f.MapGet("/oficinas/{id:int}/avaliacao", async (int id, IAvaliacaoService s, CancellationToken ct) => TypedResults.Ok(await s.ResultadoAsync(id, ct))).WithSummary("Resultado da avaliação, sem nomes");
        f.MapPost("/oficinas/{id:int}/avaliacao/encerramento", async (int id, IAvaliacaoService s, CancellationToken ct) => { await s.EncerrarAsync(id, ct); return TypedResults.NoContent(); }).WithSummary("Encerra o questionário antes do prazo e mostra o resultado");
        f.MapPost("/atividades", async (CriarAtividadeRequest r, IGestaoService s, CancellationToken ct) => Criado("formacao", new(await s.CriarAtividadeAsync(r, ct), ""))).WithSummary("Registra atividade supervisionada");
        var fc = f.MapGroup("").RequireAuthorization("Coordenacao");
        fc.MapDelete("/oficinas/{id:int}/contatos", async (int id, IGestaoService s, CancellationToken ct) => { await s.ApagarContatosAsync(id, ct); return TypedResults.NoContent(); }).WithSummary("Apaga os contatos da oficina");
        fc.MapPut("/inscricoes/{id:int}", async (int id, CorrigirInscricaoRequest r, IGestaoService s, CancellationToken ct) => { await s.CorrigirInscricaoAsync(id, r, ct); return TypedResults.NoContent(); }).WithSummary("Corrige os dados de uma inscrição, sem prazo");
        fc.MapDelete("/inscricoes/{id:int}/dados", async (int id, IGestaoService s, CancellationToken ct) => { await s.ApagarParticipanteAsync(id, ct); return TypedResults.NoContent(); }).WithSummary("Apaga os dados de um participante em todas as oficinas");
        fc.MapDelete("/oficinas/{id:int}/avaliacao", async (int id, IAvaliacaoService s, CancellationToken ct) => { await s.ApagarAsync(id, ct); return TypedResults.NoContent(); }).WithSummary("Apaga as respostas da avaliação");
        fc.MapDelete("/estudantes/{id:int}/dados", async (int id, IGestaoService s, CancellationToken ct) => { await s.ApagarEstudanteAsync(id, ct); return TypedResults.NoContent(); }).WithSummary("Apaga os dados pessoais de um estudante");
        fc.MapPost("/estudantes", async (SalvarEstudanteRequest r, IGestaoService s, CancellationToken ct) => Criado("formacao", new(await s.SalvarEstudanteAsync(null, r, ct), ""))).WithSummary("Cadastra estudante");
        fc.MapPut("/estudantes/{id:int}", async (int id, SalvarEstudanteRequest r, IGestaoService s, CancellationToken ct) => TypedResults.Ok(new CriadoResponse(await s.SalvarEstudanteAsync(id, r, ct), ""))).WithSummary("Altera estudante");
        fc.MapPut("/atividades/{id:int}", async (int id, CorrigirAtividadeRequest r, IGestaoService s, CancellationToken ct) => { await s.CorrigirAtividadeAsync(id, r, ct); return TypedResults.NoContent(); }).WithSummary("Corrige os textos de uma atividade");
        fc.MapDelete("/atividades/{id:int}", async (int id, IGestaoService s, CancellationToken ct) => { await s.ExcluirAtividadeAsync(id, ct); return TypedResults.NoContent(); }).WithSummary("Exclui atividade");

        var r = e.MapGroup("/relatorios").WithTags("Relatórios");
        r.MapGet("", async (IGestaoService s, CancellationToken ct) => TypedResults.Ok(await s.RelatoriosAsync(ct))).WithSummary("Lista os relatórios");
        r.MapGet("/{id:int}", async (int id, IGestaoService s, CancellationToken ct) => TypedResults.Ok(await s.RelatorioAsync(id, ct))).WithSummary("Relatório com as tabelas preenchidas");
        r.MapPost("", async (SalvarRelatorioRequest q, IGestaoService s, CancellationToken ct) => Criado("relatorios", new(await s.SalvarRelatorioAsync(null, q, ct), ""))).WithSummary("Cria relatório");
        r.MapPut("/{id:int}", async (int id, SalvarRelatorioRequest q, IGestaoService s, CancellationToken ct) => TypedResults.Ok(new CriadoResponse(await s.SalvarRelatorioAsync(id, q, ct), ""))).WithSummary("Altera relatório");
    }

    /// <summary>Fotos e documentos. A verificação de origem em Program.cs e o cookie SameSite=Strict barram envio por outro site.</summary>
    public static void MapAnexos(this RouteGroupBuilder e)
    {
        const long pedido = AnexosService.TamanhoMaximo + 500_000; // Sobra para o cabeçalho do formulário.
        var a = e.MapGroup("/anexos").WithTags("Anexos");
        a.MapGet("/{tipo}/{alvo}", async (string tipo, string alvo, IAnexosService s, CancellationToken ct) => TypedResults.Ok(await s.ListarAsync(Tipo(tipo), alvo, ct))).WithSummary("Lista os arquivos de um registro");
        a.MapPost("/{tipo}/{alvo}", async (string tipo, string alvo, IFormFile arquivo, IAnexosService s, CancellationToken ct) =>
        {
            await using var conteudo = arquivo.OpenReadStream();
            var x = await s.GuardarAsync(Tipo(tipo), alvo, arquivo.FileName, conteudo, ct);
            return TypedResults.Created($"/api/equipe/anexos/{x.Id}", x);
        }).WithMetadata(new RequestSizeLimitAttribute(pedido)).WithFormOptions(multipartBodyLengthLimit: pedido).DisableAntiforgery().WithSummary("Guarda uma foto ou um PDF de até 10 MB");
        a.MapGet("/{id:int}", async (int id, HttpResponse resposta, IAnexosService s, CancellationToken ct) =>
        {
            var x = await s.AbrirAsync(id, ct);
            return Arquivo(x, resposta);
        }).WithSummary("Abre um arquivo");
        a.MapDelete("/{id:int}", async (int id, IAnexosService s, CancellationToken ct) => { await s.ExcluirAsync(id, ct); return TypedResults.NoContent(); }).WithSummary("Exclui um arquivo");
    }

    public static void MapCoordenacao(this RouteGroupBuilder e)
    {
        var g = e.MapGroup("").RequireAuthorization("Coordenacao").WithTags("Coordenação");
        g.MapPost("/publicacoes", async (IGestaoService s, CancellationToken ct) => { await s.PublicarAsync(ct); return TypedResults.NoContent(); }).WithSummary("Publica os totais reais no site");
        g.MapPut("/modo", async (ModoRequest r, IGestaoService s, CancellationToken ct) => { await s.MudarModoAsync(r.Modo, ct); return TypedResults.NoContent(); }).WithSummary("Inicia ou suspende a operação real");
        g.MapPut("/contato", async (ContatoRequest r, IAvisoService s, CancellationToken ct) => { await s.SalvarAsync(r, ct); return TypedResults.NoContent(); }).WithSummary("O que a escola decidiu para o aviso de privacidade: contato, responsável, encarregado, base legal, prazos e idade mínima");
        g.MapGet("/aviso/anteriores", async (IAvisoService s, CancellationToken ct) => TypedResults.Ok(await s.AnterioresAsync(ct))).WithSummary("O que a escola tinha escrito em cada aviso de privacidade já trocado");
        g.MapDelete("/aviso/anteriores/{versao}", async (string versao, IAvisoService s, CancellationToken ct) => { await s.ExcluirAnteriorAsync(versao, ct); return TypedResults.NoContent(); }).WithSummary("Exclui uma versão anterior do aviso, quando o texto dela tem o nome de alguém");
        g.MapPost("/pendencias", async (SalvarPendenciaRequest r, IPendenciasService s, CancellationToken ct) => Criado("pendencias", new(await s.SalvarAsync(null, r, ct), ""))).WithSummary("Inclui uma pendência");
        g.MapPost("/pendencias/modelo", async (IPendenciasService s, CancellationToken ct) => { await s.CriarSugeridasAsync(ct); return TypedResults.NoContent(); }).WithSummary("Cria a lista sugerida, quando ainda não há nenhuma pendência");
        g.MapPut("/pendencias/{id:int}", async (int id, SalvarPendenciaRequest r, IPendenciasService s, CancellationToken ct) => TypedResults.Ok(new CriadoResponse(await s.SalvarAsync(id, r, ct), ""))).WithSummary("Altera uma pendência");
        g.MapDelete("/pendencias/{id:int}", async (int id, IPendenciasService s, CancellationToken ct) => { await s.ExcluirAsync(id, ct); return TypedResults.NoContent(); }).WithSummary("Exclui uma pendência e os arquivos dela");
        g.MapPut("/inicio", async (InicioRequest r, IGestaoService s, CancellationToken ct) => { await s.MudarInicioAsync(r.Mes, ct); return TypedResults.NoContent(); }).WithSummary("Muda o primeiro mês do projeto e, com ele, todos os prazos");
        g.MapPut("/metas", async (MetasRequest r, IGestaoService s, CancellationToken ct) => { await s.MudarMetasAsync(r, ct); return TypedResults.NoContent(); }).WithSummary("Aumenta as metas da equipe, sem mexer nas da proposta");
        g.MapGet("/integrantes", async (IIntegrantesService s, CancellationToken ct) => TypedResults.Ok(await s.ListarAsync(ct))).WithSummary("Pessoas da página Quem faz");
        g.MapPost("/integrantes", async (SalvarIntegranteRequest r, IIntegrantesService s, CancellationToken ct) => Criado("integrantes", new(await s.SalvarAsync(null, r, ct), ""))).WithSummary("Inclui uma pessoa");
        g.MapPut("/integrantes/{id:int}", async (int id, SalvarIntegranteRequest r, IIntegrantesService s, CancellationToken ct) => TypedResults.Ok(new CriadoResponse(await s.SalvarAsync(id, r, ct), ""))).WithSummary("Altera, publica ou tira do site");
        g.MapDelete("/integrantes/{id:int}", async (int id, IIntegrantesService s, CancellationToken ct) => { await s.ExcluirAsync(id, ct); return TypedResults.NoContent(); }).WithSummary("Exclui a pessoa e a foto");
        g.MapGet("/usuarios", async (IAcessoService s, CancellationToken ct) => TypedResults.Ok(await s.ListarAsync(ct))).WithSummary("Lista os acessos");
        g.MapPost("/usuarios", async (CriarUsuarioRequest r, IAcessoService s, CancellationToken ct) =>
        {
            var x = await s.CriarAsync(r, ct);
            return TypedResults.Created($"/api/equipe/usuarios/{x.Id}", x);
        }).WithSummary("Cria acesso e mostra uma vez a senha provisória");
        g.MapPut("/usuarios/{id:int}", async (int id, EditarUsuarioRequest r, IAcessoService s, CancellationToken ct) => { await s.EditarAsync(id, r, ct); return TypedResults.NoContent(); }).WithSummary("Corrige nome e e-mail de um acesso");
        g.MapPost("/usuarios/{id:int}/senha", async (int id, IAcessoService s, CancellationToken ct) => TypedResults.Ok(await s.NovaSenhaAsync(id, ct))).WithSummary("Sorteia uma senha provisória e encerra as sessões da pessoa");
        g.MapPut("/usuarios/{id:int}/ativo", async (int id, AtivarRequest r, IAcessoService s, CancellationToken ct) => { await s.AtivarAsync(id, r.Ativo, ct); return TypedResults.NoContent(); }).WithSummary("Liga ou desliga um acesso");
        g.MapDelete("/usuarios/{id:int}/dados", async (int id, IAcessoService s, CancellationToken ct) => { await s.ApagarDadosAsync(id, ct); return TypedResults.NoContent(); }).WithSummary("Apaga nome e e-mail de quem já saiu");
        g.MapPost("/pessoas/busca", async (BuscarPessoaRequest r, IDadosPessoaisService s, CancellationToken ct) => TypedResults.Ok(await s.BuscarAsync(r.Texto, ct))).WithSummary("Onde aparecem o nome ou o contato de uma pessoa, nos dois cadernos");
        // Só leitura: não existe rota para alterar ou apagar o histórico, e o banco também recusa.
        g.MapGet("/auditoria", async ([AsParameters] FiltroAuditoria f, IAuditoriaService s, CancellationToken ct) => TypedResults.Ok(await s.ListarAsync(f, ct))).WithSummary("Histórico de ações, com busca, pessoa e período");
        g.MapGet("/auditoria/conferencia", async (IAuditoriaService s, CancellationToken ct) => TypedResults.Ok(await s.ConferirAsync(ct))).WithSummary("Confere se algum registro do histórico foi alterado ou apagado");
        g.MapGet("/auditoria/planilha", async ([AsParameters] FiltroAuditoria f, IAuditoriaService s, Relogio relogio, CancellationToken ct) =>
            TypedResults.File(await s.PlanilhaAsync(f, ct), "text/csv; charset=utf-8", $"historico-{relogio.Hoje:yyyy-MM-dd}.csv")).WithSummary("Baixa o histórico em planilha");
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

    private static TipoAnexo Tipo(string texto) => Array.Find(Enum.GetNames<TipoAnexo>(), n => n.Equals(texto, StringComparison.OrdinalIgnoreCase)) is { } nome
        ? Enum.Parse<TipoAnexo>(nome) : throw new RegraException("Endereço não encontrado.", 404);

    /// <summary>Foto abre na tela; PDF é baixado.</summary>
    internal static IResult Arquivo(AnexoArquivo x, HttpResponse resposta)
    {
        var modo = new ContentDispositionHeaderValue(x.Formato == Regras.Pdf ? "attachment" : "inline");
        modo.SetHttpFileName(x.Nome);
        resposta.Headers.ContentDisposition = modo.ToString();
        return TypedResults.Bytes(x.Conteudo, x.Formato);
    }

    private static Microsoft.AspNetCore.Http.HttpResults.Created<CriadoResponse> Criado(string recurso, CriadoResponse r) => TypedResults.Created($"/api/equipe/{recurso}/{r.Id}", r);
}
