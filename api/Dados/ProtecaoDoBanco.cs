using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace RedeSolidaria.Dados;

/// <summary>
/// Sem isto, o SQLite só marca o espaço como livre e o que foi apagado continua legível dentro do arquivo.
/// Com a opção ligada em cada conexão, ele escreve zeros por cima.
/// </summary>
internal sealed class ApagarDeVerdade : DbConnectionInterceptor
{
    public override void ConnectionOpened(DbConnection conexao, ConnectionEndEventData e) => Ligar(conexao);

    public override Task ConnectionOpenedAsync(DbConnection conexao, ConnectionEndEventData e, CancellationToken ct = default)
    {
        Ligar(conexao);
        return Task.CompletedTask;
    }

    private static void Ligar(DbConnection conexao)
    {
        using var c = conexao.CreateCommand();
        c.CommandText = "PRAGMA secure_delete = ON";
        c.ExecuteNonQuery();
    }
}

internal static class ProtecaoDoBanco
{
    /// <summary>Esvazia o arquivo auxiliar (-wal), que guarda por um tempo o que acabou de ser apagado. Só funciona fora de uma transação.</summary>
    public static Task EsvaziarAuxiliarAsync(this Banco db, CancellationToken ct) => db.Database.ExecuteSqlRawAsync("PRAGMA wal_checkpoint(TRUNCATE)", ct);

    /// <summary>Refaz uma única vez os bancos criados antes de a opção acima existir, para tirar os restos antigos.</summary>
    public static async Task LimparRestosAntigosAsync(this Banco db, CancellationToken ct)
    {
        if ((await db.Database.SqlQueryRaw<int>("SELECT user_version AS Value FROM pragma_user_version").ToListAsync(ct))[0] > 0) return;
        await db.Database.ExecuteSqlRawAsync("VACUUM", ct);
        await db.Database.ExecuteSqlRawAsync("PRAGMA user_version = 1", ct);
        await db.EsvaziarAuxiliarAsync(ct);
    }
}
