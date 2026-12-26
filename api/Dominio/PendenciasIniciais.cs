using RedeSolidaria.Dados;

namespace RedeSolidaria.Dominio;

/// <summary>Sugestão para começar. Diz o que perguntar e a quem, nunca a resposta: ela é da escola. Tudo pode ser editado ou excluído.</summary>
internal static class PendenciasIniciais
{
    private const string Escola = "Escola, com o encarregado de dados da SECTI", Equipe = "Coordenação do projeto";

    public static Pendencia[] Criar() =>
    [
        Nova("Definir quem responde pelos dados e o encarregado", Escola, "Escreva o cargo ou setor em Ajustes, no aviso de privacidade. O encarregado do Estado está na página da SECTI.", trava: true),
        Nova("Definir por que a lei permite usar os dados", Escola, "Órgão público costuma começar avaliando a execução de políticas públicas (LGPD, arts. 7º, III, e 23). Para menores de 18 anos, veja também o art. 14. A resposta vai em Ajustes e pode ser diferente para cada público.", trava: true),
        Nova("Definir por quanto tempo guardar os dados", "Escola, SECTI e arquivo público", "Vale para os contatos das oficinas e para o que fica depois do fim do projeto. Documento público só é eliminado com autorização do arquivo público (Lei nº 8.159/1991, art. 9º). A resposta vai em Ajustes.", trava: true),
        Nova("Aprovar os documentos de privacidade", Escola, "Os quatro rascunhos estão na pasta docs/privacidade do projeto. Anexe aqui as versões assinadas.", trava: true),
        Nova("Ligar a criptografia do disco", Equipe, "Vale para o computador do projeto e para os pendrives de cópia. Quem tem o arquivo do banco consegue ler os dados.", trava: true),
        Nova("Guardar cópias em outro lugar e testar a volta", Equipe, "Anote onde ficam, quem faz e em qual dia. Restaure uma cópia uma vez, para ter certeza de que funciona.", trava: true),
        Nova("Definir a idade mínima das oficinas", "Escola", "O número vai em Ajustes. A partir daí, a inscrição de menor pede essa confirmação."),
        Nova("Perguntar ao comitê de ética", "Escola", "O questionário das oficinas e as provas de sabor precisam de parecer? Veja a Resolução CNS nº 510/2016 e a Lei nº 14.874/2024. Até a resposta, trate os números como avaliação educativa."),
        Nova("Definir como conferir quem pede os próprios dados", Escola, "Antes de mostrar, corrigir ou apagar, é preciso saber se o pedido é da própria pessoa ou de quem responde por ela."),
        Nova("Conferir as regras para crianças e adolescentes na internet", Escola, "A Lei nº 15.211/2025, o ECA Digital, vale desde março de 2026. Veja se ela pede algo a mais deste site."),
        Nova("Escolher onde o site vai ficar", "Escola e SECTI", "Anote a empresa, o país, o contrato, o endereço e quem guarda os registros de acesso por seis meses."),
    ];

    private static Pendencia Nova(string titulo, string quem, string detalhe, bool trava = false) => new() { Titulo = titulo, QuemDecide = quem, Detalhe = detalhe, Trava = trava };
}
