using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Services.CredCalidad;

/// <summary>Reglas CRED 5–11 años — paquetes HIS (NTS 238-2025).</summary>
public static class CredCalidadReglasCred5A11
{
    public static IEnumerable<CalidadObservacionVm> Evaluar(CalidadDataset ds)
    {
        foreach (var visita in CoquitoCred5A11AnosCatalog.Visitas)
        {
            foreach (var obs in EvaluarVisita(ds, visita))
                yield return obs;
        }
    }

    private static IEnumerable<CalidadObservacionVm> EvaluarVisita(
        CalidadDataset ds, Cred1A4VisitaDef v)
    {
        var citasAuditadas = new HashSet<long>();
        var edadLabel = CoquitoCred5A11AnosCatalog.EdadLabel(v);
        var mesTag = $"{v.EdadMeses}M";
        var slugCred = CoquitoCred5A11AnosCatalog.CodigoObs(v.CodigoCred);

        foreach (var f in ds.Filas)
        {
            if (f.TipoEdad == "D")
                continue;

            var meses = CoquitoEdadDiagnostico.EdadMeses(f);
            if (meses < 59)
                continue;

            if (!CoquitoCred5A11AnosCatalog.PertenecePaquete(f, v))
                continue;

            if (CoquitoCred5A11AnosCatalog.EsComboValidoEnEdadPaciente(f) &&
                !CoquitoCred5A11AnosCatalog.EsEdadVisita(f, v))
                continue;

            if (!CoquitoCred5A11AnosCatalog.EsEdadVisita(f, v))
            {
                if (!CoquitoCred5A11AnosCatalog.DebeValidarEdad(ds, f, v))
                    continue;

                yield return Obs(f, v, "EDAD",
                    $"{f.Dx} ({CoquitoCred5A11AnosCatalog.Descripcion(f.Dx)}) en {f.EdadTexto} — solo aplica a CRED {edadLabel}",
                    CoquitoCred5A11AnosCatalog.TextoPaqueteEsperado(v, licenciada: false));
                continue;
            }

            if (CoquitoCred5A11AnosCatalog.EsCodigoSinLabObligatorio(f.Dx) &&
                !string.IsNullOrWhiteSpace(f.Lab))
            {
                yield return Obs(f, v, "LAB",
                    $"{f.Dx} NO DEBE LLEVAR VALOR LAB — CRED {edadLabel} (HIS)",
                    $"{CoquitoCred5A11AnosCatalog.Descripcion(f.Dx)} va sin LAB");
            }

            if (v.RequiereControlPersonal &&
                CalidadCodigos.DxEq(f.Dx, CoquitoCred5A11AnosCatalog.CodigoControlTecnico) &&
                CoquitoCred5A11AnosCatalog.EsEdadVisita(f, v) &&
                !CoquitoCred5A11AnosCatalog.LabCoincide(f.Lab, v.LabControl))
            {
                yield return Obs(f, v, "LAB-99211",
                    $"99211 en {edadLabel} — LAB {f.Lab ?? "vacío"} incorrecto (técnico enfermería)",
                    CoquitoCred5A11AnosCatalog.TextoControlTecnicoEsperado(v));
            }

            if (v.RequiereControlPersonal &&
                CalidadCodigos.DxEq(f.Dx, v.CodigoCred) &&
                CoquitoCred5A11AnosCatalog.EsEdadVisita(f, v) &&
                !CoquitoCred5A11AnosCatalog.LabCoincide(f.Lab, v.LabControl))
            {
                yield return Obs(f, v, $"LAB-{slugCred}",
                    $"{v.CodigoCred} en {edadLabel} — LAB {f.Lab ?? "vacío"} incorrecto (control nº {v.LabControl})",
                    $"{v.CodigoCred} LAB {v.LabControl} (HIS {edadLabel})");
            }

            if (CoquitoCred5A11AnosCatalog.EsEdadVisita(f, v) &&
                CoquitoCred5A11AnosCatalog.ItemsParaCodigo(f.Dx, v).Any() &&
                !CoquitoCred5A11AnosCatalog.LabValidoEnVisita(f, v))
            {
                var slug = CoquitoCred5A11AnosCatalog.CodigoObs(f.Dx);
                var esperado = string.Join(" o ",
                    CoquitoCred5A11AnosCatalog.ItemsParaCodigo(f.Dx, v).Select(FormatearItemEsperado));
                yield return Obs(f, v, $"LAB-{slug}",
                    $"{f.Dx} en {edadLabel} — LAB {f.Lab ?? "vacío"} incorrecto",
                    $"{f.Dx}: {esperado} (HIS {edadLabel})");
            }
        }

        foreach (var (idCita, filas) in ds.PorCita)
        {
            if (citasAuditadas.Contains(idCita))
                continue;

            if (!CoquitoCred5A11AnosCatalog.EsCitaVisita(ds, idCita, v))
                continue;

            var representante = filas.FirstOrDefault(f =>
                CoquitoCred5A11AnosCatalog.EsEdadVisita(f, v) &&
                CoquitoCred5A11AnosCatalog.EsVigenteAuditoria(f.FechaNacimiento) &&
                CalidadCodigos.EsDefinitivo(f.Tdx));

            if (representante == null)
                continue;

            citasAuditadas.Add(idCita);
            var licenciada = CoquitoCred5A11AnosCatalog.EsCitaLicenciada(ds, idCita);

            if (v.RequiereControlPersonal)
            {
                if (licenciada && CoquitoCred5A11AnosCatalog.EsCitaTecnico(ds, idCita))
                {
                    yield return Obs(representante, v, "DX-DUP",
                        $"CRED {mesTag} — Z002 y 99211 juntos en Id_Cita {idCita}; Z002 sin LAB (licenciada) o 99211 LAB {v.LabControl} (técnico)",
                        CoquitoCred5A11AnosCatalog.TextoPaqueteEsperado(v, licenciada));
                }

                if (!CoquitoCred5A11AnosCatalog.CitaTieneControlPersonal(ds, idCita, v))
                {
                    if (CoquitoCred5A11AnosCatalog.EsCitaTecnico(ds, idCita))
                    {
                        yield return Obs(representante, v, "FALTA-99211",
                            $"CRED {mesTag} — 99211 sin LAB {v.LabControl} en Id_Cita {idCita}",
                            CoquitoCred5A11AnosCatalog.TextoControlTecnicoEsperado(v));
                    }
                    else
                    {
                        yield return Obs(representante, v, "FALTA-ENF",
                            $"CRED {mesTag} — falta Z002 (sin LAB) o 99211 LAB {v.LabControl} en Id_Cita {idCita}",
                            CoquitoCred5A11AnosCatalog.TextoPaqueteEsperado(v, licenciada));
                    }
                }

                if (!CoquitoCred5A11AnosCatalog.CitaTieneItem(ds, idCita,
                        new(v.CodigoCred, CredLabTipo.LabExacto, v.LabControl)))
                {
                    yield return Obs(representante, v, $"FALTA-{slugCred}",
                        $"CRED {mesTag} — falta {v.CodigoCred} LAB {v.LabControl} en Id_Cita {idCita}",
                        CoquitoCred5A11AnosCatalog.TextoPaqueteEsperado(v, licenciada));
                }
            }

            foreach (var paqueteItem in CoquitoCred5A11AnosCatalog.ItemsPaquete(ds, idCita, v))
            {
                if (CoquitoCred5A11AnosCatalog.CitaTieneItem(ds, idCita, paqueteItem))
                    continue;

                var slug = CoquitoCred5A11AnosCatalog.CodigoObs(paqueteItem.Codigo);
                var labTxt = paqueteItem.LabTipo == CredLabTipo.LabExacto
                    ? $" LAB {paqueteItem.LabValor}"
                    : "";
                yield return Obs(representante, v, $"FALTA-{slug}",
                    $"CRED {mesTag} — falta {paqueteItem.Codigo}{labTxt} ({CoquitoCred5A11AnosCatalog.Descripcion(paqueteItem.Codigo)}) en Id_Cita {idCita}",
                    CoquitoCred5A11AnosCatalog.TextoPaqueteEsperado(v, licenciada));
            }

            if (v.Alternativas != null)
            {
                foreach (var alt in v.Alternativas)
                {
                    if (CoquitoCred5A11AnosCatalog.CitaTieneAlternativa(ds, idCita, alt))
                        continue;

                    var codigos = string.Join(" o ", alt.Codigos);
                    yield return Obs(representante, v, "FALTA-HB",
                        $"CRED {mesTag} — falta dosaje Hb ({codigos}) en Id_Cita {idCita}",
                        CoquitoCred5A11AnosCatalog.TextoPaqueteEsperado(v, licenciada));
                }
            }

            if (v.AlternativasExcluyentes != null)
            {
                foreach (var alt in v.AlternativasExcluyentes)
                {
                    if (CoquitoCred5A11AnosCatalog.CitaTieneTodosAlternativa(ds, idCita, alt))
                    {
                        yield return Obs(representante, v, "DX-DUP-PARAS",
                            $"CRED {mesTag} — {string.Join(" y ", alt.Codigos)} juntos en Id_Cita {idCita}; solo realizar uno de los 2 exámenes (HIS)",
                            $"{alt.Codigos[0]} o {alt.Codigos[1]}, no ambos");
                        continue;
                    }

                    if (!CoquitoCred5A11AnosCatalog.CitaTieneAlternativa(ds, idCita, alt))
                    {
                        var codigos = string.Join(" o ", alt.Codigos);
                        yield return Obs(representante, v, "FALTA-PARAS",
                            $"CRED {mesTag} — falta examen parasitológico ({codigos}) en Id_Cita {idCita}",
                            CoquitoCred5A11AnosCatalog.TextoPaqueteEsperado(v, licenciada));
                    }
                }
            }
        }
    }

    private static string FormatearItemEsperado(CredPaqueteItem item) =>
        item.LabTipo == CredLabTipo.LabExacto
            ? $"LAB {item.LabValor}"
            : "sin LAB";

    private static CalidadObservacionVm Obs(
        CalidadFila f,
        Cred1A4VisitaDef v,
        string codigo,
        string mensaje,
        string? esperado) => new()
    {
        Id = $"{f.IdCita}-{v.PrefijoObs}-{codigo}-{CalidadCodigos.Norm(f.Dx)}-{f.Lab}",
        Categoria = v.Categoria,
        CodigoError = $"{v.PrefijoObs}-{codigo}",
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
}
