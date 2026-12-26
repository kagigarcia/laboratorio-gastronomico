using System.Buffers.Binary;

namespace RedeSolidaria.Dominio;

/// <summary>
/// Retira das fotos o que a câmera grava escondido: lugar, data, aparelho e nome de quem fotografou. A imagem em si não muda.
/// O navegador já faz isso antes de enviar; aqui é a garantia de que nada passa.
/// </summary>
public static class Imagens
{
    private const int LadoMaximo = 12_000;
    private const long PontosMaximos = 50_000_000;

    public static byte[] Limpar(byte[] b, string formato)
    {
        try
        {
            var (limpa, largura, altura) = formato switch { "image/jpeg" => Jpeg(b), "image/png" => Png(b), _ => WebP(b) };
            if (largura == 0 || altura == 0) throw Danificada();
            if (largura > LadoMaximo || altura > LadoMaximo || (long)largura * altura > PontosMaximos) throw new RegraException("A foto tem pontos demais. Diminua o tamanho dela e tente de novo.", 415, "arquivo");
            return limpa;
        }
        catch (Exception e) when (e is IndexOutOfRangeException or ArgumentException) { throw Danificada(); }
    }

    private static RegraException Danificada() => new("Não deu para ler esta foto. Tire outra ou salve de novo como JPG.", 415, "arquivo");

    /// <summary>Fica o que a imagem precisa para aparecer: cabeçalho JFIF (E0), perfil de cor (E2) e ajuste de cor da Adobe (EE).</summary>
    private static (byte[], int, int) Jpeg(byte[] b)
    {
        using var saida = new MemoryStream(b.Length);
        saida.Write(b, 0, 2);
        var (i, largura, altura) = (2, 0, 0);
        while (true)
        {
            while (b[i] != 0xFF) i++;
            while (b[i] == 0xFF) i++;
            var marca = b[i++];
            if (marca == 0xD9) // Fim da imagem. O que vier depois, como o vídeo das "fotos com movimento", fica de fora.
            {
                saida.Write([0xFF, 0xD9]);
                return (saida.ToArray(), largura, altura);
            }
            var tamanho = BinaryPrimitives.ReadUInt16BigEndian(b.AsSpan(i));
            var bloco = b.AsSpan(i, tamanho);
            if (marca is >= 0xC0 and <= 0xCF and not (0xC4 or 0xC8 or 0xCC)) (altura, largura) = (BinaryPrimitives.ReadUInt16BigEndian(bloco[3..]), BinaryPrimitives.ReadUInt16BigEndian(bloco[5..]));
            var necessario = marca is not (0xFE or >= 0xE0 and <= 0xEF) || marca is 0xE0 or 0xEE || (marca == 0xE2 && bloco[2..].StartsWith("ICC_PROFILE"u8));
            if (necessario)
            {
                saida.Write([0xFF, marca]);
                saida.Write(bloco);
            }
            i += tamanho;
            if (marca != 0xDA) continue;
            // Depois deste marcador vêm os pontos da imagem, até outro marcador de verdade (FF00 e FFD0 a FFD7 fazem parte dos pontos).
            var inicio = i;
            while (b[i] != 0xFF || b[i + 1] is 0x00 or 0xFF or >= 0xD0 and <= 0xD7) i++;
            saida.Write(b, inicio, i - inicio);
        }
    }

    private static readonly HashSet<string> BlocosPng = ["IHDR", "PLTE", "IDAT", "IEND", "tRNS", "gAMA", "cHRM", "sRGB", "iCCP", "sBIT", "bKGD", "pHYs", "acTL", "fcTL", "fdAT"];

    private static (byte[], int, int) Png(byte[] b)
    {
        using var saida = new MemoryStream(b.Length);
        saida.Write(b, 0, 8);
        var (largura, altura) = ((int)Math.Min(int.MaxValue, BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(16))), (int)Math.Min(int.MaxValue, BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(20))));
        for (var i = 8; ;)
        {
            var total = checked((int)Math.Min(int.MaxValue - 12, BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(i)))) + 12;
            var tipo = System.Text.Encoding.ASCII.GetString(b, i + 4, 4);
            if (BlocosPng.Contains(tipo)) saida.Write(b.AsSpan(i, total));
            if (tipo == "IEND") return (saida.ToArray(), largura, altura);
            i += total;
        }
    }

    private static (byte[], int, int) WebP(byte[] b)
    {
        using var saida = new MemoryStream(b.Length);
        saida.Write(b, 0, 12);
        var (largura, altura) = (0, 0);
        for (var i = 12; i + 8 <= b.Length;)
        {
            var tipo = System.Text.Encoding.ASCII.GetString(b, i, 4);
            var tamanho = (int)Math.Min(int.MaxValue - 16, BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(i + 4)));
            var total = 8 + tamanho + (tamanho & 1);
            var bloco = b.AsSpan(i, Math.Min(total, b.Length - i)).ToArray();
            var d = bloco.AsSpan(8);
            if (tipo == "VP8X")
            {
                bloco[8] &= 0xF3; // Avisa que não há mais EXIF nem XMP.
                (largura, altura) = (1 + d[4] + (d[5] << 8) + (d[6] << 16), 1 + d[7] + (d[8] << 8) + (d[9] << 16));
            }
            else if (tipo == "VP8 " && largura == 0) (largura, altura) = (BinaryPrimitives.ReadUInt16LittleEndian(d[6..]) & 0x3FFF, BinaryPrimitives.ReadUInt16LittleEndian(d[8..]) & 0x3FFF);
            else if (tipo == "VP8L" && largura == 0)
            {
                var n = BinaryPrimitives.ReadUInt32LittleEndian(d[1..]);
                (largura, altura) = ((int)(n & 0x3FFF) + 1, (int)(n >> 14 & 0x3FFF) + 1);
            }
            if (tipo is "VP8X" or "VP8 " or "VP8L" or "ALPH" or "ANIM" or "ANMF" or "ICCP") saida.Write(bloco);
            i += total;
        }
        var limpa = saida.ToArray();
        BinaryPrimitives.WriteUInt32LittleEndian(limpa.AsSpan(4), (uint)limpa.Length - 8);
        return (limpa, largura, altura);
    }
}
