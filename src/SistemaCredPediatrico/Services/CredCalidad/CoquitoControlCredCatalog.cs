namespace SistemaCredPediatrico.Services.CredCalidad;

/// <summary>
/// Matriz CRED completo — solo controles 99381.01, 99381, 99382, 99383 (0–5 años).
/// Alineado con hoja CRED COMPLETO / seguimiento DIRESA.
/// </summary>
public static class CoquitoControlCredCatalog
{
    public record Columna(
        string Clave,
        string Etiqueta,
        string Grupo,
        string CodigoCred,
        string? Lab,
        int? EdadMesesMin,
        int? EdadMesesMax);

    public static readonly string[] CodigosControl = ["99381.01", "99381", "99382", "99383"];

    public static IReadOnlyList<Columna> Columnas { get; } =
    [
        // Recién nacido — fondo amarillo en Excel
        new("rn1", "1°", "Control RN", "99381.01", "1", null, null),
        new("rn2", "2°", "Control RN", "99381.01", "2", null, null),
        new("rn3", "3°", "Control RN", "99381.01", "3", null, null),
        // Menor 1 año — 99381 LAB 1–7
        new("m1", "1", "< 1 año", "99381", "1", 0, 2),
        new("m2", "2", "< 1 año", "99381", "2", 2, 4),
        new("m3", "3", "< 1 año", "99381", "3", 4, 5),
        new("m4", "4", "< 1 año", "99381", "4", 5, 6),
        new("m5", "5", "< 1 año", "99381", "5", 6, 7),
        new("m6", "6", "< 1 año", "99381", "6", 7, 8),
        new("m7", "7", "< 1 año", "99381", "7", 8, 11),
        // 1 año — 99382 trimestral
        new("1a1", "12M", "1 año", "99382", "1", 11, 13),
        new("1a2", "15M", "1 año", "99382", "2", 14, 16),
        new("1a3", "18M", "1 año", "99382", "3", 17, 19),
        new("1a4", "21M", "1 año", "99382", "4", 20, 23),
        // 2–4 años — semestral
        new("2a1", "24M", "2 años", "99382", "1", 23, 29),
        new("2a2", "30M", "2 años", "99382", "2", 29, 35),
        new("3a1", "36M", "3 años", "99382", "1", 35, 41),
        new("3a2", "42M", "3 años", "99382", "2", 41, 47),
        new("4a1", "48M", "4 años", "99382", "1", 47, 53),
        new("4a2", "54M", "4 años", "99382", "2", 53, 59),
        // 5 años
        new("5a1", "60M", "5 años", "99383", "1", 59, 65),
    ];

    public static bool EsCodigoControl(string? codigo) =>
        CodigosControl.Any(c => CalidadCodigos.DxEq(codigo, c));

    public static string? ResolverColumna(string codigoItem, string? valorLab, int? edadMeses, int? edadDias)
    {
        if (!EsCodigoControl(codigoItem)) return null;
        var dx = CalidadCodigos.Norm(codigoItem);

        if (CalidadCodigos.DxEq(dx, "99381.01"))
        {
            var lab = NormalizarLab(valorLab);
            return lab switch
            {
                "1" => "rn1",
                "2" => "rn2",
                "3" => "rn3",
                _ => edadDias switch
                {
                    <= 5 => "rn1",
                    <= 14 => "rn2",
                    _ => "rn3"
                }
            };
        }

        var labStr = NormalizarLab(valorLab);
        Columna? mejor = null;
        var mejorDist = int.MaxValue;

        foreach (var col in Columnas)
        {
            if (!CalidadCodigos.DxEq(dx, col.CodigoCred)) continue;
            if (col.Lab != null && labStr != null && !CalidadCodigos.DxEq(labStr, col.Lab)) continue;
            if (col.Lab != null && labStr == null) continue;

            if (col.EdadMesesMin.HasValue && edadMeses.HasValue)
            {
                var min = col.EdadMesesMin.Value - 1;
                var max = col.EdadMesesMax!.Value + 1;
                if (edadMeses < min || edadMeses > max) continue;
                var centro = (col.EdadMesesMin.Value + col.EdadMesesMax.Value) / 2;
                var dist = Math.Abs(edadMeses.Value - centro);
                if (dist < mejorDist)
                {
                    mejorDist = dist;
                    mejor = col;
                }
            }
            else if (col.Lab != null && labStr != null && CalidadCodigos.DxEq(labStr, col.Lab))
            {
                return col.Clave;
            }
        }

        if (mejor != null) return mejor.Clave;

        if (labStr != null)
        {
            var porLab = Columnas.FirstOrDefault(c =>
                CalidadCodigos.DxEq(dx, c.CodigoCred) &&
                c.Lab != null && CalidadCodigos.DxEq(c.Lab, labStr));
            if (porLab != null) return porLab.Clave;
        }

        return null;
    }

    private static string? NormalizarLab(string? lab)
    {
        if (string.IsNullOrWhiteSpace(lab)) return null;
        lab = lab.Trim();
        if (int.TryParse(lab, out var n)) return n.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return lab.ToUpperInvariant();
    }

    public static string EtiquetaGrupo(string grupo) => grupo;

    /// <summary>Ventanas RN por días de vida (HIS: ideal 3, 10 y 17 días).</summary>
    private static readonly Dictionary<string, (int MinDias, int MaxDias, int IdealDias)> RnVentanasDias = new()
    {
        ["rn1"] = (2, 7, 3),
        ["rn2"] = (8, 14, 10),
        ["rn3"] = (15, 28, 17)
    };

    public static DateTime? FechaIdealVentana(DateTime fnac, Columna col)
    {
        if (RnVentanasDias.TryGetValue(col.Clave, out var rn))
            return fnac.Date.AddDays(rn.IdealDias);
        if (col.EdadMesesMin.HasValue && col.EdadMesesMax.HasValue)
        {
            var centro = (col.EdadMesesMin.Value + col.EdadMesesMax.Value) / 2.0;
            return fnac.Date.AddMonths((int)Math.Round(centro));
        }
        return null;
    }

    public static DateTime? FechaLimiteVentana(DateTime fnac, Columna col)
    {
        if (RnVentanasDias.TryGetValue(col.Clave, out var rn))
            return fnac.Date.AddDays(rn.MaxDias);
        if (col.EdadMesesMax.HasValue)
            return fnac.Date.AddMonths(col.EdadMesesMax.Value);
        return null;
    }

    public static bool VentanaYaInicio(DateTime fnac, DateTime refDate, Columna col)
    {
        if (RnVentanasDias.TryGetValue(col.Clave, out var rn))
            return (refDate.Date - fnac.Date).TotalDays >= rn.MinDias;
        if (col.EdadMesesMin.HasValue)
        {
            var meses = (refDate.Year - fnac.Year) * 12 + refDate.Month - fnac.Month;
            if (refDate.Day < fnac.Day) meses--;
            return meses >= col.EdadMesesMin.Value;
        }
        return false;
    }

    public static bool VentanaVencida(DateTime fnac, DateTime refDate, Columna col)
    {
        var limite = FechaLimiteVentana(fnac, col);
        return limite.HasValue && refDate.Date > limite.Value.Date;
    }

    public static string FormatearVentana(DateTime fnac, Columna col)
    {
        if (RnVentanasDias.TryGetValue(col.Clave, out var rn))
        {
            var d1 = fnac.AddDays(rn.MinDias).ToString("dd/MM/yy");
            var d2 = fnac.AddDays(rn.MaxDias).ToString("dd/MM/yy");
            return $"{d1}–{d2}";
        }
        if (col.EdadMesesMin.HasValue && col.EdadMesesMax.HasValue)
        {
            var d1 = fnac.AddMonths(col.EdadMesesMin.Value).ToString("dd/MM/yy");
            var d2 = fnac.AddMonths(col.EdadMesesMax.Value).ToString("dd/MM/yy");
            return $"{d1}–{d2}";
        }
        return "";
    }

    public static int EdadMesesEnFecha(DateTime fnac, DateTime fecha)
    {
        var meses = (fecha.Year - fnac.Year) * 12 + fecha.Month - fnac.Month;
        if (fecha.Day < fnac.Day) meses--;
        return meses;
    }

    /// <summary>True si la fecha de atención cae dentro de la ventana COQUITO del control.</summary>
    public static bool FechaEnVentanaCoquito(DateTime fnac, DateTime fecha, Columna col)
    {
        if (RnVentanasDias.TryGetValue(col.Clave, out var rn))
        {
            var dias = (int)(fecha.Date - fnac.Date).TotalDays;
            return dias >= rn.MinDias && dias <= rn.MaxDias;
        }
        if (col.EdadMesesMin.HasValue && col.EdadMesesMax.HasValue)
        {
            var meses = EdadMesesEnFecha(fnac, fecha);
            return meses >= col.EdadMesesMin.Value && meses <= col.EdadMesesMax.Value;
        }
        return true;
    }

    /// <summary>Días esperados entre dos controles consecutivos (COQUITO / calendario CRED).</summary>
    public static int? IntervaloEsperadoDias(string claveAnterior, string claveActual)
    {
        if (claveAnterior == "rn1" && claveActual == "rn2") return 7;
        if (claveAnterior == "rn2" && claveActual == "rn3") return 7;
        if (claveAnterior.StartsWith("m", StringComparison.Ordinal) &&
            claveActual.StartsWith("m", StringComparison.Ordinal))
            return 30;
        if (claveAnterior.StartsWith("1a", StringComparison.Ordinal) &&
            claveActual.StartsWith("1a", StringComparison.Ordinal))
            return 90;
        if (EsParSemestral(claveAnterior, claveActual)) return 180;
        return null;
    }

    public static int ToleranciaIntervaloDias(int intervaloEsperado) => intervaloEsperado switch
    {
        <= 7 => 3,
        <= 30 => 7,
        <= 90 => 14,
        _ => 21
    };

    private static bool EsParSemestral(string a, string b) =>
        (a, b) is ("2a1", "2a2") or ("3a1", "3a2") or ("4a1", "4a2");
}
