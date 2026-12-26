namespace RedeSolidaria.Dominio;

/// <summary>
/// Regra dos questionários sem nome. O resultado só aparece com três respostas ou mais e depois que não chega mais nenhuma.
/// Antes disso, quem olhasse a tela antes e depois de uma pessoa responder descobriria, pela diferença, o que ela marcou.
/// </summary>
public static class Anonimato
{
    public const int Minimo = 3;

    public static bool Mostra(int respostas, bool encerrado) => encerrado && respostas >= Minimo;
}
