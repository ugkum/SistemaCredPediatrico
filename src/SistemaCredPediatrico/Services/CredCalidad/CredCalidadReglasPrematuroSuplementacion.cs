using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Services.CredCalidad;

/// <summary>Reglas suplementación preventiva prematuro/bajo peso — NTS 213-2024.</summary>
public static class CredCalidadReglasPrematuroSuplementacion
{
    public static IEnumerable<CalidadObservacionVm> Evaluar(CalidadDataset ds)
    {
        foreach (var visita in CoquitoPrematuroSuplementacionCatalog.Visitas)
        {
            foreach (var obs in EvaluarVisita(ds, visita))
                yield return obs;
        }
    }

    private static IEnumerable<CalidadObservacionVm> EvaluarVisita(
        CalidadDataset ds, PrematuroSupVisitaDef v)
    {
        var edadLabel = CoquitoPrematuroSuplementacionCatalog.EdadLabel(v);
        var mesTag = $"{v.EdadMeses}M";
        var auditados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var f in ds.Filas)
        {
            if (!ds.EsPacientePrematuro(f.Dni))
                continue;

            if (!CoquitoPrematuroSuplementacionCatalog.PertenecePaquete(f, v))
                continue;

            if (!CoquitoPrematuroSuplementacionCatalog.EsEdadVisita(f, v))
            {
                if (EsCodigoCondicionMes(f, v))
                {
                    yield return Obs(f, v, "EDAD",
                        $"{f.Dx} ({CoquitoPrematuroSuplementacionCatalog.Descripcion(f.Dx)}) en {f.EdadTexto} — condición prematuro/BP solo repite en suplementación {edadLabel}",
                        CoquitoPrematuroSuplementacionCatalog.TextoPaqueteEsperado(v));
                }
                continue;
            }

            if (CoquitoPrematuroSuplementacionCatalog.EsCodigoSinLabObligatorio(f.Dx) &&
                !string.IsNullOrWhiteSpace(f.Lab))
            {
                yield return Obs(f, v, "LAB",
                    $"{f.Dx} NO DEBE LLEVAR VALOR LAB — prematuro {edadLabel} (HIS)",
                    $"{CoquitoPrematuroSuplementacionCatalog.Descripcion(f.Dx)} va sin LAB");
            }

            if (EsCodigoCondicionMes(f, v) &&
                !CoquitoPrematuroSuplementacionCatalog.TipoCondicionEsperado(v.EdadMeses, f.Tdx))
            {
                yield return Obs(f, v, "TDX",
                    $"{f.Dx} en {edadLabel} — tipo {f.Tdx ?? "vacío"} incorrecto (HIS prematuro/BP)",
                    $"{f.Dx} {CoquitoPrematuroSuplementacionCatalog.TextoTipoCondicionEsperado(v.EdadMeses)}");
            }

            if (CoquitoPrematuroSuplementacionCatalog.ItemsParaCodigo(f.Dx, v).Any() &&
                !CoquitoPrematuroSuplementacionCatalog.LabValidoEnVisita(f, v))
            {
                var slug = CoquitoPrematuroSuplementacionCatalog.CodigoObs(f.Dx);
                var esperado = string.Join(" o ",
                    CoquitoPrematuroSuplementacionCatalog.ItemsParaCodigo(f.Dx, v).Select(FormatearItemEsperado));
                yield return Obs(f, v, $"LAB-{slug}",
                    $"{f.Dx} en {edadLabel} — LAB {f.Lab ?? "vacío"} incorrecto",
                    $"{f.Dx}: {esperado} (HIS prematuro {edadLabel})");
            }
        }

        foreach (var dni in ds.DnisPrematuros())
        {
            var clave = $"{dni}|{v.EdadMeses}";
            if (auditados.Contains(clave))
                continue;

            var filasMes = ds.FilasPacienteMesEdad(dni, v.EdadMeses).ToList();
            if (filasMes.Count == 0)
                continue;

            if (!filasMes.Any(f => CoquitoPrematuroSuplementacionCatalog.TieneActividadMes(f, v)))
                continue;

            var representante = filasMes.FirstOrDefault(f =>
                CoquitoPrematuroSuplementacionCatalog.EsVigenteAuditoria(f.FechaNacimiento));

            if (representante == null)
                continue;

            auditados.Add(clave);

            if (ds.PacienteMesEdadTieneCondicionDuplicada(dni, v.EdadMeses))
            {
                yield return Obs(representante, v, "DX-DUP",
                    $"PREMATURO {mesTag} — P073 y P0712/P07.3 en el mismo mes de edad; registrar solo el DX que corresponde",
                    "P073 (prematuro) o P0712 (bajo peso), no ambos (HIS)");
            }

            if (!ds.PacienteMesEdadTieneCondicion(dni, v.EdadMeses))
            {
                yield return Obs(representante, v, "FALTA-DX",
                    $"PREMATURO {mesTag} — falta P0712 o P073 ({CoquitoPrematuroSuplementacionCatalog.TextoTipoCondicionEsperado(v.EdadMeses)}) en mes de edad {v.EdadMeses}M",
                    CoquitoPrematuroSuplementacionCatalog.TextoPaqueteEsperado(v));
            }
            else if (!ds.PacienteMesEdadTipoCondicionValido(dni, v.EdadMeses))
            {
                yield return Obs(representante, v, "TDX",
                    $"PREMATURO {mesTag} — P0712/P073 con tipo diagnóstico incorrecto en mes {v.EdadMeses}M",
                    CoquitoPrematuroSuplementacionCatalog.TextoTipoCondicionEsperado(v.EdadMeses));
            }

            foreach (var item in v.Paquete)
            {
                if (ds.PacienteMesEdadTieneItem(dni, v.EdadMeses, item))
                    continue;

                var slug = CoquitoPrematuroSuplementacionCatalog.CodigoObs(item.Codigo);
                var labTxt = item.LabTipo == CredLabTipo.LabExacto ? $" LAB {item.LabValor}" : "";
                yield return Obs(representante, v, $"FALTA-{slug}",
                    $"PREMATURO {mesTag} — falta {item.Codigo}{labTxt} ({CoquitoPrematuroSuplementacionCatalog.Descripcion(item.Codigo)}) en mes de edad {v.EdadMeses}M (puede ser otra Id_Cita)",
                    CoquitoPrematuroSuplementacionCatalog.TextoPaqueteEsperado(v));
            }

            if (v.Alternativas != null)
            {
                foreach (var alt in v.Alternativas)
                {
                    if (ds.PacienteMesEdadTieneAlternativa(dni, v.EdadMeses, alt))
                        continue;

                    var codigos = string.Join(" o ", alt.Codigos);
                    yield return Obs(representante, v, "FALTA-HB",
                        $"PREMATURO {mesTag} — falta dosaje Hb ({codigos}) en mes de edad {v.EdadMeses}M",
                        CoquitoPrematuroSuplementacionCatalog.TextoPaqueteEsperado(v));
                }
            }
        }
    }

    private static bool EsCodigoCondicionMes(CalidadFila f, PrematuroSupVisitaDef v) =>
        CoquitoPrematuroSuplementacionCatalog.EsCodigoCondicion(f.Dx);

    private static string FormatearItemEsperado(CredPaqueteItem item) =>
        item.LabTipo == CredLabTipo.LabExacto ? $"LAB {item.LabValor}" : "sin LAB";

    private static CalidadObservacionVm Obs(
        CalidadFila f,
        PrematuroSupVisitaDef v,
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
