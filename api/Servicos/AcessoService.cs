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
    Task<Usuario> CriarAsync(CriarUsuarioRequest r, CancellationToken ct);
    Task AtivarAsync(int id, bool ativo, CancellationToken ct);
    Task<IReadOnlyList<UsuarioResponse>> ListarAsync(CancellationToken ct);
    Task<IReadOnlyList<AuditoriaResponse>> AuditoriaAsync(CancellationToken ct);
    Task<bool> SessaoValidaAsync(ClaimsPrincipal pessoa, CancellationToken ct);
}

public sealed class AcessoService(Banco db, Contexto quem, Relogio relogio, LimiteTentativas limite, CodigoInicial codigo) : IAcessoService
{
    public const string ClaimReceptor = "receptor";
    private const string ClaimSelo = "selo";
    private static readonly PasswordHasher<Usuario> Hasher = new();
    private static readonly Usuario Ninguem = new() { Nome = "", Email = "", Selo = "" };
    private static readonly string HashFalso = Hasher.HashPassword(Ninguem, Guid.NewGuid().ToString());

    public static ClaimsPrincipal Pessoa(Usuario u)
    {
        List<Claim> claims =
        [
            new(ClaimTypes.NameIdentifier, u.Id.ToString()), new(ClaimTypes.Name, u.Nome), new(ClaimTypes.Email, u.Email),
            new(ClaimTypes.Role, u.Perfil.ToString()), new(ClaimSelo, u.Selo),
        ];
        if (u.ReceptorId is { } r) claims.Add(new(ClaimReceptor, r.ToString()));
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
        var chave = $"entrar:{quem.Origem}:{(email.Length > 120 ? email[..120] : email)}";
        limite.Usar(chave, 8, TimeSpan.FromMinutes(15));
        var u = await db.Usuarios.FirstOrDefaultAsync(x => x.Email == email && x.Ativo, ct);
        // Confere sempre um hash, para o tempo de resposta não revelar se o e-mail existe.
        var confere = Confere(u, r.Senha);
        if (u is null || !confere) throw new RegraException("E-mail ou senha incorretos.", 401);
        limite.Limpar(chave);
        Registrar(u.Id, "entrou");
        return u;
    }

    public async Task<Usuario> ConfigurarAsync(ConfigurarRequest r, CancellationToken ct)
    {
        limite.Usar($"configurar:{quem.Origem}", 8, TimeSpan.FromMinutes(15));
        if (codigo.Valor is null || await db.Usuarios.AnyAsync(ct)) throw new RegraException("O sistema já foi configurado.", 403);
        var informado = Encoding.UTF8.GetBytes((r.Codigo ?? "").Trim().ToUpperInvariant());
        if (!CryptographicOperations.FixedTimeEquals(informado, Encoding.UTF8.GetBytes(codigo.Valor)))
            throw new RegraException("Código incorreto. Ele aparece na janela do servidor.", 403, "codigo");
        var u = await NovoAsync(r.Nome, r.Email, r.Senha, Perfil.Coordenacao, null, ct);
        Registrar(u.Id, "configurou o sistema");
        return u;
    }

    public async Task<Usuario> TrocarSenhaAsync(TrocarSenhaRequest r, CancellationToken ct)
    {
        limite.Usar($"senha:{quem.UsuarioId}", 8, TimeSpan.FromMinutes(15));
        var u = await db.Usuarios.Where(x => x.Id == quem.UsuarioId).AcharAsync("Acesso não encontrado.", ct);
        if (!Confere(u, r.Atual)) throw new RegraException("A senha atual não confere.", campo: "atual");
        u.SenhaHash = Gerar(u, r.Nova, "nova");
        u.Selo = NovoSelo();
        Registrar(u.Id, "trocou a própria senha");
        return u;
    }

    public async Task<Usuario> CriarAsync(CriarUsuarioRequest r, CancellationToken ct)
    {
        var perfil = Regras.Escolha(r.Perfil, "perfil", "Perfil");
        int? receptor = null;
        if (perfil == Perfil.Receptor)
            receptor = (await db.Receptores.Where(x => x.Id == r.ReceptorId).FirstOrDefaultAsync(ct)
                ?? throw new RegraException("Escolha a instituição receptora deste acesso.", campo: "receptorId")).Id;
        var u = await NovoAsync(r.Nome, r.Email, r.Senha, perfil, receptor, ct);
        db.Auditar(quem, relogio, "criou acesso", u.Nome);
        return u;
    }

    public async Task AtivarAsync(int id, bool ativo, CancellationToken ct)
    {
        if (id == quem.UsuarioId) throw new RegraException("Você não pode desativar o próprio acesso.");
        var u = await db.Usuarios.Where(x => x.Id == id).AcharAsync("Acesso não encontrado.", ct);
        u.Ativo = ativo;
        u.Selo = NovoSelo();
        db.Auditar(quem, relogio, ativo ? "reativou acesso" : "desativou acesso", u.Nome);
    }

    public async Task<IReadOnlyList<UsuarioResponse>> ListarAsync(CancellationToken ct) =>
        [.. (await db.Usuarios.AsNoTracking().Include(u => u.Receptor).OrderBy(u => u.Nome).ToListAsync(ct))
            .Select(u => new UsuarioResponse(u.Id, u.Nome, u.Email, u.Perfil, u.Receptor?.Codigo, u.Ativo))];

    public async Task<IReadOnlyList<AuditoriaResponse>> AuditoriaAsync(CancellationToken ct) =>
        await db.Auditoria.AsNoTracking().OrderByDescending(a => a.Id).Take(100)
            .Select(a => new AuditoriaResponse(a.Quando, a.Usuario!.Nome, a.Acao, a.Alvo)).ToListAsync(ct);

    private async Task<Usuario> NovoAsync(string? nome, string? email, string? senha, Perfil perfil, int? receptorId, CancellationToken ct)
    {
        var endereco = Regras.Texto(email, "email", "E-mail", 120).ToLowerInvariant();
        if (!Regras.EmailValido(endereco)) throw new RegraException("E-mail: endereço inválido.", campo: "email");
        if (await db.Usuarios.AnyAsync(x => x.Email == endereco, ct)) throw new RegraException("Já existe um acesso com este e-mail.", 409, "email");
        var u = new Usuario { Nome = Regras.Texto(nome, "nome", "Nome", 120), Email = endereco, Perfil = perfil, ReceptorId = receptorId, Selo = NovoSelo() };
        u.SenhaHash = Gerar(u, senha, "senha");
        db.Usuarios.Add(u);
        await db.SaveChangesAsync(ct);
        return u;
    }

    private void Registrar(int usuarioId, string acao) =>
        db.Auditoria.Add(new RegistroAuditoria { Quando = relogio.Agora, UsuarioId = usuarioId, Acao = acao });

    private static bool Confere(Usuario? u, string? senha) =>
        Hasher.VerifyHashedPassword(u ?? Ninguem, u?.SenhaHash ?? HashFalso, (senha ?? "").Length > 200 ? "" : senha ?? "") != PasswordVerificationResult.Failed;

    private static string Gerar(Usuario u, string? senha, string campo) => senha switch
    {
        null or { Length: < 10 } => throw new RegraException("A senha precisa ter pelo menos 10 caracteres.", campo: campo),
        { Length: > 200 } => throw new RegraException("A senha é longa demais.", campo: campo),
        _ => Hasher.HashPassword(u, senha),
    };

    private static string NovoSelo() => Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
}
