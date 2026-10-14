using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Services.CredCalidad;

/// <summary>Reglas tratamiento de anemia — NTS 213-2024 (meses 6–18).</summary>
public static class CredCalidadReglasAnemiaTratamiento
{
    public static IEnumerable<CalidadObservacionVm> Evaluar(CalidadDataset ds)
    {
        foreach (var visita in CoquitoAnemiaTratamientoCatalog.Visitas)
        {
            foreach (var obs in EvaluarVisita(ds, visita))
                yield return obs;
        }
    }

    private static IEnumerable<CalidadObservacionVm> EvaluarVisita(
        CalidadDataset ds, AnemiaTratVisitaDef v)
    {
        var edadLabel = CoquitoAnemiaTratamientoCatalog.EdadLabel(v);
        var mesTag = $"{v.EdadMeses}M";
        var auditados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var f in ds.Filas)
        {
            if (!ds.EsPacienteAnemiaTratamiento(f.Dni))
                continue;

            // Solo auditar filas en la edad de esta visita (evita D509×12 en mes 7–18M)
            if (!CoquitoAnemiaTratamientoCatalog.EsEdadVisita(f, v))
                continue;

            if (!CoquitoAnemiaTratamientoCatalog.PertenecePaquete(f, v))
                continue;

            if (CoquitoAnemiaTratamientoCatalog.EsCodigoSinLabObligatorio(f.Dx) &&
                !string.IsNullOrWhiteSpace(f.Lab) &&
                !CoquitoAnemiaTratamientoCatalog.EsCodigoAnemia(f.Dx))
            {
                yield return Obs(f, v, "LAB",
                    $"{f.Dx} NO DEBE LLEVAR VALOR LAB — anemia {edadLabel} (HIS)",
                    $"{CoquitoAnemiaTratamientoCatalog.Descripcion(f.Dx)} va sin LAB");
            }

            if (CoquitoAnemiaTratamientoCatalog.EsCodigoAnemia(f.Dx))
            {
                if (!CoquitoAnemiaTratamientoCatalog.LabValidoEnVisita(f, v))
                {
                    var labs = string.Join("/", v.LabsAnemia ?? CoquitoAnemiaTratamientoCatalog.LabsSeveridad);
                    yield return Obs(f, v, "LAB-ANEMIA",
                        $"{f.Dx} en {edadLabel} — LAB {f.Lab ?? "vacío"} incorrecto (esperado {labs})",
                        $"{f.Dx} LAB {labs} (HIS anemia {edadLabel})");
                }

                if (v.RequiereDxAnemia &&
                    !CoquitoAnemiaTratamientoCatalog.TipoAnemiaEsperado(v, f.Tdx))
                {
                    yield return Obs(f, v, "TDX",
                        $"{f.Dx} en {edadLabel} — tipo {f.Tdx ?? "vacío"} incorrecto",
                        v.AnemiaDxDefinitivo ? "tipo D (inicio tratamiento)" : "tipo R (seguimiento)");
                }
            }

            if (CoquitoAnemiaTratamientoCatalog.ItemsParaCodigo(f.Dx, v).Any() &&
                !CoquitoAnemiaTratamientoCatalog.LabValidoEnVisita(f, v))
            {
                var slug = CoquitoAnemiaTratamientoCatalog.CodigoObs(f.Dx);
                var esperado = string.Join(" o ",
                    CoquitoAnemiaTratamientoCatalog.ItemsParaCodigo(f.Dx, v).Select(FormatearItemEsperado));
                yield return Obs(f, v, $"LAB-{slug}",
                    $"{f.Dx} en {edadLabel} — LAB {f.Lab ?? "vacío"} incorrecto",
                    $"{f.Dx}: {esperado} (HIS anemia {edadLabel})");
            }
        }

        foreach (var dni in ds.DnisAnemiaTratamiento())
        {
            var clave = $"{dni}|{v.EdadMeses}";
            if (auditados.Contains(clave))
                continue;

            var filasMes = ds.FilasPacienteMesEdad(dni, v.EdadMeses).ToList();
            if (filasMes.Count == 0)
                continue;

            if (!filasMes.Any(f => CoquitoAnemiaTratamientoCatalog.TieneActividadMes(f, v)))
                continue;

            var representante = filasMes.FirstOrDefault(f =>
                CoquitoAnemiaTratamientoCatalog.EsVigenteAuditoria(f.FechaNacimiento));

            if (representante == null)
                continue;

            auditados.Add(clave);

            foreach (var obs in EvaluarDuplicados(representante, v, filasMes, mesTag))
                yield return obs;

            if (v.RequiereDxAnemia)
            {
                if (ds.PacienteMesEdadTieneAnemiaDuplicada(dni, v.EdadMeses))
                {
                    yield return Obs(representante, v, "DX-DUP",
                        $"ANEMIA {mesTag} — D509 y D649 en el mismo mes de edad; registrar solo uno (HIS)",
                        "D509 (médico) o D649 (IPRESS sin médico), no ambos");
                }

                if (!ds.PacienteMesEdadTieneAnemiaDx(dni, v.EdadMeses))
                {
                    yield return Obs(representante, v, "FALTA-DX",
                        $"ANEMIA {mesTag} — falta D509 o D649 con LAB {string.Join("/", v.LabsAnemia ?? CoquitoAnemiaTratamientoCatalog.LabsSeveridad)}",
                        CoquitoAnemiaTratamientoCatalog.TextoPaqueteEsperado(v));
                }
                else if (!ds.PacienteMesEdadTipoAnemiaValido(dni, v.EdadMeses, v))
                {
                    yield return Obs(representante, v, "TDX",
                        $"ANEMIA {mesTag} — D509/D649 con tipo diagnóstico incorrecto",
                        v.AnemiaDxDefinitivo ? "tipo D en inicio (6M)" : v.EdadMeses == 12 ? "tipo R con LAB PR" : "tipo R");
                }
            }

            foreach (var item in v.Paquete)
            {
                if (ds.PacienteMesEdadTieneItemAnemia(dni, v.EdadMeses, item))
                    continue;

                var slug = CoquitoAnemiaTratamientoCatalog.CodigoObs(item.Codigo);
                var labTxt = item.LabTipo == CredLabTipo.LabExacto ? $" LAB {item.LabValor}" : "";
                yield return Obs(representante, v, $"FALTA-{slug}",
                    $"ANEMIA {mesTag} — falta {item.Codigo}{labTxt} en mes {v.EdadMeses}M (puede ser otra Id_Cita)",
                    CoquitoAnemiaTratamientoCatalog.TextoPaqueteEsperado(v));
            }

            if (v.Alternativas != null)
            {
                foreach (var alt in v.Alternativas)
                {
                    if (ds.PacienteMesEdadTieneAlternativaAnemia(dni, v.EdadMeses, alt))
                        continue;

                    var codigos = string.Join(" o ", alt.Codigos);
                    yield return Obs(representante, v, "FALTA-HB",
                        $"ANEMIA {mesTag} — falta dosaje Hb ({codigos}) en mes {v.EdadMeses}M",
                        CoquitoAnemiaTratamientoCatalog.TextoPaqueteEsperado(v));
                }
            }
        }
    }

    private static IEnumerable<CalidadObservacionVm> EvaluarDuplicados(
        CalidadFila representante, AnemiaTratVisitaDef v, List<CalidadFila> filasMes, string mesTag)
    {
        var hierroPorLab = filasMes
            .Where(f => CalidadCodigos.DxEq(f.Dx, CoquitoAnemiaTratamientoCatalog.TratamientoHierro) &&
                        !string.IsNullOrWhiteSpace(f.Lab))
            .GroupBy(f => f.Lab!.Trim(), StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1);

        foreach (var grupo in hierroPorLab)
        {
            yield return Obs(representante, v, "DUP-HIERRO",
                $"ANEMIA {mesTag} — 99199.17 LAB {grupo.Key} duplicado ({grupo.Count()} veces) en mes {v.EdadMeses}M — revisar repeticiones/atrasos",
                "Un solo 99199.17 por LAB esperado en el mes de edad (HIS)");
        }

        var anemiaDx = filasMes
            .Where(f => CoquitoAnemiaTratamientoCatalog.EsCodigoAnemia(f.Dx))
            .GroupBy(f => CalidadCodigos.Norm(f.Dx))
            .Where(g => g.Count() > 1);

        foreach (var grupo in anemiaDx)
        {
            yield return Obs(representante, v, "DUP-DX",
                $"ANEMIA {mesTag} — {grupo.Key} repetido ({grupo.Count()} veces) en mes {v.EdadMeses}M",
                "Un solo registro de anemia por mes de edad (tipo R en seguimiento)");
        }

        if (v.EdadMeses == 12)
        {
            var tieneTa = filasMes.Any(f =>
                CalidadCodigos.DxEq(f.Dx, CoquitoAnemiaTratamientoCatalog.TratamientoHierro) &&
                string.Equals(f.Lab, "TA", StringComparison.OrdinalIgnoreCase));
            var tieneUno = filasMes.Any(f =>
                CalidadCodigos.DxEq(f.Dx, CoquitoAnemiaTratamientoCatalog.TratamientoHierro) &&
                string.Equals(f.Lab, "1", StringComparison.OrdinalIgnoreCase));

            if (tieneUno && !tieneTa)
            {
                yield return Obs(representante, v, "FALTA-TA",
                    $"ANEMIA 12M — hay 99199.17 LAB 1 (reinicio) pero falta LAB TA (cierre tratamiento)",
                    "12M: 99199.17 LAB TA + LAB 1 + D509/D649 LAB PR (HIS)");
            }
        }
    }

    private static string FormatearItemEsperado(CredPaqueteItem item) =>
        item.LabTipo == CredLabTipo.LabExacto ? $"LAB {item.LabValor}" : "sin LAB";

    private static CalidadObservacionVm Obs(
        CalidadFila f,
        AnemiaTratVisitaDef v,
        string codigo,
        string mensaje,
        string? esperado) => new()
    {
        Id = $"{f.Dni}-{v.PrefijoObs}-{codigo}-{CalidadCodigos.Norm(f.Dx)}-{f.Lab}-{f.EdadReg}",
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
