using System.Globalization;
using System.Text;
using CsvHelper;
using CsvHelper.Configuration;

namespace SistemaCredPediatrico.Helpers;

public static class HisCsvReader
{
    public static IReadOnlyList<string> LeerEncabezados(Stream stream)
    {
        stream = CsvEncodingHelper.EnsureSeekable(stream);
        var encoding = CsvEncodingHelper.ResolveEncoding(stream);
        stream.Position = 0;

        using var reader = new StreamReader(
            stream,
            encoding,
            detectEncodingFromByteOrderMarks: false,
            bufferSize: 65536,
            leaveOpen: true);

        var config = CrearConfiguracion(stream, encoding);
        stream.Position = 0;

        using var csv = new CsvReader(reader, config);
        csv.Read();
        csv.ReadHeader();
        return NormalizarEncabezados(csv.HeaderRecord);
    }

    public static IEnumerable<Dictionary<string, string>> LeerFilas(Stream stream)
    {
        stream = CsvEncodingHelper.EnsureSeekable(stream);
        var encoding = CsvEncodingHelper.ResolveEncoding(stream);
        stream.Position = 0;

        using var reader = new StreamReader(
            stream,
            encoding,
            detectEncodingFromByteOrderMarks: false,
            bufferSize: 65536,
            leaveOpen: true);

        var config = CrearConfiguracion(stream, encoding);
        stream.Position = 0;

        using var csv = new CsvReader(reader, config);
        csv.Read();
        csv.ReadHeader();
        var headers = NormalizarEncabezados(csv.HeaderRecord);

        while (csv.Read())
        {
            var row = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < headers.Length; i++)
                row[headers[i]] = csv.GetField(i) ?? string.Empty;
            yield return row;
        }
    }

    private static CsvConfiguration CrearConfiguracion(Stream stream, Encoding encoding)
    {
        var delimiter = DetectarDelimitador(stream, encoding);
        return new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            Delimiter = delimiter.ToString(),
            MissingFieldFound = null,
            BadDataFound = null,
            TrimOptions = TrimOptions.Trim
        };
    }

    private static char DetectarDelimitador(Stream stream, Encoding encoding)
    {
        var pos = stream.Position;
        using var reader = new StreamReader(stream, encoding, detectEncodingFromByteOrderMarks: false, bufferSize: 4096, leaveOpen: true);
        var line = reader.ReadLine() ?? string.Empty;
        stream.Position = pos;

        var tabs = line.Count(c => c == '\t');
        var semicolons = line.Count(c => c == ';');
        var commas = line.Count(c => c == ',');
        if (tabs > semicolons && tabs > commas) return '\t';
        if (semicolons > commas) return ';';
        return ',';
    }

    private static string[] NormalizarEncabezados(string[]? headers) =>
        (headers ?? Array.Empty<string>())
            .Select(h => h.Trim().TrimStart('\uFEFF'))
            .Where(h => !string.IsNullOrEmpty(h))
            .ToArray();

    public static string Obtener(Dictionary<string, string> row, params string[] keys)
    {
        var raw = ObtenerValor(row, keys);
        return string.IsNullOrEmpty(raw) ? string.Empty : TextSanitizer.Limpiar(raw);
    }

    /// <summary>Valor crudo de celda (sin sanitizar), con alias de columna flexible.</summary>
    public static string ObtenerValor(Dictionary<string, string> row, params string[] keys)
    {
        foreach (var k in keys)
        {
            if (row.TryGetValue(k, out var v) && !string.IsNullOrWhiteSpace(v))
                return v.Trim().Trim('"');
        }

        foreach (var k in keys)
        {
            var objetivo = NormalizarNombreColumna(k);
            foreach (var (col, val) in row)
            {
                if (string.IsNullOrWhiteSpace(val)) continue;
                if (NormalizarNombreColumna(col) == objetivo)
                    return val.Trim().Trim('"');
            }
        }

        return string.Empty;
    }

    private static string NormalizarNombreColumna(string name) =>
        new string(name.Where(c => char.IsLetterOrDigit(c)).ToArray()).ToUpperInvariant();

    public static long ParseLong(string? v) =>
        long.TryParse(v, out var r) ? r : 0;

    public static int ParseInt(string? v) =>
        int.TryParse(v, out var r) ? r : 0;

    public static decimal? ParseDecimal(string? v) =>
        decimal.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out var r) ? r : null;

    public static DateTime? ParseFecha(string? v) =>
        DateTime.TryParse(v, CultureInfo.InvariantCulture, DateTimeStyles.None, out var r) ? r : null;

    public static DateTime ParseFechaODefault(string? v, DateTime def) =>
        ParseFecha(v) ?? def;
}
