using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Services.CredCalidad;

/// <summary>Reglas de calidad CRED &lt;1 año — paquetes mensuales HIS (NTS 238-2025).</summary>
public static class CredCalidadReglasCredMenor1
{
    public static IEnumerable<CalidadObservacionVm> Evaluar(CalidadDataset ds)
    {
        foreach (var visita in CoquitoCredMenor1AnoCatalog.Visitas)
        {
            foreach (var obs in EvaluarVisita(ds, visita))
                yield return obs;
        }
    }

    private static IEnumerable<CalidadObservacionVm> EvaluarVisita(
        CalidadDataset ds, CredMenor1VisitaDef v)
    {
        var citasAuditadas = new HashSet<long>();
        var edadLabel = CoquitoEdadFormato.EtiquetaVisitaCred(v.EdadMeses);

        foreach (var f in ds.Filas)
        {
            var meses = CoquitoEdadDiagnostico.EdadMeses(f);
            if (meses > 11 || meses < 1 || f.TipoEdad == "D")
                continue;

            if (ds.EsPacientePrematuro(f.Dni) &&
                (!v.RequiereControlPersonal ||
                 CalidadCodigos.DxEq(f.Dx, CoquitoCredMenor1AnoCatalog.SuplementacionHierro)))
                continue;

            if (ds.EsPacienteAnemiaTratamiento(f.Dni) &&
                (!v.RequiereControlPersonal ||
                 CalidadCodigos.DxEq(f.Dx, CoquitoCredMenor1AnoCatalog.SuplementacionHierro)))
                continue;

            if (!CoquitoCredMenor1AnoCatalog.PertenecePaquete(f, v))
                continue;

            if (CoquitoCredMenor1AnoCatalog.EsComboValidoEnEdadPaciente(f) &&
                !CoquitoCredMenor1AnoCatalog.EsEdadVisita(f, v))
                continue;

            if (!CoquitoCredMenor1AnoCatalog.EsEdadVisita(f, v))
            {
                if (!CoquitoCredMenor1AnoCatalog.DebeValidarEdad(ds, f, v))
                    continue;

                yield return Obs(f, v, "EDAD",
                    $"{f.Dx} ({CoquitoCredMenor1AnoCatalog.Descripcion(f.Dx)}) en {f.EdadTexto} — solo aplica a CRED {edadLabel}",
                    CoquitoCredMenor1AnoCatalog.TextoPaqueteEsperado(v, licenciada: false));
                continue;
            }

            if (CoquitoCredMenor1AnoCatalog.EsCodigoSinLabObligatorio(f.Dx) &&
                !string.IsNullOrWhiteSpace(f.Lab))
            {
                yield return Obs(f, v, "LAB",
                    $"{f.Dx} NO DEBE LLEVAR VALOR LAB — CRED {edadLabel} (HIS)",
                    $"{CoquitoCredMenor1AnoCatalog.Descripcion(f.Dx)} va sin LAB");
            }

            if (CalidadCodigos.DxEq(f.Dx, CoquitoCredMenor1AnoCatalog.CodigoControlTecnico) &&
                v.RequiereControlPersonal &&
                CoquitoCredMenor1AnoCatalog.EsEdadVisita(f, v) &&
                !CoquitoCredMenor1AnoCatalog.LabCoincide(f.Lab, v.LabControl))
            {
                yield return Obs(f, v, "LAB-99211",
                    $"99211 en {edadLabel} — LAB {f.Lab ?? "vacío"} incorrecto (técnico enfermería)",
                    CoquitoCredMenor1AnoCatalog.TextoControlTecnicoEsperado(v));
            }

            if (CalidadCodigos.DxEq(f.Dx, CoquitoCredMenor1AnoCatalog.CodigoCredMenor1) &&
                v.RequiereControlPersonal &&
                CoquitoCredMenor1AnoCatalog.EsEdadVisita(f, v) &&
                !CoquitoCredMenor1AnoCatalog.LabCoincide(f.Lab, v.LabControl))
            {
                yield return Obs(f, v, "LAB-99381",
                    $"99381 en {edadLabel} — LAB {f.Lab ?? "vacío"} incorrecto (control nº {v.LabControl})",
                    $"99381 LAB {v.LabControl} (HIS CRED {edadLabel})");
            }

            if (CoquitoCredMenor1AnoCatalog.EsEdadVisita(f, v) &&
                CoquitoCredMenor1AnoCatalog.ItemsParaCodigo(f.Dx, v).Any() &&
                !CoquitoCredMenor1AnoCatalog.LabValidoEnVisita(f, v))
            {
                var slug = CoquitoCredMenor1AnoCatalog.CodigoObs(f.Dx);
                var esperado = string.Join(" o ",
                    CoquitoCredMenor1AnoCatalog.ItemsParaCodigo(f.Dx, v).Select(FormatearItemEsperado));
                yield return Obs(f, v, $"LAB-{slug}",
                    $"{f.Dx} en {edadLabel} — LAB {f.Lab ?? "vacío"} incorrecto",
                    $"{f.Dx}: {esperado} (HIS CRED {edadLabel})");
            }
        }

        foreach (var (idCita, filas) in ds.PorCita)
        {
            if (citasAuditadas.Contains(idCita))
                continue;

            if (!CoquitoCredMenor1AnoCatalog.EsCitaVisita(ds, idCita, v))
                continue;

            var representante = filas.FirstOrDefault(f =>
                CoquitoCredMenor1AnoCatalog.EsEdadVisita(f, v) &&
                CoquitoCredMenor1AnoCatalog.EsVigenteAuditoria(f.FechaNacimiento) &&
                CalidadCodigos.EsDefinitivo(f.Tdx));

            if (representante == null)
                continue;

            if (ds.EsPacientePrematuro(representante.Dni) && !v.RequiereControlPersonal)
                continue;

            if (ds.EsPacienteAnemiaTratamiento(representante.Dni) && !v.RequiereControlPersonal)
                continue;

            citasAuditadas.Add(idCita);
            var licenciada = CoquitoCredMenor1AnoCatalog.EsCitaLicenciada(ds, idCita);

            if (v.RequiereControlPersonal)
            {
                if (licenciada && CoquitoCredMenor1AnoCatalog.EsCitaTecnico(ds, idCita))
                {
                    yield return Obs(representante, v, "DX-DUP",
                        $"CRED {v.EdadMeses}M — Z001 y 99211 juntos en Id_Cita {idCita}; Z001 sin LAB (licenciada) o 99211 LAB {v.LabControl} (técnico)",
                        CoquitoCredMenor1AnoCatalog.TextoPaqueteEsperado(v, licenciada));
                }

                if (!CoquitoCredMenor1AnoCatalog.CitaTieneControlPersonal(ds, idCita, v))
                {
                    if (CoquitoCredMenor1AnoCatalog.EsCitaTecnico(ds, idCita))
                    {
                        yield return Obs(representante, v, "FALTA-99211",
                            $"CRED {v.EdadMeses}M — 99211 sin LAB {v.LabControl} en Id_Cita {idCita}",
                            CoquitoCredMenor1AnoCatalog.TextoControlTecnicoEsperado(v));
                    }
                    else
                    {
                        yield return Obs(representante, v, "FALTA-ENF",
                            $"CRED {v.EdadMeses}M — falta Z001 (sin LAB) o 99211 LAB {v.LabControl} en Id_Cita {idCita}",
                            CoquitoCredMenor1AnoCatalog.TextoPaqueteEsperado(v, licenciada));
                    }
                }

                if (!CoquitoCredMenor1AnoCatalog.CitaTieneItem(ds, idCita,
                        new(CoquitoCredMenor1AnoCatalog.CodigoCredMenor1, CredLabTipo.LabExacto, v.LabControl)))
                {
                    yield return Obs(representante, v, "FALTA-99381",
                        $"CRED {v.EdadMeses}M — falta 99381 LAB {v.LabControl} en Id_Cita {idCita}",
                        CoquitoCredMenor1AnoCatalog.TextoPaqueteEsperado(v, licenciada));
                }
            }

            foreach (var paqueteItem in CoquitoCredMenor1AnoCatalog.ItemsPaquete(ds, idCita, v))
            {
                if (ds.EsPacientePrematuro(representante.Dni) &&
                    CalidadCodigos.DxEq(paqueteItem.Codigo, CoquitoCredMenor1AnoCatalog.SuplementacionHierro))
                    continue;

                if (ds.EsPacienteAnemiaTratamiento(representante.Dni) &&
                    CalidadCodigos.DxEq(paqueteItem.Codigo, CoquitoCredMenor1AnoCatalog.SuplementacionHierro))
                    continue;

                if (CoquitoCredMenor1AnoCatalog.CitaTieneItem(ds, idCita, paqueteItem))
                    continue;

                var slug = CoquitoCredMenor1AnoCatalog.CodigoObs(paqueteItem.Codigo);
                var labTxt = paqueteItem.LabTipo == CredLabTipo.LabExacto
                    ? $" LAB {paqueteItem.LabValor}"
                    : "";
                yield return Obs(representante, v, $"FALTA-{slug}",
                    $"CRED {CoquitoEdadFormato.EtiquetaVisitaCred(v.EdadMeses)} — falta {paqueteItem.Codigo}{labTxt} ({CoquitoCredMenor1AnoCatalog.Descripcion(paqueteItem.Codigo)}) en Id_Cita {idCita}",
                    CoquitoCredMenor1AnoCatalog.TextoPaqueteEsperado(v, licenciada));
            }

            if (v.Alternativas == null)
                continue;

            foreach (var alt in v.Alternativas)
            {
                if (CoquitoCredMenor1AnoCatalog.CitaTieneAlternativa(ds, idCita, alt))
                    continue;

                var codigos = string.Join(" o ", alt.Codigos);
                yield return Obs(representante, v, "FALTA-HB",
                    $"CRED {v.EdadMeses}M — falta dosaje Hb ({codigos}) en Id_Cita {idCita}",
                    CoquitoCredMenor1AnoCatalog.TextoPaqueteEsperado(v, licenciada));
            }
        }
    }

    private static string FormatearItemEsperado(CredPaqueteItem item) =>
        item.LabTipo == CredLabTipo.LabExacto
            ? $"LAB {item.LabValor}"
            : "sin LAB";

    private static CalidadObservacionVm Obs(
        CalidadFila f,
        CredMenor1VisitaDef v,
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
