using RedeSolidaria.Dominio;

namespace RedeSolidaria.Testes;

public class RegrasTestes
{
    private static readonly string[] Todos = [.. Projeto.Criterios.Select(c => c.Id)];

    [Theory]
    [InlineData(null, 14, "todos os critérios")]
    [InlineData("todos", 13, "somar o peso")]
    public void Triagem_recusa_conta_ou_criterio_errado(string? criterios, int aprovadoKg, string parte)
    {
        var e = Assert.Throws<RegraException>(() => Regras.ValidarTriagem(14_000, criterios is null ? Todos[..4] : Todos, aprovadoKg * 1000, 0, null, Destino.Doacao));
        Assert.Contains(parte, e.Message);
    }

    [Fact]
    public void Triagem_pede_motivo_e_destino()
    {
        Assert.Contains("motivo", Assert.Throws<RegraException>(() => Regras.ValidarTriagem(10, Todos, 9, 1, null, Destino.Doacao)).Message);
        Assert.Contains("destino", Assert.Throws<RegraException>(() => Regras.ValidarTriagem(10, Todos, 10, 0, null, null)).Message);
        Regras.ValidarTriagem(10, [], 0, 10, "mofo", null); // Recusar tudo dispensa critérios e destino.
    }

    [Theory]
    [InlineData(Familia.Conservas, 4.5, null, null, NivelSeguranca.Ok)]
    [InlineData(Familia.Conservas, 4.51, null, null, NivelSeguranca.NaoServir)]
    [InlineData(Familia.Fermentados, null, null, null, NivelSeguranca.Atencao)]
    [InlineData(Familia.Farinhas, null, 10d, null, NivelSeguranca.Ok)]
    [InlineData(Familia.Farinhas, null, 8d, 0.7, NivelSeguranca.NaoServir)]
    [InlineData(Familia.Snacks, null, null, 0.6, NivelSeguranca.Ok)]
    [InlineData(Familia.Molhos, 4.0, null, null, NivelSeguranca.Atencao)]
    public void Seguranca_segue_os_limites(Familia f, double? ph, double? umidade, double? aw, NivelSeguranca nivel) =>
        Assert.Equal(nivel, Regras.AvaliarSeguranca(f, ph, umidade, aw).Nivel);

    [Fact]
    public void Mesma_pessoa_e_mesmo_contato_sao_reconhecidos()
    {
        Assert.Equal(Regras.ChaveNome("  José da SILVA "), Regras.ChaveNome("Jose  da Silva"));
        Assert.Equal(Regras.ChaveContato("+55 (27) 98888-7777"), Regras.ChaveContato("27988887777"));
    }

    [Theory]
    [InlineData("=SOMA(A1)", "'=SOMA(A1)")]
    [InlineData("a;b", "\"a;b\"")]
    [InlineData("diz \"oi\"", "\"diz \"\"oi\"\"\"")]
    public void Planilha_neutraliza_formulas(string entrada, string saida) => Assert.Equal(saida, Regras.CelulaCsv(entrada));

    [Theory]
    [InlineData(2026, 12, 0)]
    [InlineData(2027, 1, 1)]
    [InlineData(2027, 5, 5)]
    [InlineData(2027, 12, 12)]
    [InlineData(2028, 1, 13)]
    public void Mes_do_projeto(int ano, int mes, int esperado) => Assert.Equal(esperado, Projeto.MesDe(new(ano, mes, 15), Projeto.InicioPadrao));

    [Fact]
    public void Peso_aparece_em_quilos_brasileiros() => Assert.Equal("1.012,5 kg", Regras.Kg(1_012_500));
}
