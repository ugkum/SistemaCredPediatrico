using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Services.CredCalidad;

public static class CredCalidadReglasEngine
{
    private static readonly string[] DxCredConLab = { "99381.01", "99381", "99382", "99383" };
    private static readonly string[] DxSuplementacion = CoquitoSuplementacionCatalog.CodigosPreventivos;
    private static readonly string[] LabsSupleValidos = CoquitoSuplementacionCatalog.LabsValidos;

    public static List<CalidadObservacionVm> Evaluar(CalidadDataset ds)
    {
        var obs = new List<CalidadObservacionVm>();
        obs.AddRange(ReglasControlesCred(ds));
        obs.AddRange(ReglasSuplementacion(ds));
        obs.AddRange(ReglasSuplementacionFaltante(ds));
        obs.AddRange(ReglasVisitaSoloSuplementacion(ds));
        obs.AddRange(ReglasCodigosObsoletos(ds));
        obs.AddRange(ReglasDuplicados(ds));
        obs.AddRange(ReglasHemoglobina(ds));
        obs.AddRange(ReglasVitaminaTamizaje(ds));
        obs.AddRange(ReglasPlanificacion(ds));
        obs.AddRange(ReglasMaterno(ds));
        obs.AddRange(ReglasCoquitoEdad(ds));
        obs.AddRange(ReglasVacunasCod(ds));
        return obs;
    }

    private static IEnumerable<CalidadObservacionVm> ReglasControlesCred(CalidadDataset ds)
    {
        foreach (var f in ds.Filas)
        {
            if (CalidadCodigos.DxEq(f.Dx, "99211") && string.IsNullOrWhiteSpace(f.Lab))
                yield return Obs(f, "ControlesCRED", "CRED-99211-LAB",
                    "CONTROL CRED NIVEL TECNICO ENF. 99211 VALOR LAB VACIO",
                    CoquitoReferencia.ControlCredEsperado("99211", "1"));

            if (CalidadCodigos.DxIn(f.Dx, DxCredConLab) && string.IsNullOrWhiteSpace(f.Lab))
                yield return Obs(f, "ControlesCRED", "CRED-SIN-LAB",
                    "CONTROL CRED SIN VALOR LAB",
                    CoquitoReferencia.ControlCredEsperado(f.Dx, null));

            if (CalidadCodigos.DxEq(f.Dx, "Z001") && !string.IsNullOrWhiteSpace(f.Lab))
                yield return Obs(f, "ControlesCRED", "Z001-CON-LAB",
                    "Z001 CON VALOR LAB CONTROL CRED NIVEL ENFERMERO(A)",
                    CoquitoReferencia.ControlCredEsperado("Z001", null));
        }
    }

    private static IEnumerable<CalidadObservacionVm> ReglasSuplementacion(CalidadDataset ds)
    {
        foreach (var f in ds.Filas)
        {
            if (!CalidadCodigos.DxIn(f.Dx, DxSuplementacion) || !CalidadCodigos.EsDefinitivo(f.Tdx))
                continue;

            if (string.IsNullOrWhiteSpace(f.Lab))
            {
                yield return Obs(f, "Suplementacion", "SUPL-COD-SIN-LAB",
                    $"{f.Dx} SIN VALOR LAB — corregir esta atención en HISMINSA",
                    CoquitoReferencia.SuplementacionEsperada(f.TipoEdad == "M" ? f.EdadReg : -1));
                continue;
            }

            var labNorm = CoquitoSuplementacionCatalog.NormalizarLab(f.Lab) ?? "";

            if (!LabsSupleValidos.Contains(labNorm, StringComparer.OrdinalIgnoreCase))
            {
                yield return Obs(f, "Suplementacion", "SUPL-LAB-INVALIDO",
                    "PARA SUPLEMENTACION EL VALOR LAB ES (1-6, TA, SF/PO o AH). CORREGIR LAB",
                    CoquitoReferencia.SuplementacionEsperada(f.TipoEdad == "M" ? f.EdadReg : -1));
                continue;
            }

            if (f.TipoEdad != "M") continue;
            if (ds.CitaTieneAlguno(f.IdCita, "C0011", "P0712", "P073")) continue;

            if (CoquitoSuplementacionCatalog.EsLabTa(f.Lab))
            {
                if (f.EdadReg != 6)
                {
                    yield return Obs(f, "Suplementacion", $"SUPL-TA-{f.EdadReg}M",
                        $"LAB TA en {f.EdadReg} meses — COQUITO: TA cierra ciclo preventivo solo a los 6 meses",
                        CoquitoSuplementacionCatalog.TextoPar6Meses());
                }
                else if (!ds.CitaTieneSuplementacion(f.IdCita, "1") &&
                         !ds.PacienteTieneSuplementacionEnMes(f.Dni, f.FechaAtencion.Year, f.FechaAtencion.Month, "1"))
                {
                    yield return Obs(f, "Suplementacion", "SUPL-6M-SF1",
                        "NIÑO(A) 6 MESES — registró TA pero falta 99199.17 LAB 1 (reinicio preventivo)",
                        CoquitoReferencia.SuplementacionEsperada(6));
                }
                continue;
            }

            var esperado = CoquitoSuplementacionCatalog.LabEsperadoMesNormal(f.EdadReg);

            if (esperado != null && !CoquitoSuplementacionCatalog.LabCoincide(f.Lab, esperado))
            {
                yield return Obs(f, "Suplementacion", $"SUPL-EDAD-{f.EdadReg}M",
                    $"NIÑO(A) {f.EdadReg} MESES — suplementación incorrecta (recibió LAB {f.Lab})",
                    CoquitoReferencia.SuplementacionEsperada(f.EdadReg));
            }

            if (f.EdadReg == 6 &&
                CoquitoSuplementacionCatalog.LabCoincide(f.Lab, "1") &&
                !ds.CitaTieneSuplementacion(f.IdCita, "TA") &&
                !ds.PacienteTieneSuplementacionEnMes(f.Dni, f.FechaAtencion.Year, f.FechaAtencion.Month, "TA"))
            {
                yield return Obs(f, "Suplementacion", "SUPL-6M-TA",
                    "NIÑO(A) 6 MESES — registró LAB 1 pero falta 99199.17 LAB TA (cierre ciclo <6M)",
                    CoquitoReferencia.SuplementacionEsperada(6));
            }
        }
    }

    private static IEnumerable<CalidadObservacionVm> ReglasSuplementacionFaltante(CalidadDataset ds)
    {
        foreach (var f in ds.Filas)
        {
            if (!CalidadCodigos.DxEq(f.Dx, "99381") || !CalidadCodigos.EsDefinitivo(f.Tdx))
                continue;
            if (f.TipoEdad != "M" || f.EdadReg is < 4 or > 11)
                continue;
            if (!CoquitoVisitaCredCatalog.EsMesConControlCred(f.EdadReg))
                continue;
            if (ds.CitaTieneAlguno(f.IdCita, "C0011", "P0712", "P073"))
                continue;

            if (f.EdadReg == 6)
            {
                if (ds.CitaTieneParTaYLab1(f.IdCita) ||
                    ds.PacienteTieneParTaYLab1EnMes(f.Dni, f.FechaAtencion.Year, f.FechaAtencion.Month))
                    continue;

                yield return Obs(f, "Suplementacion", "CTRL-6M-SIN-SUPL-PAR",
                    "CONTROL CRED 6M — faltan 99199.17 LAB TA y LAB 1 (dos registros, COQUITO)",
                    CoquitoSuplementacionCatalog.TextoPar6Meses());
                continue;
            }

            if (ds.CitaTieneSuplementacion(f.IdCita))
                continue;
            if (ds.PacienteTieneSuplementacionEnMes(f.Dni, f.FechaAtencion.Year, f.FechaAtencion.Month))
                continue;

            yield return Obs(f, "Suplementacion", $"CTRL-{f.EdadReg}M-SIN-SUPL",
                $"CONTROL CRED {f.EdadReg}M SIN SUPLEMENTACION (99199.17/Z298/99199.19)",
                CoquitoReferencia.SuplementacionEsperada(f.EdadReg));
        }
    }

    private static IEnumerable<CalidadObservacionVm> ReglasVisitaSoloSuplementacion(CalidadDataset ds)
    {
        foreach (var f in ds.Filas)
        {
            if (!CalidadCodigos.EsDefinitivo(f.Tdx)) continue;
            if (f.TipoEdad != "M") continue;
            if (!CoquitoVisitaCredCatalog.EsMesSoloSuplementacion(f.EdadReg)) continue;

            if (CalidadCodigos.DxEq(f.Dx, "99381"))
            {
                yield return Obs(f, "CoquitoEdad", $"CTRL-{f.EdadReg}M-NO-CORRESPONDE",
                    $"CONTROL 99381 en {f.EdadReg}M — COQUITO: visita de suplementación, no lleva control CRED",
                    CoquitoVisitaCredCatalog.DescripcionVisitaMes(f.EdadReg));
                continue;
            }

            if (!CoquitoSuplementacionCatalog.EsCodigoSuplementacion(f.Dx)) continue;

            var consejeria = CoquitoVisitaCredCatalog.ConsejeriaEsperadaMes(f.EdadReg);
            if (consejeria == null) continue;

            if (ds.CitaTieneConsejeria(f.IdCita, consejeria) ||
                ds.PacienteTieneConsejeriaEnMes(f.Dni, f.FechaAtencion.Year, f.FechaAtencion.Month, consejeria))
                continue;

            yield return Obs(f, "Suplementacion", $"SUPL-{f.EdadReg}M-SIN-CONS",
                $"VISITA {f.EdadReg}M — falta {consejeria} (consejería LM, COQUITO)",
                CoquitoVisitaCredCatalog.ConsejeriaEsperadaTexto(f.EdadReg));
        }
    }

    private static IEnumerable<CalidadObservacionVm> ReglasCodigosObsoletos(CalidadDataset ds)
    {
        foreach (var f in ds.Filas)
        {
            if (CoquitoSuplementacionCatalog.EsCodigoObsoleto(f.Dx))
                yield return Obs(f, "Suplementacion", "SUPL-COD-OBSOLETO",
                    "CODIGO OBSOLETO: usar 99199.17 en vez de 99199.11 para suplementacion con hierro",
                    "COQUITO NTS 213/238");

            if (CalidadCodigos.DxIn(f.Dx, "D500", "D508", "D539", "D50.0", "D50.8", "D53.9"))
                yield return Obs(f, "Hemoglobina", "ANEMIA-DX-OBSOLETO",
                    "DIAGNOSTICO OBSOLETO: usar D509 o D649 segun COQUITO",
                    "COQUITO NTS 213/238");
        }
    }

    private static IEnumerable<CalidadObservacionVm> ReglasDuplicados(CalidadDataset ds)
    {
        var mensajes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["99381.01|1"] = "DUPLICADO 1 CTRL CRED RN",
            ["99381.01|2"] = "DUPLICADO 2 CTRL CRED RN",
            ["99381.01|3"] = "DUPLICADO 3 CTRL CRED RN",
            ["99381|1"] = "DUPLICADO 1 CTRL CRED 1 MES",
            ["99381|2"] = "DUPLICADO 2 CTRL CRED 2 MES",
            ["99381|3"] = "DUPLICADO 3 CTRL CRED 3 MES",
            ["99381|4"] = "DUPLICADO 4 CTRL CRED 4 MES",
            ["99381|5"] = "DUPLICADO 5 CTRL CRED 5 MES",
            ["99381|6"] = "DUPLICADO 6 CTRL CRED 6 MES",
            ["99381|7"] = "DUPLICADO 7 CTRL CRED 7 MES",
        };

        foreach (var f in ds.Filas)
        {
            if (string.IsNullOrWhiteSpace(f.Dni) || string.IsNullOrWhiteSpace(f.Lab)) continue;
            var key = $"{CalidadCodigos.Norm(f.Dx)}|{f.Lab}";
            if (!mensajes.TryGetValue(key, out var msg)) continue;
            if (!ds.EsDuplicadoDniDxLab(f)) continue;
            yield return Obs(f, "Duplicados", $"DUP-{key}", msg, "Un solo registro por paciente/DX/LAB en el periodo");
        }
    }

    private static IEnumerable<CalidadObservacionVm> ReglasHemoglobina(CalidadDataset ds)
    {
        foreach (var f in ds.Filas)
        {
            if (CalidadCodigos.DxIn(f.Dx, "85018", "85018.01"))
            {
                var anios = (f.FechaAtencion - f.FechaNacimiento).TotalDays / 365.25;
                if (anios > 3) continue;

                if (!string.IsNullOrWhiteSpace(f.Lab))
                    yield return Obs(f, "Hemoglobina", "HB-LAB-SOBRANTE",
                        "85018.01 ELIMINAR VALOR LAB", "Hemoglobina no lleva LAB (COQUITO)");

                if (!f.Hemoglobina.HasValue)
                    yield return Obs(f, "Hemoglobina", "HB-SIN-RESULTADO",
                        "85018.01 SIN RESULTADO DE HEMOGLOBINA (AGREGAR RESULTADO HGB)",
                        "Registrar valor en columna Hemoglobina");
            }

            if (CalidadCodigos.DxEq(f.Dx, "D509") && CalidadCodigos.EsDefinitivo(f.Tdx))
            {
                var labOk = f.Lab is "LEV" or "SEV" or "MOD" or "PR";
                if (!labOk)
                    yield return Obs(f, "Hemoglobina", "ANEMIA-LAB",
                        "VALOR LAB INCORRECTO ANEMIA",
                        "LAB esperado: LEV, SEV, MOD o PR (COQUITO)");
            }
        }
    }

    private static IEnumerable<CalidadObservacionVm> ReglasVitaminaTamizaje(CalidadDataset ds)
    {
        foreach (var f in ds.Filas)
        {
            if (CoquitoVitaminaCatalog.EsCodigoVitaminaA(f.Dx) && CalidadCodigos.EsDefinitivo(f.Tdx))
            {
                if (string.IsNullOrWhiteSpace(f.Lab))
                {
                    yield return Obs(f, "VitaminaTamizaje", "VA-COD-SIN-LAB",
                        "99199.27 SIN VALOR LAB — corregir en HISMINSA (COQUITO: VA1 o VA2)",
                        CoquitoVitaminaCatalog.TextoLabEsperado());
                    continue;
                }

                if (CoquitoVitaminaCatalog.EsLabUiEnValorLab(f.Lab))
                {
                    yield return Obs(f, "VitaminaTamizaje", "VA-LAB-UI-EN-CAMPO",
                        $"99199.27 LAB '{f.Lab}' incorrecto — no registrar UI (100000/200000) en Valor_Lab",
                        CoquitoVitaminaCatalog.TextoLabEsperado());
                    continue;
                }

                var labVa = CoquitoVitaminaCatalog.NormalizarLab(f.Lab);
                if (labVa == null)
                {
                    yield return Obs(f, "VitaminaTamizaje", "VA-LAB-INVALIDO",
                        $"99199.27 LAB '{f.Lab}' inválido — COQUITO solo acepta VA1 o VA2 (también V01/V02)",
                        CoquitoVitaminaCatalog.TextoLabEsperado());
                    continue;
                }

                if (f.TipoEdad == "M" && !CoquitoVitaminaCatalog.EdadPermitida(f.EdadReg))
                {
                    yield return Obs(f, "VitaminaTamizaje", "VA-EDAD",
                        $"VITAMINA A en niño(a) {f.EdadReg} meses — COQUITO solo a los 6 y 12 meses",
                        "Vitamina A: 6M (VA1) y 12M (VA2)");
                    continue;
                }

                var esperado = CoquitoVitaminaCatalog.LabEsperadoCoquito(f.EdadReg);
                if (esperado != null && !string.Equals(labVa, esperado, StringComparison.OrdinalIgnoreCase))
                {
                    yield return Obs(f, "VitaminaTamizaje", $"VA-LAB-{f.EdadReg}M",
                        $"VITAMINA A {f.EdadReg}M — recibió {f.Lab}, COQUITO espera {esperado}",
                        $"Registrar 99199.27 con LAB {esperado}");
                }
            }

            if (f.TipoEdad == "M" && f.EdadReg == 6 &&
                CalidadCodigos.DxEq(f.Dx, "99381") && CalidadCodigos.EsDefinitivo(f.Tdx) &&
                !ds.CitaTieneVitaminaA(f.IdCita))
            {
                yield return Obs(f, "VitaminaTamizaje", "CTRL-6M-SIN-VA",
                    "CONTROL CRED 6M SIN VITAMINA VA1",
                    "Registrar 99199.27 con LAB VA1 según COQUITO");
            }
        }
    }

    private static IEnumerable<CalidadObservacionVm> ReglasPlanificacion(CalidadDataset ds)
    {
        foreach (var f in ds.Filas)
        {
            if (CoquitoEdadDiagnostico.EsNinoCred(f) &&
                CalidadCodigos.DxIn(f.Dx, "99208", "99208.04", "99208.05", "99208.06", "Z30") &&
                CalidadCodigos.EsDefinitivo(f.Tdx))
            {
                yield return Obs(f, "CoquitoEdad", "DX-PLAN-NINO",
                    $"PLANIFICACIÓN ({f.Dx}) en niño(a) {f.EdadTexto} — según COQUITO ese diagnóstico no debería ir aquí",
                    "Planificación familiar no aplica a CRED pediátrico");
                continue;
            }

            if (CalidadCodigos.DxEq(f.Dx, "99208.04") && CalidadCodigos.EsDefinitivo(f.Tdx) &&
                f.Lab != "1")
                yield return Obs(f, "Planificacion", "PLAN-MENSUAL",
                    "PLANI. MENSUAL: 99208.04 CORREGIR VALOR LAB", "LAB = 1");

            if (CalidadCodigos.DxEq(f.Dx, "99208.05") && CalidadCodigos.EsDefinitivo(f.Tdx) &&
                f.Lab != "1")
                yield return Obs(f, "Planificacion", "PLAN-TRIM",
                    "PLANI. TRIMESTRAL: 99208.05 CORREGIR VALOR LAB", "LAB = 1");
        }
    }

    private static IEnumerable<CalidadObservacionVm> ReglasMaterno(CalidadDataset ds)
    {
        foreach (var f in ds.Filas)
        {
            if (CoquitoEdadDiagnostico.EsNinoCred(f) &&
                CalidadCodigos.DxIn(f.Dx, "99199.26", "99199.18", "87342") &&
                CalidadCodigos.EsDefinitivo(f.Tdx))
            {
                yield return Obs(f, "CoquitoEdad", "DX-MAT-NINO",
                    $"CÓDIGO MATERNO ({f.Dx}) en niño(a) {f.EdadTexto} — según COQUITO ese diagnóstico no debería ir aquí",
                    "Tamizaje/suplementación materna aplica a gestante, no a niño CRED");
                continue;
            }

            if (CalidadCodigos.DxEq(f.Dx, "87342") && f.Lab is not "RN" and not "RP")
                yield return Obs(f, "Materno", "MAT-TAMIZ",
                    "Columna Lab. falta toma de Pruebas resultado (RN o RP)", "LAB: RN o RP");

            if (CalidadCodigos.DxIn(f.Dx, "99199.26", "99199.18") && string.IsNullOrWhiteSpace(f.Lab))
                yield return Obs(f, "Materno", "MAT-SUPL-LAB",
                    "Columna Lab. falta nro suplementación", "Indicar número de suplemento");
        }
    }

    private static IEnumerable<CalidadObservacionVm> ReglasCoquitoEdad(CalidadDataset ds)
    {
        foreach (var f in ds.Filas)
        {
            if (!CalidadCodigos.EsDefinitivo(f.Tdx)) continue;

            if (!CoquitoEdadDiagnostico.DxPermitidoPorEdad(f, out var msgDx, out var espDx))
                yield return Obs(f, "CoquitoEdad", "DX-EDAD", msgDx!, espDx);

            if (!CoquitoEdadDiagnostico.LabCredCoherente(f, out var msgLab, out var espLab))
                yield return Obs(f, "CoquitoEdad", "LAB-EDAD", msgLab!, espLab);

            if (!CoquitoEdadDiagnostico.SuplementacionEdadValida(f, out var msgSupl, out var espSupl))
                yield return Obs(f, "CoquitoEdad", "SUPL-EDAD-RANGO", msgSupl!, espSupl);

            if (!CoquitoEdadDiagnostico.TamizajeHbEdadValida(f, out var msgHb, out var espHb))
                yield return Obs(f, "CoquitoEdad", "HB-EDAD", msgHb!, espHb);
        }
    }

    private static IEnumerable<CalidadObservacionVm> ReglasVacunasCod(CalidadDataset ds)
    {
        foreach (var f in ds.Filas)
        {
            if (!CalidadCodigos.EsDefinitivo(f.Tdx)) continue;

            if (CoquitoCodCatalog.EsCodigoVacuna(f.Dx) &&
                !CoquitoVacunaCatalog.EsLoteValido(f.Dx, f.CodigoLote))
            {
                yield return Obs(f, "Vacunas", "VAC-LOTE",
                    $"VACUNA ({f.Dx}) en lote {f.CodigoLote ?? "—"} — según COQUITO debe ir en lote ACT",
                    CoquitoVacunaCatalog.EsAntirrabica(f.Dx)
                        ? "Antirrábica (90675): cualquier lote"
                        : $"Esquema pediátrico: lote {CoquitoVacunaCatalog.LoteEsquemaPediatrico} (SYMAD)");
            }

            if (!CoquitoCodCatalog.VacunaCoherenteEdad(f, out var msgVac, out var espVac))
                yield return Obs(f, "Vacunas", "VAC-EDAD", msgVac!, espVac);

            if (!CoquitoCodCatalog.IntervencionCodCoherente(f, out var msgCod, out var espCod))
                yield return Obs(f, "ConsejeriaCod", "COD-EDAD", msgCod!, espCod);
        }
    }

    private static CalidadObservacionVm Obs(
        CalidadFila f, string categoria, string codigo, string mensaje, string? esperado = null) => new()
    {
        Id = $"{f.IdCita}-{codigo}-{CalidadCodigos.Norm(f.Dx)}-{f.Lab}",
        Categoria = categoria,
        CodigoError = codigo,
        Mensaje = mensaje,
        EsperadoCoquito = esperado,
        Microred = f.Microred,
        Establecimiento = f.Establecimiento,
        TipoDoc = f.TipoDoc,
        Dni = f.Dni,
        Paciente = f.Paciente,
        FechaAtencion = f.FechaAtencion.ToString("yyyy-MM-dd"),
        IdCita = f.IdCita,
        Dx = f.Dx,
        Lab = f.Lab,
        EdadTexto = f.EdadTexto,
        Personal = f.Personal,
        CodigoLote = f.CodigoLote,
        Trazabilidad = f.TrazabilidadTexto,
        Pagina = f.Pagina,
        Registro = f.Registro
    };

    public static string LabelCategoria(string cat) => cat switch
    {
        "ControlesCRED" => "Controles CRED",
        "Suplementacion" => "Suplementación",
        "Duplicados" => "Duplicados",
        "Hemoglobina" => "Hemoglobina / anemia",
        "VitaminaTamizaje" => "Vitamina A / tamizaje",
        "Planificacion" => "Planificación familiar",
        "Materno" => "Materno",
        "CoquitoEdad" => "COQUITO — DX / edad",
        "Vacunas" => "Vacunas (COD)",
        "ConsejeriaCod" => "Consejería / COD",
        _ => cat
    };
}
