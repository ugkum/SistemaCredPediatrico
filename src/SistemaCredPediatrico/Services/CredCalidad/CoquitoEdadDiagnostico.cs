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
        "Z34", "Z34.0", "Z34.8", "Z34.9", "Z35", "Z35.91", "Z35.92", "Z35.93",
        "Z3591", "Z3592", "Z3593", "Z321", "99209", "99209.01", "99209.02",
        "O09", "O09.9", "O20", "O20.9", "O26", "O26.9", "Z33", "Z33.1"
    };

    private static readonly string[] DxPrenatal =
    {
        "99213", "99213.01", "99214", "99214.01", "99215", "99385", "99386", "99387"
    };

    /// <summary>
    /// Edad en meses para auditoría CRED — prioriza HIS (Tipo_Edad + Edad_Reg + desglose A/M/D).
    /// COQUITO califica por lo registrado en la ficha, no por recálculo de FNAC.
    /// </summary>
    public static int EdadMeses(CalidadFila f)
    {
        if (EdadMesesDesdeHis(f) is { } mesesHis)
            return mesesHis;

        if (f.FechaNacimiento.Year > 1900)
            return CredGrupoEdadHelper.CalcularEdadMeses(f.FechaNacimiento, f.FechaAtencion);

        return (f.TipoEdad ?? "M").Trim().ToUpperInvariant() switch
        {
            "A" => f.EdadReg * 12,
            "D" => 0,
            _ => f.EdadReg
        };
    }

    /// <summary>Días de vida cuando Tipo_Edad = D (RN).</summary>
    public static int EdadDias(CalidadFila f)
    {
        if ((f.TipoEdad ?? "M").Trim().Equals("D", StringComparison.OrdinalIgnoreCase))
            return f.EdadReg;

        return HisCredMapper.CalcularEdadDias(
            f.EdadAnio, f.EdadMes, f.EdadDia, f.TipoEdad ?? "M", f.EdadReg);
    }

    private static int? EdadMesesDesdeHis(CalidadFila f)
    {
        var tipo = (f.TipoEdad ?? "M").Trim().ToUpperInvariant();
        return tipo switch
        {
            "D" => null,
            "A" when f.EdadAnio > 0 || f.EdadMes > 0 => f.EdadAnio * 12 + f.EdadMes,
            "A" when f.EdadReg > 0 => f.EdadReg * 12,
            "M" when f.EdadReg > 0 => f.EdadReg,
            _ when f.EdadAnio > 0 || f.EdadMes > 0 => f.EdadAnio * 12 + f.EdadMes,
            _ => null
        };
    }

    public static bool EsNinoCred(CalidadFila f) =>
        EdadMeses(f) <= MaxMesesPediatria &&
        !string.Equals(f.CondicionGestante, "GESTANTE", StringComparison.OrdinalIgnoreCase);

    /// <summary>Incluir en auditoría CRED pediátrica (prioriza fecha de nacimiento del padrón).</summary>
    public static bool EsPacientePediatricoAuditable(
        DateTime? fechaNacimiento, DateTime fechaAtencion, int edadReg, string? tipoEdad, string? condicionGestante)
    {
        if (string.Equals(condicionGestante, "GESTANTE", StringComparison.OrdinalIgnoreCase))
            return false;

        if (fechaNacimiento.HasValue && fechaNacimiento.Value.Year > 1900)
        {
            var meses = CredGrupoEdadHelper.CalcularEdadMeses(fechaNacimiento.Value, fechaAtencion);
            return meses <= MaxMesesPediatria;
        }

        return EsNinoCred(new CalidadFila { EdadReg = edadReg, TipoEdad = tipoEdad ?? "M" });
    }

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

        if (CalidadCodigos.DxEq(f.Dx, "99381"))
        {
            var mesesCred = EdadMeses(f);
            if (mesesCred is >= 1 and <= 11)
            {
                if (CoquitoVisitaCredCatalog.EsMesSoloSuplementacion(mesesCred))
                {
                    motivo = $"CONTROL 99381 en {mesesCred}M — COQUITO no programa control CRED este mes";
                    esperado = CoquitoVisitaCredCatalog.DescripcionVisitaMes(mesesCred)
                        ?? "Visita solo suplementación (COQUITO)";
                    return false;
                }

                var labEsp = CoquitoCredMenor1AnoCatalog.LabControlPorMes(mesesCred);
                if (!CoquitoCredMenor1AnoCatalog.LabCoincide(f.Lab, labEsp))
                {
                    motivo = $"CONTROL CRED {mesesCred}M — LAB {f.Lab ?? "vacío"} incorrecto (esperado LAB {labEsp})";
                    esperado = $"99381 LAB {labEsp} — control nº {labEsp} (COQUITO <1 año)";
                    return false;
                }
            }
        }

        if (CalidadCodigos.DxEq(f.Dx, "99382") || CalidadCodigos.DxEq(f.Dx, "99211"))
        {
            var meses = EdadMeses(f);
            if (meses is >= 12 and <= 59)
            {
                if (!CoquitoControlLabCatalog.LabCoincide(f.Lab, meses))
                {
                    var dxLabel = CalidadCodigos.DxEq(f.Dx, "99211") ? "99211" : "99382";
                    motivo = $"CONTROL {dxLabel} en {f.EdadTexto} — LAB {f.Lab ?? "vacío"} incorrecto";
                    esperado = CoquitoControlLabCatalog.TextoEsperado(meses);
                    return false;
                }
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

        if (EsGestante(f))
        {
            motivo = $"SUPLEMENTACIÓN 99199.17 en gestante ({f.Dx}) — COQUITO: 99199.17 es para niños, no gestantes (Z35.91/Z35.92/Z35.93)";
            esperado = "Gestante no lleva suplementación preventiva 99199.17 (COQUITO materno)";
            return false;
        }

        var meses = EdadMeses(f);
        if (meses is >= 4 and <= 59) return true;
        if (meses is >= 60 and <= 132 && CalidadCodigos.DxEq(f.Dx, "99199.17"))
            return true;

        motivo = $"SUPLEMENTACIÓN ({f.Dx}) en paciente de {f.EdadTexto} — según COQUITO no corresponde a esta edad";
        esperado = "99199.17 preventivo: 4 meses a 4 años; revisar esquema 5–11 años (COQUITO)";
        return false;
    }

    public static bool EsGestante(CalidadFila f) =>
        string.Equals(f.CondicionGestante, "GESTANTE", StringComparison.OrdinalIgnoreCase) ||
        CoincidePrefijo(CalidadCodigos.Norm(f.Dx), DxGestante);

    /// <summary>Mes de edad cae en ventana de control CRED (99381/99382/99383), no solo suplementación.</summary>
    public static bool EsMesControlCred(CalidadFila f) =>
        CoquitoCredMenor1AnoCatalog.Visitas.Any(v =>
            v.RequiereControlPersonal && CoquitoCredMenor1AnoCatalog.EsEdadVisita(f, v)) ||
        CoquitoCred1A4AnosCatalog.Visitas.Any(v =>
            v.RequiereControlPersonal && CoquitoCred1A4AnosCatalog.EsEdadVisita(f, v)) ||
        CoquitoCred5A11AnosCatalog.Visitas.Any(v =>
            v.RequiereControlPersonal && CoquitoCred5A11AnosCatalog.EsEdadVisita(f, v));

    public static bool Supl99199InvalidoEnCita(CalidadFila f, IEnumerable<CalidadFila> filasCita)
    {
        if (!CalidadCodigos.DxEq(f.Dx, "99199.17") || !CalidadCodigos.EsDefinitivo(f.Tdx))
            return false;
        if (EsNinoCred(f)) return false;
        return filasCita.Any(r => EsGestante(r)) || EsGestante(f);
    }

    public static bool TamizajeHbEdadValida(CalidadFila f, out string? motivo, out string? esperado)
    {
        motivo = null;
        esperado = null;
        if (!EsNinoCred(f)) return true;
        if (!CalidadCodigos.DxIn(f.Dx, "85018", "85018.01")) return true;

        var meses = EdadMeses(f);
        if (meses is 6 or 9 or 12 or 15 or 18 or 21 or >= 24 and <= 36) return true;

        motivo = $"HEMOGLOBINA ({f.Dx}) en {f.EdadTexto} — según COQUITO tamizaje Hb no programado en esta edad";
        esperado = "Tamizaje Hb: 6M, 9M, 12M, 15M, 18M, 21M y 2-3 años (COQUITO)";
        return false;
    }

    private static bool CoincidePrefijo(string dx, IEnumerable<string> prefijos) =>
        prefijos.Any(p => dx.StartsWith(CalidadCodigos.Norm(p), StringComparison.OrdinalIgnoreCase));
}
