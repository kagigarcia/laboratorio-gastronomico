namespace RedeSolidaria.Dominio;

/// <summary>Dados de quem participa, conferidos do mesmo jeito no site, na chamada e na correção.</summary>
/// <param name="Contato">De menor de 18 anos basta o contato do responsável: não se pede mais do que o necessário.</param>
public sealed record DadosDaInscricao(string Nome, string Chave, string? Contato, bool Menor, string? Responsavel, string? ContatoResponsavel)
{
    /// <param name="obrigatorio">No site o contato é a única forma de avisar uma mudança. Na chamada, a pessoa já está na frente da equipe.</param>
    /// <param name="semResponsavel">Os contatos da oficina já foram apagados no prazo: corrigir o nome não pode exigir o responsável de novo.</param>
    public static DadosDaInscricao Ler(string? nome, string? contato, bool? menor, string? responsavel, string? contatoResponsavel, bool obrigatorio, bool semResponsavel = false)
    {
        if (menor is not { } m) throw new RegraException("Diga se a pessoa tem 18 anos ou mais.", campo: "menor");
        var completo = Regras.Texto(nome, "nome", "Nome completo", 120);
        if (!completo.Contains(' ')) throw new RegraException("Nome completo: escreva nome e sobrenome.", campo: "nome");
        var chave = Regras.ChaveNome(completo);
        var c = (obrigatorio && !m) || !string.IsNullOrWhiteSpace(contato) ? Regras.Contato(contato) : null;
        if (!m) return new(completo, chave, c, false, null, null);
        var quem = semResponsavel && string.IsNullOrWhiteSpace(responsavel) ? null : Regras.Texto(responsavel, "responsavel", "Responsável que autoriza", 120);
        if (quem is not null && Regras.ChaveNome(quem) == chave) throw new RegraException("O responsável precisa ser outra pessoa: mãe, pai ou responsável legal.", campo: "responsavel");
        return new(completo, chave, c, true, quem, obrigatorio || !string.IsNullOrWhiteSpace(contatoResponsavel) ? Regras.Contato(contatoResponsavel, "contatoResponsavel", "Contato do responsável") : null);
    }
}
