using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RedeSolidaria.Contratos;
using RedeSolidaria.Dados;
using RedeSolidaria.Dominio;

namespace RedeSolidaria.Servicos;

public interface IAcessoService
{
    Task<Usuario> EntrarAsync(EntrarRequest r, CancellationToken ct);
    Task<Usuario> ConfigurarAsync(ConfigurarRequest r, CancellationToken ct);
    Task<Usuario> TrocarSenhaAsync(TrocarSenhaRequest r, CancellationToken ct);
    /// <summary>Sem senha no pedido, o sistema sorteia uma provisória e mostra uma única vez.</summary>
    Task<AcessoCriadoResponse> CriarAsync(CriarUsuarioRequest r, CancellationToken ct);
    Task EditarAsync(int id, EditarUsuarioRequest r, CancellationToken ct);
    Task<AcessoCriadoResponse> NovaSenhaAsync(int id, CancellationToken ct);
    /// <summary>Comando do servidor, para quando a última pessoa da coordenação esqueceu a senha.</summary>
    Task<string> NovaSenhaPeloServidorAsync(string? email, CancellationToken ct);
    Task AtivarAsync(int id, bool ativo, CancellationToken ct);
    Task ApagarDadosAsync(int id, CancellationToken ct);
    Task<IReadOnlyList<UsuarioResponse>> ListarAsync(CancellationToken ct);
    /// <summary>Encerra a sessão no servidor, em todos os aparelhos: um cookie copiado deixa de valer.</summary>
    Task SairAsync(CancellationToken ct);
    /// <summary>Confere a senha de quem já entrou, antes de uma mudança delicada.</summary>
    Task ConfirmarSenhaAsync(string? senha, CancellationToken ct);
    Task<bool> SessaoValidaAsync(ClaimsPrincipal pessoa, CancellationToken ct);
}

public sealed class AcessoService(Banco db, Contexto quem, Relogio relogio, LimiteTentativas limite, CodigoInicial codigo) : IAcessoService
{
    public const string ClaimReceptor = "receptor";
    public const string ClaimSelo = "selo";
    /// <summary>A sessão começou pela conta do governo e precisa terminar lá também.</summary>
    public const string ClaimPelaConta = "oficial";
    /// <summary>Entrou com senha provisória: só pode trocar a senha ou sair.</summary>
    public const string ClaimProvisoria = "provisoria";
    private const string Apagado = "@apagado.invalid";
    private static readonly TimeSpan Janela = TimeSpan.FromMinutes(15), Espera = TimeSpan.FromSeconds(2);
    private static readonly Usuario Ninguem = new() { Nome = "", Email = "", Selo = "" };
    private static readonly string HashFalso = Senhas.Hasher.HashPassword(Ninguem, Guid.NewGuid().ToString());
    /// <summary>Conferir uma senha ocupa um processador inteiro. Poucas por vez, para uma enxurrada não parar o resto do sistema.</summary>
    private static readonly SemaphoreSlim Vagas = new(Math.Clamp(Environment.ProcessorCount / 2, 1, 4));

    public static ClaimsPrincipal Pessoa(Usuario u, bool pelaConta = false)
    {
        List<Claim> claims =
        [
            new(ClaimTypes.NameIdentifier, u.Id.ToString()), new(ClaimTypes.Name, u.Nome), new(ClaimTypes.Email, u.Email),
            new(ClaimTypes.Role, u.Perfil.ToString()), new(ClaimSelo, u.Selo),
        ];
        if (u.ReceptorId is { } r) claims.Add(new(ClaimReceptor, r.ToString()));
        if (pelaConta) claims.Add(new(ClaimPelaConta, "sim"));
        if (u.SenhaProvisoria && !pelaConta) claims.Add(new(ClaimProvisoria, "sim"));
        return new(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
    }

    public async Task<bool> SessaoValidaAsync(ClaimsPrincipal pessoa, CancellationToken ct)
    {
        var selo = pessoa.FindFirstValue(ClaimSelo);
        return int.TryParse(pessoa.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            && await db.Usuarios.AnyAsync(u => u.Id == id && u.Ativo && u.Selo == selo, ct);
    }

    public async Task<Usuario> EntrarAsync(EntrarRequest r, CancellationToken ct)
    {
        var email = (r.Email ?? "").Trim().ToLowerInvariant();
        if (email.Length > 120) email = email[..120];
        var (rede, chave, erros) = ($"entrar:{quem.Origem}", $"entrar:{quem.Origem}:{email}", $"erros:{email}");
        limite.Usar(rede, 100, Janela, "entrada bloqueada por excesso de tentativas"); // Folgado: a escola inteira pode usar a mesma rede.
        limite.Usar(chave, 8, Janela, "entrada bloqueada por excesso de tentativas");
        // Muitos erros na mesma conta, vindos de redes diferentes: cada tentativa espera. Trancar a conta deixaria qualquer um impedir a coordenação de entrar.
        if (limite.Quantos(erros) >= 20) await Task.Delay(Espera, ct);
        var u = await db.Usuarios.AsNoTracking().FirstOrDefaultAsync(x => x.Email == email && x.Ativo, ct);
        // Confere sempre um hash, para o tempo de resposta não revelar se o e-mail existe.
        var resultado = await ConferirAsync(u, r.Senha, ct);
        if (u is null || resultado == PasswordVerificationResult.Failed)
        {
            // O e-mail digitado não vai para o histórico: pode ser de alguém de fora ou até uma senha no campo errado. Depois de 30 erros na mesma conta, anota um a cada 100.
            var n = limite.Contar(erros, Janela);
            throw new RegraException("E-mail ou senha incorretos.", 401)
            {
                Tentativa = n <= 30 || n % 100 == 0 ? "entrada recusada" : null,
                TentativaAlvo = (u is null ? "e-mail sem acesso ativo" : $"senha errada no acesso {u.Id}") + (n > 30 ? $", {n} erros seguidos" : ""),
            };
        }
        // Só agora trava o banco, e por um instante. Se a senha mudou enquanto a conferência rodava, não vale mais.
        await using var t = await db.Database.BeginTransactionAsync(ct);
        if (!await db.Usuarios.AnyAsync(x => x.Id == u.Id && x.Ativo && x.SenhaHash == u.SenhaHash, ct)) throw new RegraException("E-mail ou senha incorretos.", 401);
        if (resultado == PasswordVerificationResult.SuccessRehashNeeded)
        {
            var novo = Senhas.Hasher.HashPassword(u, r.Senha!);
            await db.Usuarios.Where(x => x.Id == u.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.SenhaHash, novo), ct);
            db.Auditar(quem, relogio, "reforçou a proteção da senha", $"acesso {u.Id}", u.Id);
        }
        db.Auditar(quem, relogio, "entrou", usuarioId: u.Id);
        await db.GravarTrilhaAsync(quem, relogio, ct);
        await t.CommitAsync(ct);
        limite.Limpar(chave);
        limite.Devolver(rede);
        return u;
    }

    public async Task<Usuario> ConfigurarAsync(ConfigurarRequest r, CancellationToken ct)
    {
        limite.Usar($"configurar:{quem.Origem}", 8, TimeSpan.FromMinutes(15));
        if (codigo.Valor is null || await db.Usuarios.AnyAsync(ct)) throw new RegraException("O sistema já foi configurado.", 403);
        var informado = Encoding.UTF8.GetBytes((r.Codigo ?? "").Trim().ToUpperInvariant());
        if (!CryptographicOperations.FixedTimeEquals(informado, Encoding.UTF8.GetBytes(codigo.Valor)))
            throw new RegraException("Código incorreto. Ele aparece na janela do servidor.", 403, "codigo") { Tentativa = "configuração inicial recusada, código errado" };
        var u = await NovoAsync(r.Nome, r.Email, r.Senha, Perfil.Coordenacao, null, ct);
        db.Auditar(quem, relogio, "configurou o sistema", usuarioId: u.Id);
        return u;
    }

    public async Task ConfirmarSenhaAsync(string? senha, CancellationToken ct) => await EuAsync(senha, "senha", ct);

    /// <summary>A pessoa que está usando o sistema, com a senha atual conferida.</summary>
    private async Task<Usuario> EuAsync(string? senha, string campo, CancellationToken ct)
    {
        limite.Usar($"senha:{quem.UsuarioId}", 8, Janela);
        var u = await db.Usuarios.AsNoTracking().Where(x => x.Id == quem.UsuarioId).AcharAsync("Acesso não encontrado.", ct);
        if (await ConferirAsync(u, senha, ct) == PasswordVerificationResult.Failed)
            throw new RegraException("A senha atual não confere.", campo: campo) { Tentativa = "senha atual errada", TentativaAlvo = $"acesso {u.Id}" };
        limite.Limpar($"senha:{quem.UsuarioId}"); // Só conta quem erra a senha atual. Escolher uma senha nova fraca não bloqueia ninguém.
        return u;
    }

    public async Task<Usuario> TrocarSenhaAsync(TrocarSenhaRequest r, CancellationToken ct)
    {
        var antes = await EuAsync(r.Atual, "atual", ct);
        if (r.Nova == r.Atual) throw new RegraException("Escolha uma senha diferente da atual.", campo: "nova");
        var hash = Gerar(antes, r.Nova, "nova");
        await using var t = await db.Database.BeginTransactionAsync(ct);
        var u = await db.Usuarios.Where(x => x.Id == antes.Id && x.Selo == antes.Selo).AcharAsync("Sua sessão mudou enquanto você trocava a senha. Entre de novo.", ct);
        // Quem troca a senha pode ter percebido que outra pessoa entrou: a ligação com a conta do governo também recomeça.
        (u.SenhaHash, u.Selo, u.SenhaProvisoria, u.ChaveOficial) = (hash, NovoSelo(), false, null);
        db.Auditar(quem, relogio, "trocou a própria senha");
        await db.GravarTrilhaAsync(quem, relogio, ct);
        await t.CommitAsync(ct);
        return u;
    }

    public async Task SairAsync(CancellationToken ct)
    {
        if (quem.UsuarioId is not { } id) return;
        await db.Usuarios.Where(u => u.Id == id).ExecuteUpdateAsync(s => s.SetProperty(u => u.Selo, NovoSelo()), ct);
        db.Auditar(quem, relogio, "saiu");
    }

    public async Task<AcessoCriadoResponse> CriarAsync(CriarUsuarioRequest r, CancellationToken ct)
    {
        var perfil = Regras.Escolha(r.Perfil, "perfil", "Perfil");
        int? receptor = null;
        if (perfil == Perfil.Receptor)
            receptor = (await db.Receptores.Where(x => x.Id == r.ReceptorId).FirstOrDefaultAsync(ct)
                ?? throw new RegraException("Escolha a instituição receptora deste acesso.", campo: "receptorId")).Id;
        var provisoria = string.IsNullOrEmpty(r.Senha) ? Senhas.Provisoria() : null;
        var u = await NovoAsync(r.Nome, r.Email, r.Senha, perfil, receptor, ct, provisoria);
        // O histórico não pode ser apagado, então ele guarda o número do acesso e nunca o nome.
        db.Auditar(quem, relogio, "criou acesso", $"acesso {u.Id}");
        return new(u.Id, provisoria);
    }

    private Task<Usuario> OutroAsync(int id, CancellationToken ct) => db.Usuarios.Where(x => x.Id == id && !x.Email.EndsWith(Apagado)).AcharAsync("Acesso não encontrado.", ct);

    public async Task EditarAsync(int id, EditarUsuarioRequest r, CancellationToken ct)
    {
        var u = await OutroAsync(id, ct);
        u.Nome = Regras.Texto(r.Nome, "nome", "Nome", 120);
        u.Email = await EmailLivreAsync(r.Email, id, ct);
        db.Auditar(quem, relogio, "corrigiu acesso", $"acesso {u.Id}");
    }

    public async Task<AcessoCriadoResponse> NovaSenhaAsync(int id, CancellationToken ct)
    {
        if (id == quem.UsuarioId) throw new RegraException("Para o seu próprio acesso, use Trocar senha.");
        var u = await OutroAsync(id, ct);
        // Quem errou a senha antiga várias vezes entra na hora com a nova e já troca por outra.
        limite.Esquecer(u.Email);
        limite.Limpar($"senha:{u.Id}");
        return new(id, Renovar(u));
    }

    public async Task<string> NovaSenhaPeloServidorAsync(string? email, CancellationToken ct)
    {
        var endereco = (email ?? "").Trim().ToLowerInvariant();
        await using var t = await db.Database.BeginTransactionAsync(ct);
        var u = await db.Usuarios.FirstOrDefaultAsync(x => x.Email == endereco && x.Ativo, ct);
        if (u is null) return "Nenhum acesso ativo com este e-mail. Use: dotnet run --project api -- nova-senha pessoa@exemplo.org";
        var senha = Renovar(u);
        await db.GravarTrilhaAsync(quem, relogio, ct);
        await t.CommitAsync(ct);
        return $"Senha provisória: {senha}\nEla só serve para entrar e escolher outra. As sessões abertas desta pessoa foram encerradas.";
    }

    private string Renovar(Usuario u)
    {
        var senha = Senhas.Provisoria();
        (u.SenhaHash, u.Selo, u.SenhaProvisoria, u.ChaveOficial) = (Senhas.Hasher.HashPassword(u, senha), NovoSelo(), true, null);
        db.Auditar(quem, relogio, "gerou senha provisória", $"acesso {u.Id}");
        return senha;
    }

    public async Task AtivarAsync(int id, bool ativo, CancellationToken ct)
    {
        if (id == quem.UsuarioId) throw new RegraException("Você não pode desativar o próprio acesso.");
        var u = await OutroAsync(id, ct);
        (u.Ativo, u.Selo) = (ativo, NovoSelo());
        db.Auditar(quem, relogio, ativo ? "reativou acesso" : "desativou acesso", $"acesso {u.Id}");
    }

    /// <summary>Quem saiu do projeto pode pedir. O histórico continua dizendo qual acesso fez cada coisa, sem dizer de quem era.</summary>
    public async Task ApagarDadosAsync(int id, CancellationToken ct)
    {
        var u = await OutroAsync(id, ct);
        if (u.Ativo) throw new RegraException("Desligue o acesso antes de apagar os dados.", 409);
        (u.Nome, u.Email, u.SenhaHash, u.Selo, u.ChaveOficial, u.SenhaProvisoria) = ($"Pessoa que saiu (acesso {u.Id})", $"{u.Id}{Apagado}", "", NovoSelo(), null, false);
        db.Auditar(quem, relogio, "apagou dados pessoais", $"acesso {u.Id}");
    }

    public async Task<IReadOnlyList<UsuarioResponse>> ListarAsync(CancellationToken ct) =>
        [.. (await db.Usuarios.AsNoTracking().Include(u => u.Receptor).OrderBy(u => u.Nome).ToListAsync(ct))
            .Select(u => new UsuarioResponse(u.Id, u.Nome, u.Email.EndsWith(Apagado, StringComparison.Ordinal) ? "" : u.Email, u.Perfil, u.Receptor?.Codigo, u.Ativo, u.SenhaProvisoria, u.Email.EndsWith(Apagado, StringComparison.Ordinal)))];

    private async Task<string> EmailLivreAsync(string? email, int? dono, CancellationToken ct)
    {
        var endereco = Regras.Texto(email, "email", "E-mail", 120).ToLowerInvariant();
        if (!Regras.EmailValido(endereco)) throw new RegraException("E-mail: endereço inválido.", campo: "email");
        return !await db.Usuarios.AnyAsync(x => x.Email == endereco && x.Id != dono, ct) ? endereco : throw new RegraException("Já existe um acesso com este e-mail.", 409, "email");
    }

    private async Task<Usuario> NovoAsync(string? nome, string? email, string? senha, Perfil perfil, int? receptorId, CancellationToken ct, string? provisoria = null)
    {
        var u = new Usuario
        {
            Email = await EmailLivreAsync(email, null, ct), Nome = Regras.Texto(nome, "nome", "Nome", 120), Perfil = perfil, ReceptorId = receptorId, Selo = NovoSelo(), SenhaProvisoria = provisoria is not null,
        };
        u.SenhaHash = provisoria is null ? Gerar(u, senha, "senha") : Senhas.Hasher.HashPassword(u, provisoria);
        db.Usuarios.Add(u);
        await db.SaveChangesAsync(ct);
        return u;
    }

    private static async Task<PasswordVerificationResult> ConferirAsync(Usuario? u, string? senha, CancellationToken ct)
    {
        if (!await Vagas.WaitAsync(TimeSpan.FromSeconds(15), ct)) throw new RegraException("Há muita gente entrando agora. Tente de novo em instantes.", 503);
        try { return Senhas.Hasher.VerifyHashedPassword(u ?? Ninguem, u is { SenhaHash.Length: > 0 } ? u.SenhaHash : HashFalso, senha is null or { Length: > 200 } ? "" : senha); }
        finally { Vagas.Release(); }
    }

    private static string Gerar(Usuario u, string? senha, string campo) => Senhas.Hasher.HashPassword(u, Senhas.Validar(senha, u.Nome, u.Email, u.Perfil, campo));

    internal static string NovoSelo() => Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
}
