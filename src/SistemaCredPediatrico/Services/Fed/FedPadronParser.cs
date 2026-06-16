using System.Globalization;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using SistemaCredPediatrico.Models.Domain.Fed;

namespace SistemaCredPediatrico.Services.Fed;

public static class FedPadronParser
{
    public const int FilaEncabezado = 5;
    public const int FilaDatosInicio = 6;
    public const string HojaPadron = "Padron_Nominal";

    public static HashSet<int> ParseTiposDocumento(string? raw)
    {
        var set = new HashSet<int>();
        if (string.IsNullOrWhiteSpace(raw)) return set;
        foreach (var part in raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var p = part.Trim();
            if (int.TryParse(p, NumberStyles.None, CultureInfo.InvariantCulture, out var n))
                set.Add(n);
        }
        return set;
    }

    public static bool SeguroPermitidoFed(int? tipoSeguro) =>
        tipoSeguro is null or 0 or 1;

    public static bool EstadoActivo(int? estado) =>
        estado is null or 1 or 2 or 4;

    /// <summary>Resuelve documento FED: solo tipo 1 (DNI) o 3 (CNV); DNI gana sobre CNV.</summary>
    public static (int? TipoDoc, string? NumDoc, bool EsDenominador) ResolverDocumento(
        string? tipoRaw, string? dni, string? cnv, string? cui)
    {
        var tipos = ParseTiposDocumento(tipoRaw);
        if (!tipos.Contains(1) && !tipos.Contains(3))
            return (null, null, false);

        var dniL = LimpiarDoc(dni);
        var cnvL = LimpiarDoc(cnv);
        if (!string.IsNullOrEmpty(dniL))
            return (1, dniL, true);
        if (!string.IsNullOrEmpty(cnvL))
            return (3, cnvL, true);

        return (null, null, false);
    }

    public static string? LimpiarDoc(string? v)
    {
        if (string.IsNullOrWhiteSpace(v)) return null;
        v = v.Trim();
        if (v is "" or "0" or "-" or "—") return null;
        return v;
    }

    public static DateTime? ParseFecha(object? cell)
    {
        if (cell == null) return null;
        if (cell is DateTime dt) return dt.Date;
        var s = cell.ToString()?.Trim();
        if (string.IsNullOrEmpty(s)) return null;
        s = Regex.Replace(s, @"\s+", " ");
        var formatos = new[] { "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd", "dd-MM-yyyy" };
        if (DateTime.TryParseExact(s, formatos, CultureInfo.InvariantCulture, DateTimeStyles.None, out var f))
            return f.Date;
        if (DateTime.TryParse(s, CultureInfo.GetCultureInfo("es-PE"), DateTimeStyles.None, out f))
            return f.Date;
        return null;
    }

    public static int? ParseInt(object? cell)
    {
        if (cell == null) return null;
        if (cell is int i) return i;
        if (cell is double d) return (int)d;
        var s = cell.ToString()?.Trim();
        if (string.IsNullOrEmpty(s)) return null;
        return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : null;
    }

    public static string? Celda(IXLRow row, int col) =>
        row.Cell(col).GetString()?.Trim();

    public static FedPadronNino? MapearFila(IXLRow row, int idImportacion)
    {
        var tipoRaw = Celda(row, 2);
        var dni = Celda(row, 6);
        var cnv = Celda(row, 4);
        var (tipoDoc, numDoc, esDenom) = ResolverDocumento(tipoRaw, dni, cnv, Celda(row, 5));
        var seguro = ParseInt(row.Cell(39).Value);
        var estado = ParseInt(row.Cell(59).Value);

        if (!EstadoActivo(estado)) return null;
        if (!SeguroPermitidoFed(seguro)) return null;

        var fnac = ParseFecha(row.Cell(13).Value);
        if (fnac == null) return null;

        return new FedPadronNino
        {
            IdImportacion = idImportacion,
            NumeroFila = row.RowNumber(),
            TipoDocumentoRaw = tipoRaw,
            TipoDocumentoResuelto = tipoDoc,
            NumeroDocumento = numDoc,
            CodigoPadron = Celda(row, 3),
            Cnv = FedPadronParser.LimpiarDoc(cnv),
            Cui = FedPadronParser.LimpiarDoc(Celda(row, 5)),
            Dni = FedPadronParser.LimpiarDoc(dni),
            ApellidoPaterno = Celda(row, 9),
            ApellidoMaterno = Celda(row, 10),
            Nombres = Celda(row, 11),
            Sexo = Celda(row, 12),
            FechaNacimiento = fnac,
            EdadTexto = Celda(row, 14),
            Ubigeo = Celda(row, 20),
            Departamento = Celda(row, 21),
            Provincia = Celda(row, 22),
            Distrito = Celda(row, 23),
            CodigoEess = Celda(row, 34),
            NombreEess = Celda(row, 35),
            TipoSeguro = seguro,
            EstadoRegistro = estado,
            EsDenominadorFed = esDenom
        };
    }
}
