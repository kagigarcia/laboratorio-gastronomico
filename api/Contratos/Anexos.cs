using RedeSolidaria.Dominio;

namespace RedeSolidaria.Contratos;

/// <summary>Arquivo guardado no sistema. O conteúdo é baixado à parte.</summary>
public sealed record AnexoResponse(int Id, string Nome, bool Imagem, int Bytes, DateTimeOffset EnviadoEm, string? EnviadoPor, bool PodeExcluir);

/// <summary>Conteúdo de um anexo.</summary>
public sealed record AnexoArquivo(string Nome, string Formato, byte[] Conteudo);
