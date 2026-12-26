using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using RedeSolidaria.Dados;
using RedeSolidaria.Dominio;

namespace RedeSolidaria.Servicos;

/// <summary>
/// Credencial do login do governo (Acesso Cidadão ou Gov.br), na seção "LoginOficial" da configuração.
/// Enquanto faltar endereço, cliente ou segredo, o login oficial não existe: sem botão e sem rota.
/// </summary>
public sealed class OpcoesLoginOficial
{
    public string Nome { get; init; } = "Acesso Cidadão";
    public string? Autoridade { get; init; }
    public string? ClienteId { get; init; }
    public string? Segredo { get; init; }
    public string Escopos { get; init; } = "openid profile";
    public bool Ligado => !string.IsNullOrWhiteSpace(Autoridade) && !string.IsNullOrWhiteSpace(ClienteId) && !string.IsNullOrWhiteSpace(Segredo);
}

/// <summary>
/// Transforma a identificação do cidadão em um resumo que não volta ao original. No Gov.br ela é o próprio CPF, por isso nunca vai para o banco.
/// A chave do resumo fica em um arquivo separado: quem tiver só o banco não consegue testar CPFs.
/// </summary>
public sealed class ChaveLoginOficial(string arquivo)
{
    private readonly Lazy<byte[]> _chave = new(() => Ler(arquivo));

    public string Resumir(string emissor, string identificacao) =>
        Convert.ToHexString(HMACSHA256.HashData(_chave.Value, Encoding.UTF8.GetBytes($"{emissor}\n{identificacao}")));

    private static byte[] Ler(string arquivo)
    {
        if (!File.Exists(arquivo))
        {
            using var novo = new FileStream(arquivo, FileMode.CreateNew);
            novo.Write(RandomNumberGenerator.GetBytes(32));
        }
        var chave = File.ReadAllBytes(arquivo);
        return chave.Length == 32 ? chave : throw new InvalidOperationException($"O arquivo {arquivo} está danificado. Recupere a cópia dele.");
    }
}

public interface ILoginOficialService
{
    /// <summary>Entra com a conta já ligada ou liga a conta a quem pediu. Devolve quem entrou, quando houver, e a página de destino.</summary>
    Task<(Usuario? Entrou, string Destino)> ConcluirAsync(Claim? cidadao, int? ligarA, string? selo, CancellationToken ct);
    Task DesligarAsync(CancellationToken ct);
    /// <summary>Encerra a sessão em todos os aparelhos. Vem de um endereço comum (GET), por isso grava por conta própria.</summary>
    Task SairAsync(CancellationToken ct);
    /// <summary>Depois de conferir a senha, dá um passe de dois minutos para ligar a conta do governo.</summary>
    Task<string> PedirLigacaoAsync(string? senha, string? selo, CancellationToken ct);
    /// <summary>O passe é desta mesma pessoa, desta mesma sessão e ainda vale?</summary>
    bool PasseVale(string? passe, string? selo);
}

public sealed class LoginOficialService(Banco db, Contexto quem, Relogio relogio, ChaveLoginOficial chave, IAcessoService acesso, IDataProtectionProvider protecao) : ILoginOficialService
{
    private readonly ITimeLimitedDataProtector _passes = protecao.CreateProtector("ligar-conta-oficial").ToTimeLimitedDataProtector();

    /// <summary>Sem a senha, quem achasse um computador aberto ligaria a própria conta e entraria para sempre como outra pessoa.</summary>
    public async Task<string> PedirLigacaoAsync(string? senha, string? selo, CancellationToken ct)
    {
        await acesso.ConfirmarSenhaAsync(senha, ct);
        return _passes.Protect($"{quem.UsuarioId}|{selo}", TimeSpan.FromMinutes(2));
    }

    public bool PasseVale(string? passe, string? selo)
    {
        if (string.IsNullOrEmpty(passe) || quem.UsuarioId is null) return false;
        try { return _passes.Unprotect(passe) == $"{quem.UsuarioId}|{selo}"; }
        catch (CryptographicException) { return false; }
    }

    public async Task SairAsync(CancellationToken ct)
    {
        if (quem.UsuarioId is null) return;
        await using var t = await db.Database.BeginTransactionAsync(ct);
        await acesso.SairAsync(ct);
        await db.GravarTrilhaAsync(quem, relogio, ct);
        await t.CommitAsync(ct);
    }

    public async Task<(Usuario? Entrou, string Destino)> ConcluirAsync(Claim? cidadao, int? ligarA, string? selo, CancellationToken ct)
    {
        if (cidadao is not { Value.Length: > 0 }) return (null, "/entrar?oficial=falhou");
        var resumo = chave.Resumir(cidadao.Issuer, cidadao.Value);
        await using var t = await db.Database.BeginTransactionAsync(ct);
        var dono = await db.Usuarios.FirstOrDefaultAsync(u => u.ChaveOficial == resumo, ct);
        var resposta = ligarA is { } id ? await LigarAsync(id, selo, resumo, dono, ct) : Entrar(dono);
        await db.GravarTrilhaAsync(quem, relogio, ct);
        await t.CommitAsync(ct);
        return resposta;
    }

    private (Usuario?, string) Entrar(Usuario? dono)
    {
        if (dono is not { Ativo: true })
        {
            // Ninguém ganha acesso sozinho: quem cria o acesso é a coordenação.
            db.Auditar(quem, relogio, "entrada recusada", dono is null ? "conta oficial sem acesso ligado" : $"acesso {dono.Id} desligado");
            return (null, "/entrar?oficial=sem-ligacao");
        }
        db.Auditar(quem, relogio, "entrou pela conta oficial", usuarioId: dono.Id);
        return (dono, dono.Perfil == Perfil.Receptor ? "/receber" : "/equipe");
    }

    private async Task<(Usuario?, string)> LigarAsync(int id, string? selo, string resumo, Usuario? dono, CancellationToken ct)
    {
        // O selo muda quando a senha é trocada ou o acesso é desligado: um pedido antigo não vale mais.
        var u = await db.Usuarios.FirstOrDefaultAsync(x => x.Id == id && x.Ativo && x.Selo == selo, ct);
        if (u is null) return (null, "/entrar?oficial=falhou");
        var volta = u.Perfil == Perfil.Receptor ? "/receber" : "/equipe/ajustes";
        if (dono is not null && dono.Id != u.Id) return (null, $"{volta}?oficial=outra-conta");
        u.ChaveOficial = resumo;
        db.Auditar(quem, relogio, "ligou a conta oficial", usuarioId: u.Id);
        return (u, $"{volta}?oficial=ligado"); // Provou a senha e a conta do governo: a sessão passa a valer como entrada por ela.
    }

    public async Task DesligarAsync(CancellationToken ct)
    {
        var u = await db.Usuarios.Where(x => x.Id == quem.UsuarioId).AcharAsync("Acesso não encontrado.", ct);
        if (u.ChaveOficial is null) return;
        u.ChaveOficial = null;
        db.Auditar(quem, relogio, "desligou a conta oficial");
    }
}
