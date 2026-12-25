namespace RedeSolidaria.Dominio;

/// <param name="Certa">Posição da resposta certa. Nunca sai do servidor antes de a pessoa responder.</param>
public sealed record Pergunta(string Id, string Texto, IReadOnlyList<string> Opcoes, int Certa, string Porque);

/// <summary>
/// Questionário breve das oficinas, igual antes e depois. A proposta pede perguntas sobre rendimento, boas práticas e registro.
/// Ao trocar o sentido de uma pergunta, use um Id novo: as respostas antigas são guardadas pelo Id.
/// </summary>
public static class Questionario
{
    private const string NaoSei = "Não sei";

    public static readonly IReadOnlyList<Pergunta> Perguntas =
    [
        new("rendimento", "Você comprou 1 kg de cenoura. Depois de limpar e descascar, ficou com 800 g. Quanto foi a perda de preparo?",
            ["800 g", "200 g", "1.800 g", NaoSei], 1, "1.000 g menos 800 g são 200 g. Cascas e pontas limpas ainda podem virar caldo ou farinha."),
        new("higiene", "Como preparar folhas que vão ser comidas cruas?",
            ["Passar uma água rápida", "Deixar de molho só no vinagre", "Lavar em água corrente, deixar 10 minutos em água clorada e enxaguar", NaoSei], 2,
            "Água corrente tira a sujeira; a água clorada a 200 ppm, com produto próprio para alimentos, reduz os micróbios."),
        new("aparencia", "Uma cenoura torta, firme, sem mofo e com origem conhecida pode ir para o prato?",
            ["Pode, depois de higienizar", "Não, só serve para compostagem", "Só se cozinhar por uma hora", NaoSei], 0, "O formato não muda a segurança. O que importa é estar firme, limpa e ter origem conhecida."),
        new("descarte", "O tomate está mole, com mofo e cheiro estranho. O que fazer?",
            ["Cortar a parte feia e usar o resto", "Cozinhar bem e servir", "Não usar", NaoSei], 2, "Mofo e podridão se espalham por dentro. Cozinhar não garante segurança."),
        new("ph", "Uma conserva de legumes ficou com pH 4,8. Ela pode ficar guardada fora da geladeira?",
            ["Não, o limite é pH 4,5", "Sim, toda conserva dura meses", "Sim, se o vidro estiver bem fechado", NaoSei], 0, "Acima de pH 4,5, a bactéria do botulismo pode crescer no vidro fechado."),
        new("registro", "Para que serve anotar a data, o peso e a origem de cada alimento?",
            ["Para definir o preço de venda", "Para saber de onde veio e quanto foi aproveitado", "Não é preciso anotar", NaoSei], 1, "Sem registro não dá para saber a origem nem provar quanto foi aproveitado."),
    ];
}
