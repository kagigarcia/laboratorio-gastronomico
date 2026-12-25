using Microsoft.Data.Sqlite;

namespace RedeSolidaria.Dados;

/// <summary>Cópia consistente do banco, mesmo com o sistema ligado. Fica em "copias", ao lado do banco.</summary>
internal static class CopiaDeSeguranca
{
    public static int Fazer(string arquivo)
    {
        if (!File.Exists(arquivo))
        {
            Console.Error.WriteLine($"Banco não encontrado: {arquivo}");
            return 1;
        }
        var pasta = Directory.CreateDirectory(Path.Combine(Path.GetDirectoryName(arquivo)!, "copias")).FullName;
        var destino = Path.Combine(pasta, $"rede-solidaria-{DateTime.Now:yyyy-MM-dd-HH-mm-ss}.db");
        using var db = new SqliteConnection($"Data Source={arquivo};Mode=ReadWrite");
        db.Open();
        using var c = db.CreateCommand();
        c.CommandText = "VACUUM INTO $destino";
        c.Parameters.AddWithValue("$destino", destino);
        c.ExecuteNonQuery();
        Console.WriteLine($"Cópia salva em {destino}\nEla contém dados pessoais: guarde em local com acesso restrito.");
        return 0;
    }
}
