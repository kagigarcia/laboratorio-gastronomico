using Microsoft.Data.Sqlite;

namespace RedeSolidaria.Dados;

/// <summary>Cópia consistente do banco, mesmo com o sistema ligado, e a volta de uma cópia guardada.</summary>
internal static class CopiaDeSeguranca
{
    private const int Guardar = 8;
    private const string Nome = "rede-solidaria-????-??-??-??-??-??.db", Parte = ".parte";

    /// <param name="destino">Pasta da cópia. Sem ela, "copias", ao lado do banco. O melhor é outro disco, com criptografia.</param>
    public static int Fazer(string arquivo, string? destino)
    {
        if (!File.Exists(arquivo)) return Erro($"Banco não encontrado: {arquivo}");
        var pasta = string.IsNullOrWhiteSpace(destino) ? AoLado(arquivo) : Path.GetFullPath(destino);
        string copia;
        try { copia = Copiar(arquivo, pasta); }
        catch (SqliteException e) when (Danificado(e)) { return Erro("O banco está danificado e não deu para copiar. Feche o sistema e volte a última cópia boa com o comando restaurar."); }
        // Pasta cheia ou sem permissão não é defeito do banco: mandar restaurar aqui trocaria dados bons por antigos.
        catch (Exception e) when (e is SqliteException or IOException or UnauthorizedAccessException) { return Erro($"Não deu para salvar a cópia em {pasta}. Confira se a pasta existe, se há espaço livre e se você pode gravar nela. O banco não foi alterado.\nDetalhe: {e.Message}"); }
        if (Problema(copia) is { } p)
        {
            File.Delete(copia);
            return Erro($"A cópia saiu com defeito e foi descartada: {p}");
        }
        // As antigas ainda têm os dados de quem pediu para apagar: ficam só as mais novas.
        var antigas = Directory.GetFiles(pasta, Nome).OrderDescending().Skip(Guardar).ToList();
        antigas.ForEach(File.Delete);
        Console.WriteLine($"Cópia salva em {copia}{(antigas.Count > 0 ? $"\nCópias antigas apagadas: {antigas.Count}. Ficam as {Guardar} mais novas." : "")}\nEla contém dados pessoais e abre sem senha: guarde em disco com criptografia e acesso restrito.");
        return 0;
    }

    /// <summary>Põe uma cópia no lugar do banco. O banco que estava em uso é guardado antes, junto das outras cópias.</summary>
    public static int Restaurar(string arquivo, string? copia)
    {
        if (string.IsNullOrWhiteSpace(copia) || !File.Exists(copia)) return Erro("Diga qual cópia usar: dotnet run --project api -- restaurar \"caminho da cópia\"");
        if (Problema(copia) is { } p) return Erro($"Esta cópia não pode ser usada: {p}");
        if (File.Exists(arquivo))
        {
            try { using var livre = File.Open(arquivo, FileMode.Open, FileAccess.ReadWrite, FileShare.None); }
            catch (IOException) { return Erro("O sistema está aberto. Feche antes de restaurar."); }
            try
            {
                var guardados = Separar(arquivo, AoLado(arquivo));
                Console.WriteLine($"O banco que estava em uso foi guardado em:\n{string.Join('\n', guardados)}\nTem dados pessoais. Quando conferir que está tudo certo, apague {(guardados.Count == 1 ? "esse arquivo" : "esses arquivos")}.");
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                return Erro($"Não deu para guardar em {AoLado(arquivo)} o banco que está em uso, e por isso nada foi trocado. Confira se há espaço livre e se você pode gravar nessa pasta.\nSe o disco estiver com defeito, tire {Path.GetFileName(arquivo)} da pasta dele e rode este comando de novo: a cópia entra direto.\nDetalhe: {e.Message}");
            }
        }
        // Chega inteira antes de tomar o lugar: se faltar espaço no meio, o banco de antes continua onde estava.
        var nova = arquivo + ".nova";
        try
        {
            File.Copy(copia, nova, overwrite: true);
            // Os arquivos auxiliares pertencem ao banco antigo e estragariam o novo.
            foreach (var auxiliar in new[] { arquivo + "-wal", arquivo + "-shm" }) File.Delete(auxiliar);
            File.Move(nova, arquivo, overwrite: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            File.Delete(nova);
            return Erro($"Não deu para pôr a cópia no lugar. Confira se há espaço livre e se você pode gravar em {Path.GetDirectoryName(arquivo)}, e rode de novo.\nDetalhe: {e.Message}");
        }
        Console.WriteLine($"Pronto. O sistema vai abrir com os dados de {Path.GetFileName(copia)}.\nSe alguém pediu para apagar dados depois do dia desta cópia, apague de novo.");
        return 0;
    }

    private static string AoLado(string arquivo) => Path.Combine(Path.GetDirectoryName(arquivo)!, "copias");

    /// <summary>11 é banco corrompido e 26 é arquivo que não é um banco. Os outros erros são da pasta ou do disco.</summary>
    private static bool Danificado(SqliteException e) => e.SqliteErrorCode is 11 or 26;

    /// <summary>Guarda o banco que vai sair e diz em quais arquivos. Danificado, ele vai do jeito que está: a cópia boa precisa entrar mesmo assim.</summary>
    private static List<string> Separar(string arquivo, string pasta)
    {
        try { return [Copiar(arquivo, pasta)]; }
        catch (SqliteException)
        {
            // Com outro nome, para não contar entre as cópias boas.
            var como = Path.Combine(pasta, $"danificado-{DateTime.Now:yyyy-MM-dd-HH-mm-ss}.db");
            List<string> guardados = [];
            foreach (var fim in new[] { "", "-wal" }.Where(f => File.Exists(arquivo + f)))
            {
                File.Copy(arquivo + fim, como + fim, overwrite: true);
                guardados.Add(como + fim);
            }
            Console.WriteLine("Não deu para ler o banco que estava em uso. Ele foi guardado do jeito que estava.");
            return guardados;
        }
    }

    private static string Copiar(string arquivo, string pasta)
    {
        Directory.CreateDirectory(pasta);
        ApagarPartes(pasta);
        var copia = Path.Combine(pasta, $"rede-solidaria-{DateTime.Now:yyyy-MM-dd-HH-mm-ss}.db");
        // Só ganha o nome de cópia quando termina: uma cópia pela metade tomaria o lugar de uma boa.
        var parte = copia + Parte;
        try
        {
            using var db = Abrir(arquivo, SqliteOpenMode.ReadWrite);
            using var c = db.CreateCommand();
            c.CommandText = "VACUUM INTO $copia";
            c.Parameters.AddWithValue("$copia", parte);
            c.ExecuteNonQuery();
        }
        catch (SqliteException)
        {
            ApagarPartes(pasta);
            throw;
        }
        File.Move(parte, copia, overwrite: true);
        return copia;
    }

    /// <summary>Sobras de uma cópia que parou no meio, como na falta de energia. Têm dados pessoais e ninguém as procuraria.</summary>
    private static void ApagarPartes(string pasta)
    {
        foreach (var sobra in Directory.GetFiles(pasta, $"{Nome}{Parte}*")) File.Delete(sobra);
    }

    private static string? Problema(string copia)
    {
        try
        {
            using var db = Abrir(copia, SqliteOpenMode.ReadOnly);
            using var c = db.CreateCommand();
            c.CommandText = "PRAGMA integrity_check";
            if (c.ExecuteScalar() is not "ok") return "o arquivo está danificado.";
            c.CommandText = "SELECT count(*) FROM sqlite_master WHERE name IN ('Usuarios', 'Lotes', 'Auditoria')";
            return c.ExecuteScalar() is 3L ? null : "o arquivo não é um banco deste sistema.";
        }
        catch (SqliteException) { return "o arquivo está danificado ou não é um banco."; }
    }

    /// <summary>Sem guardar a conexão aberta, para o arquivo ficar livre assim que o comando termina.</summary>
    private static SqliteConnection Abrir(string arquivo, SqliteOpenMode modo)
    {
        var db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = arquivo, Mode = modo, Pooling = false }.ToString());
        db.Open();
        return db;
    }

    private static int Erro(string texto)
    {
        Console.Error.WriteLine(texto);
        return 1;
    }
}
