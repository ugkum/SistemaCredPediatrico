using SistemaCredPediatrico.Helpers;

namespace SistemaCredPediatrico.Services.CredCalidad;

/// <summary>
/// Catálogo COQUITO / hoja COD (SYMAD): intervenciones esperadas por edad en meses.
/// Base: Red Chota 2026 — adaptable a otras regiones ampliando los diccionarios.
/// </summary>
public static class CoquitoCodCatalog
{
    /// <summary>Códigos CPMS de vacuna → meses de vida permitidos (±1 mes tolerancia en validación).</summary>
    private static readonly Dictionary<string, int[]> VacunasPorMes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["90585"] = [0],           // BCG
        ["90744"] = [0],           // Hep B RN
        ["90723"] = [0, 1],        // PAI / esquema RN
        ["90713"] = [2, 4, 6],     // IPV
        ["90681"] = [2, 4],        // Rotavirus
        ["90722"] = [2, 4, 6],     // Pentavalente
        ["90670"] = [2, 4, 6, 12], // Neumococo
        ["90687"] = [6, 7, 12],    // Influenza
        ["90707"] = [12],          // SPR / sarampión 1 año
        ["90716"] = [12],          // Varicela 1 año
        ["90669"] = [12],
        ["90657"] = [12],
        ["90712"] = [2, 4, 6, 12],
        ["90658"] = [4, 6],
        ["90717"] = [15],          // AMA 1a3m
        ["90718"] = [18],
    };

    public static bool EsCodigoVacuna(string? dx)
    {
        if (string.IsNullOrWhiteSpace(dx)) return false;
        return CoquitoVacunaCatalog.EsCodigoVacuna(dx);
    }

    public static bool VacunaCoherenteEdad(CalidadFila f, out string? motivo, out string? esperado)
    {
        motivo = null;
        esperado = null;
        if (!CoquitoEdadDiagnostico.EsNinoCred(f)) return true;
        if (!EsCodigoVacuna(f.Dx)) return true;
        if (!CalidadCodigos.EsDefinitivo(f.Tdx)) return true;

        var dx = CalidadCodigos.Norm(f.Dx);
        if (CoquitoVacunaCatalog.EsAntirrabica(dx)) return true;

        var meses = CoquitoEdadDiagnostico.EdadMeses(f);

        int[]? mesesOk = null;
        foreach (var kv in VacunasPorMes)
        {
            if (dx.StartsWith(kv.Key, StringComparison.OrdinalIgnoreCase))
            {
                mesesOk = kv.Value;
                break;
            }
        }

        if (mesesOk == null)
            return true; // vacuna no catalogada — no observar

        if (mesesOk.Any(m => Math.Abs(meses - m) <= 1))
            return true;

        var edadEsperada = string.Join(", ", mesesOk.Select(m => m == 0 ? "RN" : $"{m}M"));
        motivo = $"VACUNA ({f.Dx}) en {f.EdadTexto} — según COQUITO no corresponde a esta edad";
        esperado = $"Esquema SYMAD/COD: aplicar a {edadEsperada}";
        return false;
    }

    /// <summary>Intervenciones de tamizaje/consejería frecuentes en COD por mes.</summary>
    public static bool IntervencionCodCoherente(CalidadFila f, out string? motivo, out string? esperado)
    {
        motivo = null;
        esperado = null;
        if (!CoquitoEdadDiagnostico.EsNinoCred(f)) return true;
        if (!CalidadCodigos.EsDefinitivo(f.Tdx)) return true;

        var meses = CoquitoEdadDiagnostico.EdadMeses(f);
        var dx = CalidadCodigos.Norm(f.Dx);

        // Vitamina A — también en paquetes CRED 1–4 años (VA1/VA2 según visita)
        if (CalidadCodigos.DxEq(dx, "99199.27"))
        {
            if (CoquitoCred1A4AnosCatalog.CodigoValidoEnEdad(f, dx) ||
                CoquitoCredMenor1AnoCatalog.CodigoValidoEnEdad(f, dx) ||
                meses is 6 or 12)
                return true;

            motivo = $"VITAMINA A ({f.Dx}) en {f.EdadTexto} — según COD/COQUITO no programada en esta edad";
            esperado = "Vitamina A según paquete CRED de la edad (COQUITO)";
            return false;
        }

        // Consejería SM / tamizaje — válida en paquetes CRED de la edad (ej. 99402.09 a los 30M)
        if (CalidadCodigos.DxIn(dx, "99401.03", "99402.09", "99411.01", "99411.02"))
        {
            if (CoquitoCred1A4AnosCatalog.CodigoValidoEnEdad(f, dx) ||
                CoquitoCredMenor1AnoCatalog.CodigoValidoEnEdad(f, dx))
                return true;

            if (meses > 12)
            {
                motivo = $"CONSEJERÍA ({f.Dx}) en {f.EdadTexto} — revisar según COD (<1 año)";
                esperado = "Consejería LM/SM programada en CRED <1 año (COD SYMAD)";
                return false;
            }
        }

        return true;
    }
}
