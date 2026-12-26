using RedeSolidaria.Dominio;

namespace RedeSolidaria.Testes;

public class MetasTestes
{
    [Theory]
    [InlineData(100, "25 50 75 100")]
    [InlineData(120, "25 50 75 100 120")]
    [InlineData(250, "50 100 150 200 250")]
    [InlineData(1_000, "100 200 400 600 800 1000")]
    public void Caminho_tem_poucos_pontos_e_sempre_a_meta_da_proposta(int alvo, string pontos) => Assert.Equal(pontos, string.Join(' ', Projeto.Marcos(alvo)));

    [Fact]
    public void Nenhuma_meta_gera_mais_de_seis_pontos()
    {
        for (var alvo = 100; alvo <= 100_000; alvo += 7) Assert.InRange(Projeto.Marcos(alvo).Count, 3, 6);
    }
}
