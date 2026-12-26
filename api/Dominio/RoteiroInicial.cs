namespace RedeSolidaria.Dominio;

/// <summary>Texto de partida de uma parada do roteiro.</summary>
public sealed record ParadaModelo(
    string Ingrediente, string Regiao, string OndeProduz, string NaCozinha, Familia Familia, string Tecnica, string Cultura, string Fontes, string? Pendencia = null);

/// <summary>
/// Cinco paradas prontas para a equipe revisar, do sul ao norte do Estado. Cada afirmação sobre produção e cultura tem a fonte citada ao lado.
/// O que não tem fonte fica escrito em Pendencia, e a parada só vai para o site depois de resolvida.
/// </summary>
public static class RoteiroInicial
{
    private const string Olericultura = "Governo do Espírito Santo, olericultura capixaba, dados de 2024 | https://www.es.gov.br/Noticia/muito-alem-da-horta-olericultura-capixaba-alia-diversidade-concentracao-e-especializacao-produtiva";

    public static readonly IReadOnlyList<ParadaModelo> Paradas =
    [
        new("Banana", "Alfredo Chaves e Iconha, no sul do Estado",
            "Cerca de 75 municípios capixabas plantam banana, principalmente dos grupos prata, da-terra e nanica. Alfredo Chaves foi o que mais colheu em 2022: 44,8 mil toneladas.",
            "A banana-da-terra madura vira moquequinha, servida no mesmo almoço da moqueca capixaba.",
            Familia.Farinhas,
            "A fruta pequena ou manchada na casca é higienizada, fatiada, seca até 8% a 10% de umidade e moída. A farinha entra em pães e bolos.",
            "A moquequinha de banana-da-terra está entre os pratos capixabas que a Prefeitura de Vila Velha, cidade da nossa escola, recomenda provar.",
            "Governo do Espírito Santo, produção de banana, dados de 2022 | https://www.es.gov.br/Noticia/banana-esta-entre-as-culturas-mais-cultivadas-no-espirito-santo\n" +
            "Prefeitura de Vila Velha, pratos da gastronomia capixaba | https://www.vilavelha.es.gov.br/noticias/2018/01/pratos-da-gastronomia-capixaba-que-voce-tem-que-provar-18827"),
        new("Inhame", "São Bento de Urânia, em Alfredo Chaves",
            "A região do inhame tem indicação geográfica registrada no INPI e reúne seis municípios: Alfredo Chaves, Domingos Martins, Marechal Floriano, Vargem Alta, Venda Nova do Imigrante e Castelo. Em 2017, eram cerca de 600 famílias e 40 mil toneladas por ano.",
            "Vai à mesa sempre cozido: em sopas, purês e pães.",
            Familia.Snacks,
            "O inhame torto ou miúdo é cozido, cortado em fatias finas, temperado e seco até 8% a 10% de umidade. Vira um chip que não precisa de fritura.",
            "Alfredo Chaves é a Capital Nacional do Inhame, título dado por lei federal em 2019. Todo ano, São Bento de Urânia faz a Festa do Inhame.",
            "Governo do Espírito Santo, capital nacional do inhame | https://www.es.gov.br/Noticia/municipios-capixabas-se-tornam-capital-nacional-do-inhame\n" +
            "A Gazeta, Alfredo Chaves e a Lei 13.924 de 2019 | https://www.agazeta.com.br/es/agro/alfredo-chaves-e-oficialmente-a-capital-nacional-do-inhame-1219"),
        new("Tomate", "Afonso Cláudio e Domingos Martins, na serra",
            "O Espírito Santo colheu 159,9 mil toneladas em 2024. Afonso Cláudio (23,4 mil) e Domingos Martins (22,8 mil) foram os que mais produziram.",
            "Entra na moqueca capixaba com peixe, coentro e urucum, na panela de barro. A receita daqui não leva dendê nem leite de coco.",
            Familia.Molhos,
            "O tomate muito maduro, aprovado na triagem, vira molho. Sem acidez medida, ele é servido na hora ou vai para a geladeira.",
            "A moqueca capixaba é comida típica do Estado por lei, e Vitória comemora o dia dela em 30 de setembro. A panela vem das Paneleiras de Goiabeiras, que moldam o barro do Vale do Mulembá com as mãos, sem torno, e queimam as peças a céu aberto. O ofício foi o primeiro inscrito no Livro de Registro dos Saberes do Iphan, em 2002.",
            Olericultura + "\n" +
            "Governo do Espírito Santo, culinária capixaba | https://www.es.gov.br/cultura/culinaria-capixaba\n" +
            "Secretaria de Turismo do Espírito Santo, Dia da Moqueca | https://setur.es.gov.br/segunda-feira-30-e-dia-especial-para-a-moquec\n" +
            "Iphan, Ofício das Paneleiras de Goiabeiras | https://bcr.iphan.gov.br/bens-culturais/oficio-das-paneleiras-de-goiabeiras/"),
        new("Chuchu", "Santa Maria de Jetibá, na serra",
            "De cada 100 chuchus capixabas, 97 saem de Santa Maria de Jetibá. O Estado colheu 198,1 mil toneladas em 2024.",
            "Suave e firme, entra em refogados, sopas e saladas e pega bem o gosto do tempero.",
            Familia.Conservas,
            "O chuchu torto é cortado e vira picles em vinagre. A equipe mede cada lote: o pH precisa ficar em 4,5 ou menos.",
            "Na comunidade de Recreio, o cultivo passa pela família: há produtor que segue a lavoura começada pela avó e continuada pela mãe.",
            Olericultura + "\n" +
            "Governo do Espírito Santo, chuchu em Santa Maria de Jetibá, 2015 | https://www.es.gov.br/Noticia/santa-maria-de-jetiba-e-destaque-nacional-na-producao-de-chuchu"),
        new("Mamão", "Linhares, Pinheiros e São Mateus, no norte",
            "O Espírito Santo é o maior produtor e exportador de mamão do Brasil: 426 mil toneladas em 2022, mais de um terço da produção do país. Em 2023, a fruta foi para 37 países.",
            "Maduro, vai à mesa ao natural, em vitaminas e doces.",
            Familia.Snacks,
            "O mamão com marca na casca é higienizado, fatiado e seco até 8% a 10% de umidade. Vira um lanche doce, sem adição de açúcar.",
            "O norte do Estado leva a agricultura capixaba para fora do país pelo mamão.",
            "Governo do Espírito Santo, produção e exportação de mamão | https://www.es.gov.br/Noticia/espirito-santo-e-o-maior-produtor-e-exportador-de-mamao-do-brasil",
            "Falta uma fonte sobre o mamão na cozinha capixaba. Converse com quem produz ou com a Secretaria de Turismo, complete a história e apague este aviso."),
    ];
}
