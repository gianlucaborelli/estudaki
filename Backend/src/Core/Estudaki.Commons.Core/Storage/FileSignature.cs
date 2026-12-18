namespace Estudaki.Commons.Core.Storage;

/// <summary>
/// Identifica o tipo real de um arquivo pela assinatura (primeiros bytes), sem confiar no
/// Content-Type nem na extensão enviados pelo cliente.
/// </summary>
public static class FileSignature
{
    public const string Png = "image/png";
    public const string Jpeg = "image/jpeg";
    public const string WebP = "image/webp";
    public const string Pdf = "application/pdf";

    /// <summary>Devolve o content type detectado, ou null quando o formato não é reconhecido.</summary>
    /// <remarks>Lê só o cabeçalho e devolve o stream à posição inicial quando ele permite seek.</remarks>
    public static string? Detect(Stream stream)
    {
        Span<byte> header = stackalloc byte[12];
        var start = stream.CanSeek ? stream.Position : 0;
        var read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
        if (stream.CanSeek)
            stream.Position = start;
        header = header[..read];

        if (header.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
            return Png;
        if (header.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]))
            return Jpeg;
        if (header.Length >= 12 && header[..4].SequenceEqual("RIFF"u8) && header[8..12].SequenceEqual("WEBP"u8))
            return WebP;
        if (header.StartsWith("%PDF-"u8))
            return Pdf;
        return null;
    }
}
