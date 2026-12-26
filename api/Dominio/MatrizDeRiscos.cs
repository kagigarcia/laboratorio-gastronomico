using RedeSolidaria.Dados;

namespace RedeSolidaria.Dominio;

/// <summary>Riscos e respostas descritos na proposta e no embasamento. Probabilidade e impacto são um ponto de partida, para a equipe discutir.</summary>
internal static class MatrizDeRiscos
{
    public static IEnumerable<Risco> Inicial() =>
    [
        Novo("Poucos feirantes e produtores aderirem.", NivelRisco.Medio, NivelRisco.Alto, "Procurar outras feiras e a agricultura familiar, sempre com anuência. Ensaiar com alimento comprado, fora da conta dos 100 kg."),
        Novo("Faltar instituição receptora apta ou profissional habilitado.", NivelRisco.Medio, NivelRisco.Alto, "Sem os dois, não há doação. A Rede segue em teste e os ensaios continuam na cozinha."),
        Novo("Alimento impróprio passar pela triagem.", NivelRisco.Baixo, NivelRisco.Alto, "Responder às cinco perguntas, pesar o que foi separado e registrar a recusa. Na dúvida, não segue."),
        Novo("Conserva ou fermentado sem acidez suficiente.", NivelRisco.Baixo, NivelRisco.Alto, "Medir o pH de cada lote. Acima de 4,5, não servir nem guardar."),
        Novo("Farinha ou snack com umidade alta.", NivelRisco.Medio, NivelRisco.Medio, "Secar até 8% a 10% de umidade e embalar seco e fechado. Com grumos, mofo ou odor, descartar."),
        Novo("Faltar equipamento na cozinha.", NivelRisco.Medio, NivelRisco.Medio, "Trocar a preparação por outra das cinco famílias. Não depender de compra que ainda não foi aprovada."),
        Novo("Faltar transporte ou autorização para retirar.", NivelRisco.Medio, NivelRisco.Medio, "Remarcar a retirada. Nunca buscar de improviso."),
        Novo("Dado pessoal ser exposto.", NivelRisco.Baixo, NivelRisco.Alto, "Pedir só o necessário, apagar os contatos depois do uso e conferir o histórico do sistema."),
    ];

    private static Risco Novo(string descricao, NivelRisco probabilidade, NivelRisco impacto, string resposta) =>
        new() { Descricao = descricao, Probabilidade = probabilidade, Impacto = impacto, Resposta = resposta };
}
