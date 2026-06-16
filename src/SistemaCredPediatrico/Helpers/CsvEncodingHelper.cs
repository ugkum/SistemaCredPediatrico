using System.Text;

namespace SistemaCredPediatrico.Helpers;

/// <summary>
/// Codificación de tramas CSV HIS/MINSA (Perú): ANSI Windows-1252 sin BOM, ocasional UTF-8 con BOM.
/// </summary>
public static class CsvEncodingHelper
{
    /// <summary>auto | utf-8 | windows-1252</summary>
    public static string Modo { get; set; } = "auto";

    private static Encoding? _win1252;

    public static void RegisterCodePages()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        _win1252 = Encoding.GetEncoding(1252);
    }

    public static Stream EnsureSeekable(Stream stream)
    {
        if (stream.CanSeek) return stream;
        var ms = new MemoryStream();
        stream.CopyTo(ms);
        ms.Position = 0;
        return ms;
    }

    public static Encoding ResolveEncoding(Stream stream)
    {
        var forced = (Modo ?? "auto").Trim().ToLowerInvariant();
        if (forced is "utf-8" or "utf8")
            return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        if (forced is "windows-1252" or "win1252" or "latin1" or "ansi")
            return Win1252;

        if (!stream.CanSeek)
            throw new InvalidOperationException("El stream debe ser seekable para detectar codificación.");

        var pos = stream.Position;
        var sampleLen = (int)Math.Min(16384, stream.Length - pos);
        var sample = new byte[sampleLen];
        var read = stream.Read(sample, 0, sampleLen);
        stream.Position = pos;

        if (read >= 3 && sample[0] == 0xEF && sample[1] == 0xBB && sample[2] == 0xBF)
            return new UTF8Encoding(false);

        if (read >= 2 && sample[0] == 0xFF && sample[1] == 0xFE)
            return Encoding.Unicode;

        if (read >= 2 && sample[0] == 0xFE && sample[1] == 0xFF)
            return Encoding.BigEndianUnicode;

        if (read > 0 && EsUtf8Valido(sample, read))
            return new UTF8Encoding(false);

        return Win1252;
    }

    private static Encoding Win1252 =>
        _win1252 ?? throw new InvalidOperationException(
            "Registre CodePages con CsvEncodingHelper.RegisterCodePages() al iniciar la aplicación.");

    private static bool EsUtf8Valido(byte[] bytes, int length)
    {
        var i = 0;
        while (i < length)
        {
            var b = bytes[i];
            if (b <= 0x7F)
            {
                i++;
                continue;
            }

            int extra;
            if ((b & 0xE0) == 0xC0) extra = 1;
            else if ((b & 0xF0) == 0xE0) extra = 2;
            else if ((b & 0xF8) == 0xF0) extra = 3;
            else return false;

            if (i + extra >= length) return false;
            for (var j = 1; j <= extra; j++)
            {
                if ((bytes[i + j] & 0xC0) != 0x80) return false;
            }
            i += extra + 1;
        }
        return true;
    }
}
