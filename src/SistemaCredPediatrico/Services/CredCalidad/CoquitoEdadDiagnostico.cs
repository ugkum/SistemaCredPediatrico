namespace SistemaCredPediatrico.Services.CredCalidad;

using SistemaCredPediatrico.Helpers;

/// <summary>Validación DX/LAB vs edad según COQUITO CRED pediátrico (0–11 años).</summary>
public static class CoquitoEdadDiagnostico
{
    private const int MaxMesesPediatria = 132; // 11 años

    private static readonly string[] DxPlanificacion =
    {
        "99208", "99208.04", "99208.05", "99208.06", "99208.07", "Z30", "Z30.0", "Z30.2", "Z30.9"
    };

    private static readonly string[] DxGestante =
    {
        "Z34", "Z34.0", "Z34.8", "Z34.9", "Z35", "Z321", "99209", "99209.01", "99209.02",
        "O09", "O09.9", "O20", "O20.9", "O26", "O26.9", "Z33", "Z33.1"
    };

    private static readonly string[] DxPrenatal =
    {
        "99213", "99213.01", "99214", "99214.01", "99215", "99385", "99386", "99387"
    };

    public static int EdadMeses(CalidadFila f) => f.TipoEdad switch
    {
        "A" => f.EdadReg * 12,
        "D" => Math.Max(0, f.EdadReg / 30),
        _ => f.EdadReg
    };

    public static bool EsNinoCred(CalidadFila f) =>
        EdadMeses(f) <= MaxMesesPediatria &&
        !string.Equals(f.CondicionGestante, "GESTANTE", StringComparison.OrdinalIgnoreCase);

    public static bool EsRecienNacido(CalidadFila f) =>
        f.TipoEdad == "D" || (f.TipoEdad == "M" && f.EdadReg == 0);

    public static bool DxPermitidoPorEdad(CalidadFila f, out string? motivo, out string? esperado)
    {
        motivo = null;
        esperado = null;
        var dx = CalidadCodigos.Norm(f.Dx);
        if (string.IsNullOrEmpty(dx)) return true;

        var meses = EdadMeses(f);

        if (EsNinoCred(f))
        {
            if (CoincidePrefijo(dx, DxPlanificacion))
            {
                motivo = $"PLANIFICACIÓN ({f.Dx}) en niño(a) de {f.EdadTexto} — según COQUITO ese diagnóstico no debería ir aquí";
                esperado = "Planificación familiar aplica a mujer en edad fértil, no a CRED pediátrico";
                return false;
            }

            if (CoincidePrefijo(dx, DxGestante) ||
                string.Equals(f.CondicionGestante, "GESTANTE", StringComparison.OrdinalIgnoreCase))
            {
                motivo = $"CÓDIGO GESTANTE ({f.Dx}) en niño(a) de {f.EdadTexto} — según COQUITO ese diagnóstico no debería ir aquí";
                esperado = "Controles de gestante no aplican a población CRED pediátrica";
                return false;
            }

            if (CoincidePrefijo(dx, DxPrenatal))
            {
                motivo = $"CONTROL PRENATAL ({f.Dx}) en niño(a) de {f.EdadTexto} — según COQUITO ese diagnóstico no debería ir aquí";
                esperado = "Controles prenatales/adulto no corresponden a CRED pediátrico";
                return false;
            }
        }

        if (CalidadCodigos.DxEq(dx, "99381.01") && EsNinoCred(f) && !EsRecienNacido(f))
        {
            motivo = $"CONTROL RN 99381.01 en paciente de {f.EdadTexto} — según COQUITO ese diagnóstico no debería ir aquí";
            esperado = "99381.01 solo en recién nacido (días de vida, COQUITO RN)";
            return false;
        }

        if (EsNinoCred(f) && CalidadCodigos.DxEq(dx, "99381") && meses >= 12)
        {
            motivo = $"CONTROL 99381 (<1 año) en paciente de {f.EdadTexto} — según COQUITO ese diagnóstico no debería ir aquí";
            esperado = meses switch
            {
                >= 60 => "99383 — control 5-11 años (COQUITO)",
                >= 24 => "99382 — control 1-4 años (COQUITO)",
                _ => "99382 — control 1-4 años (COQUITO)"
            };
            return false;
        }

        if (EsNinoCred(f) && CalidadCodigos.DxEq(dx, "99382") && (meses < 12 || meses >= 60))
        {
            motivo = $"CONTROL 99382 (1-4 años) en paciente de {f.EdadTexto} — según COQUITO ese diagnóstico no debería ir aquí";
            esperado = meses < 12
                ? "99381 — control menor de 1 año (COQUITO)"
                : "99383 — control 5-11 años (COQUITO)";
            return false;
        }

        if (EsNinoCred(f) && CalidadCodigos.DxEq(dx, "99383") && meses < 60)
        {
            motivo = $"CONTROL 99383 (5-11 años) en paciente de {f.EdadTexto} — según COQUITO ese diagnóstico no debería ir aquí";
            esperado = meses < 12
                ? "99381 — control menor de 1 año (COQUITO)"
                : "99382 — control 1-4 años (COQUITO)";
            return false;
        }

        return true;
    }

    public static bool LabCredCoherente(CalidadFila f, out string? motivo, out string? esperado)
    {
        motivo = null;
        esperado = null;
        if (!EsNinoCred(f)) return true;
        if (!CalidadCodigos.EsDefinitivo(f.Tdx)) return true;

        if (CalidadCodigos.DxEq(f.Dx, "99381.01") && int.TryParse(f.Lab, out var labRn) && labRn is < 1 or > 3)
        {
            motivo = $"CONTROL RN — LAB {f.Lab} incorrecto para 99381.01";
            esperado = "LAB 1, 2 o 3 según control RN (COQUITO)";
            return false;
        }

        if (CalidadCodigos.DxEq(f.Dx, "99381") && f.TipoEdad == "M")
        {
            if (CoquitoVisitaCredCatalog.EsMesSoloSuplementacion(f.EdadReg))
            {
                motivo = $"CONTROL 99381 en {f.EdadReg}M — COQUITO no programa control CRED este mes";
                esperado = CoquitoVisitaCredCatalog.DescripcionVisitaMes(f.EdadReg)
                    ?? "Visita solo suplementación (COQUITO)";
                return false;
            }

            if (f.EdadReg is >= 1 and <= 7)
            {
                if (!int.TryParse(f.Lab, out var labM) || labM != f.EdadReg)
                {
                    motivo = $"CONTROL CRED {f.EdadReg}M — LAB {f.Lab ?? "vacío"} no coincide con mes de control";
                    esperado = $"LAB = {f.EdadReg} (mes del control, COQUITO <1 año)";
                    return false;
                }
            }
        }

        if (CalidadCodigos.DxEq(f.Dx, "99382"))
        {
            var meses = EdadMeses(f);
            var labEsperado = meses switch
            {
                < 730 => "1",
                < 1095 => "2",
                < 1460 => "3",
                _ => "4"
            };
            if (!string.Equals(f.Lab, labEsperado, StringComparison.OrdinalIgnoreCase))
            {
                motivo = $"CONTROL 99382 en {f.EdadTexto} — LAB {f.Lab ?? "vacío"} incorrecto";
                esperado = $"LAB = {labEsperado} según edad 1-4 años (COQUITO)";
                return false;
            }
        }

        if (CalidadCodigos.DxEq(f.Dx, "99383") && !string.Equals(f.Lab, "1", StringComparison.OrdinalIgnoreCase))
        {
            motivo = $"CONTROL 99383 (5-11 años) — LAB {f.Lab ?? "vacío"} incorrecto";
            esperado = "LAB = 1 (COQUITO 5-11 años)";
            return false;
        }

        return true;
    }

    public static bool SuplementacionEdadValida(CalidadFila f, out string? motivo, out string? esperado)
    {
        motivo = null;
        esperado = null;
        if (!EsNinoCred(f)) return true;
        if (!CalidadCodigos.DxIn(f.Dx, "99199.17", "99199.19", "Z298")) return true;
        if (!CalidadCodigos.EsDefinitivo(f.Tdx)) return true;

        var meses = EdadMeses(f);
        if (meses is >= 4 and <= 11) return true;

        motivo = $"SUPLEMENTACIÓN ({f.Dx}) en paciente de {f.EdadTexto} — según COQUITO no corresponde a esta edad";
        esperado = "Suplementación preventiva SF/PO: 4 a 11 meses (COQUITO)";
        return false;
    }

    public static bool TamizajeHbEdadValida(CalidadFila f, out string? motivo, out string? esperado)
    {
        motivo = null;
        esperado = null;
        if (!EsNinoCred(f)) return true;
        if (!CalidadCodigos.DxIn(f.Dx, "85018", "85018.01")) return true;

        var meses = EdadMeses(f);
        if (meses is 6 or 9 or 12 or >= 24 and <= 36) return true;

        motivo = $"HEMOGLOBINA ({f.Dx}) en {f.EdadTexto} — según COQUITO tamizaje Hb no programado en esta edad";
        esperado = "Tamizaje Hb: 6M, 9M, 12M y 2-3 años (COQUITO)";
        return false;
    }

    private static bool CoincidePrefijo(string dx, IEnumerable<string> prefijos) =>
        prefijos.Any(p => dx.StartsWith(CalidadCodigos.Norm(p), StringComparison.OrdinalIgnoreCase));
}
