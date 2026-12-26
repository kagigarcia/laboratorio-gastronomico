using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using RedeSolidaria.Dados;

namespace RedeSolidaria.Dominio;

/// <summary>Regras para criar e guardar senhas. O banco só guarda um resumo que não volta à senha.</summary>
public static class Senhas
{
    public const int Minimo = 10, MinimoCoordenacao = 15;
    private const int Maximo = 200, Variedade = 5;

    /// <summary>220 mil voltas, como a OWASP recomenda para PBKDF2 com SHA-512. Quem copiar o banco demora muito mais para testar cada senha.</summary>
    public static readonly PasswordHasher<Usuario> Hasher = new(Options.Create(new PasswordHasherOptions { IterationCount = 220_000 }));

    /// <summary>Começos comuns em listas de senhas vazadas e o que qualquer pessoa sabe do projeto. Sozinhos, não protegem nada.</summary>
    private static readonly string[] Conhecidas =
    [
        "senha", "password", "passw0rd", "admin", "administrador", "usuario", "mudar", "trocar", "acesso", "entrar", "sistema", "teste", "brasil", "espiritosanto", "vilavelha", "vitoria",
        "flamengo", "corinthians", "palmeiras", "vasco", "saopaulo", "santos", "gremio", "cruzeiro", "fluminense", "botafogo", "jesus", "deus", "teamo", "amor", "familia", "princesa",
        "qwertyuiop", "qwerty", "asdfghjkl", "asdfgh", "zxcvbnm", "1q2w3e4r5t", "1q2w3e", "iloveyou", "welcome", "letmein", "dragon", "monkey", "football",
        "redesolidaria", "rede", "solidaria", "ceetvascocoutinho", "ceet", "coutinho", "laboratorio", "gastronomico", "gastronomia", "cozinha", "secti", "coordenacao", "equipe", "professora", "professor",
    ];

    /// <summary>Confere tamanho e se a senha é fácil de adivinhar: palavras comuns, dados da própria pessoa, sequências e repetições não contam.</summary>
    public static string Validar(string? senha, string nome, string email, Perfil perfil, string campo)
    {
        var minimo = perfil == Perfil.Coordenacao ? MinimoCoordenacao : Minimo;
        if (senha is null || senha.Length < minimo)
            throw new RegraException(perfil == Perfil.Coordenacao ? $"A senha da coordenação precisa ter pelo menos {minimo} caracteres. Uma frase curta funciona bem." : $"A senha precisa ter pelo menos {minimo} caracteres.", campo: campo);
        if (senha.Length > Maximo) throw new RegraException("A senha é longa demais.", campo: campo);
        var resto = Limpar(senha);
        var endereco = email.Split('@', 2);
        var pessoais = nome.Split(' ', StringSplitOptions.RemoveEmptyEntries).Append(nome).Append(email).Concat(endereco).Concat(endereco[0].Split('.', '-', '_')).Select(Limpar).Where(p => p.Length >= 3);
        foreach (var palavra in pessoais.Concat(Conhecidas).OrderByDescending(p => p.Length)) resto = resto.Replace(palavra, "", StringComparison.Ordinal);
        // Do que sobrou, letra repetida conta uma vez e números valem pouco: "senha12345678" fica com quase nada.
        var forca = resto.Where(char.IsLetter).Distinct().Count() + Math.Min(2, resto.Count(char.IsDigit));
        return forca >= Variedade && !Sequencia(resto) ? senha
            : throw new RegraException("Esta senha é fácil de adivinhar. Evite seu nome, o nome do projeto, palavras muito comuns e sequências. Junte três ou quatro palavras que não combinam entre si.", campo: campo);
    }

    /// <summary>Sorteada pelo sistema, com letras que não se confundem ao copiar. Vale só até a pessoa escolher a dela.</summary>
    public static string Provisoria() => string.Join('-', Enumerable.Range(0, 3).Select(_ => Regras.NovoCodigo(4)));

    private static string Limpar(string t) => string.Concat(Regras.ChaveNome(t).Where(char.IsLetterOrDigit));

    private static bool Sequencia(string t) => t.Length > 1 && (t.Zip(t.Skip(1)).All(p => p.Second - p.First == 1) || t.Zip(t.Skip(1)).All(p => p.First - p.Second == 1));
}
