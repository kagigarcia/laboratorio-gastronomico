namespace RedeSolidaria.Dominio;

public sealed record Mes(string Id, string Rotulo, int Ano, int Numero);
public sealed record LinhaCronograma(int N, string Nome, int De, int Ate);
public sealed record Criterio(string Id, string Nome, string Pergunta);
public sealed record FamiliaInfo(string Nome, string Risco, string Controle, string NaoServir);

/// <param name="Libera">Precisa estar concluída antes de a Rede sair do modo de demonstração.</param>
/// <param name="Publica">Quando concluída com um link, aparece no site.</param>
/// <param name="Dica">O que a evidência precisa trazer.</param>
public sealed record Entrega(string Id, string Titulo, int Prazo, int Linha, bool Libera = false, bool Publica = false, string? Dica = null);

/// <summary>Meta em número que a equipe pode aumentar. O valor da proposta não muda: é com ele que o relatório final presta contas.</summary>
public sealed record MetaAjustavel(string Nome, int Proposta);

/// <summary>Números, prazos e textos da proposta aprovada. Os prazos vão de M01 a M12, contados do mês de início.</summary>
public static class Projeto
{
    public const string Nome = "Laboratório de Gastronomia Criativa: Upcycling Alimentar, Rede Solidária e Turismo Cultural Capixaba";
    public const string Instituicao = "CEET Vasco Coutinho";
    public const string Programa = "Programa Centro Técnico Criativo (CTC) 2026/2027 · Eixo 2";

    public const int MetaKg = 100;
    public const int MetaOperacoes = 8;
    public const int MetaPessoas = 30;
    public static readonly IReadOnlyDictionary<string, MetaAjustavel> Ajustaveis = new Dictionary<string, MetaAjustavel>
    {
        ["massa"] = new("Quilos de alimento", MetaKg),
        ["operacoes"] = new("Triagens", MetaOperacoes),
        ["rodadas"] = new("Ensaios", 10),
        ["prototipos"] = new("Protótipos", 5),
        ["oficinas"] = new("Oficinas", 2),
        ["pessoas"] = new("Pessoas nas oficinas", MetaPessoas),
        ["estudantes"] = new("Estudantes", 6),
    };

    /// <summary>Pontos do caminho até a meta de quilos: no máximo seis, sempre com os 100 kg da proposta e a meta da equipe.</summary>
    public static IReadOnlyList<int> Marcos(int alvo)
    {
        var passo = 25;
        while (alvo > passo * 5) passo *= 2;
        return [.. Enumerable.Range(1, alvo / passo).Select(i => i * passo).Append(MetaKg).Append(alvo).Distinct().Order()];
    }

    /// <summary>Horas, a partir do horário da oficina, para lançar no sistema o que foi feito no papel.</summary>
    public const int HorasParaLancar = 72;
    /// <summary>Data do texto do aviso de privacidade (web/src/publico/Privacidade.tsx). Mudou o texto, mude a data: ela fica guardada com cada autorização.</summary>
    public const string VersaoAviso = "2026-12-26";
    /// <summary>Partes do aviso em que a escola pode escrever, para cada público, por que a lei permite e até quando guarda.</summary>
    public static readonly IReadOnlyList<string> Publicos = ["doador", "oficina", "menor", "receita", "estudante", "instituicao", "quem-faz", "equipe"];
    public const double PhMaximo = 4.5;
    public const double UmidadeMaxima = 10;
    public const double AtividadeAguaMaxima = 0.60;

    /// <summary>Mês de início enquanto a coordenação não escolhe outro em Ajustes.</summary>
    public static readonly DateOnly InicioPadrao = new(2027, 1, 1);
    private static readonly string[] Rotulos = ["jan", "fev", "mar", "abr", "mai", "jun", "jul", "ago", "set", "out", "nov", "dez"];

    public static IReadOnlyList<Mes> Meses(DateOnly inicio) => [.. Enumerable.Range(0, 12).Select(i =>
    {
        var d = inicio.AddMonths(i);
        return new Mes($"M{i + 1:00}", Rotulos[d.Month - 1], d.Year, d.Month);
    })];

    /// <summary>Mês do projeto (1 a 12); 0 antes do início e 13 depois do fim.</summary>
    public static int MesDe(DateOnly data, DateOnly inicio) =>
        Math.Clamp((data.Year - inicio.Year) * 12 + data.Month - inicio.Month + 1, 0, 13);

    public static readonly IReadOnlyList<LinhaCronograma> Cronograma =
    [
        new(1, "Diagnóstico e organização", 1, 2),
        new(2, "Mapeamento e anuências", 1, 3),
        new(3, "Protocolos de segurança", 1, 3),
        new(4, "Piloto digital gratuito", 2, 5),
        new(5, "Triagens e destinos rastreáveis", 3, 10),
        new(6, "Ensaios e cinco protótipos", 3, 8),
        new(7, "Roteiro cultural educativo", 5, 10),
        new(8, "Formação e oficinas", 5, 11),
        new(9, "E-book e mostra de resultados", 8, 12),
        new(10, "Monitoramento e relatórios", 1, 12),
    ];

    public static readonly IReadOnlyDictionary<int, string> Metas = new Dictionary<int, string>
    {
        [1] = "Rede Solidária gratuita e rastreável",
        [2] = "Produtos e controles técnicos",
        [3] = "Difusão e cultura alimentar",
        [4] = "Estudantes e comunidade",
    };

    public static readonly IReadOnlyList<Entrega> Entregas =
    [
        new("autorizacao", "Autorização institucional e confirmação do laboratório", 2, 1, Libera: true),
        new("diagnostico", "Diagnóstico dos fluxos de excedentes", 2, 1),
        new("inventario", "Inventário de espaço, equipamentos e materiais", 2, 1),
        new("pop_triagem", "Procedimento operacional de triagem e ficha de recebimento", 3, 3, Libera: true),
        new("matriz_riscos", "Matriz de riscos", 3, 3),
        new("termo_dados", "Termo de acesso aos dados assinado pela equipe", 5, 4, Libera: true,
            Dica: "Junte as folhas de proteção de dados, conferidas com o encarregado da SECTI: usos dos dados, o que fazer em um vazamento e riscos. Os rascunhos estão na pasta docs/privacidade do projeto; as versões assinadas podem ficar em Projeto > Pendências."),
        new("teste_fluxo", "Teste do fluxo com dados simulados, validado pela equipe", 5, 4, Libera: true),
        new("piloto_digital", "Piloto digital testado e documentado (guia de uso)", 5, 4),
        new("relatorio_testes", "Relatório de testes dos ensaios", 8, 6),
        new("relatorio_viabilidade", "Relatório de viabilidade e riscos dos protótipos", 8, 6),
        new("roteiro", "Roteiro gastronômico-cultural educativo", 10, 7, Publica: true),
        new("ebook", "E-book gratuito com QR Code e referências", 11, 9, Publica: true),
        new("mostra", "Mostra institucional dos resultados", 11, 9),
        new("avaliacao", "Avaliação breve de aprendizagem", 11, 8),
        new("relatorio_final", "Relatório técnico final", 12, 10),
    ];

    public static readonly IReadOnlyList<Criterio> Criterios =
    [
        new("origem", "Origem identificável", "Sabemos de onde veio?"),
        new("integridade", "Integridade", "Está firme, sem mofo nem podridão?"),
        new("conservacao", "Conservação e temperatura", "Foi guardado em lugar e temperatura adequados?"),
        new("higiene", "Higiene da embalagem", "A caixa ou embalagem está limpa?"),
        new("transporte", "Transporte adequado", "Veio protegido e em transporte limpo?"),
    ];

    public static readonly IReadOnlyDictionary<Familia, FamiliaInfo> Familias = new Dictionary<Familia, FamiliaInfo>
    {
        [Familia.Farinhas] = new("Farinhas", "Contaminação que sobrevive à secagem; bolor por umidade residual.",
            "Higienizar antes de secar; secar até 8% a 10% de umidade; embalar seco e fechado.", "Umidade alta, grumos, mofo ou odor."),
        [Familia.Conservas] = new("Conservas", "Clostridium botulinum em meio sem oxigênio e pouco ácido.",
            "Acidificar até pH de equilíbrio de no máximo 4,5 e medir cada lote. Hortaliça sem acidificação não vai para banho-maria.",
            "pH não medido ou acima de 4,5; tampa estufada, vazamento ou odor alterado."),
        [Familia.Fermentados] = new("Fermentados", "Fermentação que não acidifica e deterioração.",
            "Sal entre 2% e 3% do peso; fermentar entre 18 e 24 °C; acompanhar o pH até 4,5 ou menos.", "Mofo, amolecimento, odor pútrido ou pH acima de 4,5."),
        [Familia.Molhos] = new("Molhos", "Tempo e temperatura, se não forem acidificados.",
            "Sem acidificação validada, tratar como preparação de consumo imediato ou refrigerada (RDC nº 216/2004).", "Fora da refrigeração ou do prazo definido."),
        [Familia.Snacks] = new("Snacks desidratados", "Contaminação que sobrevive à secagem; bolor por umidade residual.",
            "Higienizar antes de secar; umidade final de 8% a 10% ou, com medidor, atividade de água até 0,60.", "Umidade alta, grumos, mofo ou odor."),
    };
}
