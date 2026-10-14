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
        obs.AddRange(ReglasAtencionInmediataRn(ds));
        obs.AddRange(ReglasAtencionInmediataRnPrematuro(ds));
        obs.AddRange(ReglasControlRnDias(ds));
        obs.AddRange(CredCalidadReglasCredMenor1.Evaluar(ds));
        obs.AddRange(CredCalidadReglasCred1A4.Evaluar(ds));
        obs.AddRange(CredCalidadReglasCred5A11.Evaluar(ds));
        obs.AddRange(CredCalidadReglasPrematuroSuplementacion.Evaluar(ds));
        obs.AddRange(CredCalidadReglasAnemiaTratamiento.Evaluar(ds));
        obs.AddRange(ReglasSuplementacion(ds));
        obs.AddRange(ReglasSuplementacionAnclaPar(ds));
        obs.AddRange(ReglasSuplementacionFaltante(ds));
        obs.AddRange(ReglasVisitaSoloSuplementacion(ds));
        obs.AddRange(ReglasCodigosObsoletos(ds));
        obs.AddRange(ReglasDuplicados(ds));
        obs.AddRange(ReglasHemoglobina(ds));
        obs.AddRange(ReglasVitaminaTamizaje(ds));
        obs.AddRange(ReglasPlanificacion(ds));
        obs.AddRange(ReglasMaterno(ds));
        obs.AddRange(ReglasCoquitoEdad(ds));
        return ConsolidarObservacionesPaquete(DeduplicarObservaciones(obs));
    }

    private static List<CalidadObservacionVm> DeduplicarObservaciones(List<CalidadObservacionVm> obs)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<CalidadObservacionVm>(obs.Count);
        foreach (var o in obs)
        {
            var key = $"{o.Dni}|{o.IdCita}|{o.CodigoError}|{o.Mensaje}|{CalidadCodigos.Norm(o.Dx ?? "")}|{o.Lab ?? ""}";
            if (seen.Add(key))
                result.Add(o);
        }
        return result;
    }

    /// <summary>
    /// Agrupa faltantes del mismo paquete COQUITO (misma cita + mismo esperado) en una sola fila.
    /// </summary>
    private static List<CalidadObservacionVm> ConsolidarObservacionesPaquete(List<CalidadObservacionVm> obs)
    {
        var resultado = new List<CalidadObservacionVm>(obs.Count);
        var gruposFalta = new Dictionary<string, List<CalidadObservacionVm>>(StringComparer.OrdinalIgnoreCase);

        foreach (var o in obs)
        {
            if (!EsFaltaConsolidable(o))
            {
                resultado.Add(o);
                continue;
            }

            var clave = ClaveConsolidacionPaquete(o);
            if (!gruposFalta.TryGetValue(clave, out var lista))
            {
                lista = new List<CalidadObservacionVm>();
                gruposFalta[clave] = lista;
                resultado.Add(o);
            }
            lista.Add(o);
        }

        for (var i = 0; i < resultado.Count; i++)
        {
            var o = resultado[i];
            if (!EsFaltaConsolidable(o)) continue;

            var clave = ClaveConsolidacionPaquete(o);
            if (!gruposFalta.TryGetValue(clave, out var grupo) || grupo.Count <= 1) continue;

            resultado[i] = MergeGrupoFalta(grupo);
            gruposFalta.Remove(clave);
        }

        return resultado;
    }

    private static bool EsFaltaConsolidable(CalidadObservacionVm o) =>
        o.CodigoError.Contains("FALTA", StringComparison.OrdinalIgnoreCase) &&
        !string.IsNullOrWhiteSpace(o.EsperadoCoquito);

    private static string ClaveConsolidacionPaquete(CalidadObservacionVm o) =>
        $"{o.Dni}|{o.IdCita}|{o.Categoria}|{o.EsperadoCoquito}";

    private static CalidadObservacionVm MergeGrupoFalta(List<CalidadObservacionVm> grupo)
    {
        if (grupo.Count <= 1) return grupo[0];

        var first = grupo[0];
        var items = grupo
            .Select(g => ExtraerItemFaltante(g.Mensaje))
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var prefijo = ExtraerPrefijoFalta(first.Mensaje);
        var mensaje = items.Count > 0
            ? $"{prefijo} — faltan {items.Count} ítem(s): {string.Join("; ", items)}"
            : string.Join(" · ", grupo.Select(g => g.Mensaje).Distinct(StringComparer.OrdinalIgnoreCase));

        var codigos = grupo.Select(g => g.CodigoError).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var codigoError = codigos.Count == 1
            ? codigos[0]
            : $"{first.Categoria}-FALTA-PAQ";

        return new CalidadObservacionVm
        {
            Id = $"{first.IdCita}-{first.Categoria}-FALTA-PAQ",
            Categoria = first.Categoria,
            CodigoError = codigoError,
            Mensaje = mensaje,
            EsperadoCoquito = first.EsperadoCoquito,
            Microred = first.Microred,
            Establecimiento = first.Establecimiento,
            TipoDoc = first.TipoDoc,
            Dni = first.Dni,
            Paciente = first.Paciente,
            FechaAtencion = first.FechaAtencion,
            IdCita = first.IdCita,
            Dx = first.Dx,
            Lab = first.Lab,
            EdadTexto = first.EdadTexto,
            Personal = first.Personal,
            CodigoLote = first.CodigoLote,
            Trazabilidad = first.Trazabilidad,
            Pagina = first.Pagina,
            Registro = first.Registro
        };
    }

    private static string ExtraerPrefijoFalta(string mensaje)
    {
        const string sep = " — ";
        var idx = mensaje.IndexOf(sep, StringComparison.Ordinal);
        if (idx <= 0) return mensaje;
        var resto = mensaje[(idx + sep.Length)..];
        if (resto.StartsWith("falta ", StringComparison.OrdinalIgnoreCase) ||
            resto.StartsWith("faltan ", StringComparison.OrdinalIgnoreCase))
            return mensaje[..idx].Trim();
        return mensaje;
    }

    private static string ExtraerItemFaltante(string mensaje)
    {
        const string marker = "falta ";
        var idx = mensaje.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (idx < 0) return mensaje;

        var rest = mensaje[(idx + marker.Length)..].Trim();
        var enIdx = rest.IndexOf(" en Id_Cita", StringComparison.OrdinalIgnoreCase);
        if (enIdx > 0) rest = rest[..enIdx].Trim();
        return rest;
    }

    private static IEnumerable<CalidadObservacionVm> ReglasControlesCred(CalidadDataset ds)
    {
        foreach (var f in ds.Filas)
        {
            if (!CoquitoEdadDiagnostico.EsNinoCred(f))
                continue;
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

    /// <summary>
    /// Recién nacido 0 día(s): trío 99436 + 99436.02 + 99431 en mismo Id_Cita, sin LAB.
    /// Solo audita nacidos en los últimos años (ver CoquitoRecienNacidoInmediatoCatalog).
    /// </summary>
    private static IEnumerable<CalidadObservacionVm> ReglasAtencionInmediataRn(CalidadDataset ds)
    {
        var citasAuditadas = new HashSet<long>();

        foreach (var f in ds.Filas)
        {
            if (!CoquitoRecienNacidoInmediatoCatalog.EsCodigo(f.Dx))
                continue;

            if (CoquitoRecienNacidoPrematuroCatalog.EsCitaPrematuro(ds, f.IdCita))
                continue;

            if (!string.IsNullOrWhiteSpace(f.Lab))
            {
                yield return Obs(f, "RecienNacido", "RN-INM-LAB",
                    $"{f.Dx} NO DEBE LLEVAR VALOR LAB — atención inmediata RN (HIS ENFERMERÍA)",
                    "99436, 99436.02 y 99431 van sin LAB");
            }

            if (!CoquitoRecienNacidoInmediatoCatalog.EsRn0Dias(f))
            {
                yield return Obs(f, "RecienNacido", "RN-INM-EDAD",
                    $"{f.Dx} ({CoquitoRecienNacidoInmediatoCatalog.Descripcion(f.Dx)}) en {f.EdadTexto} — solo aplica a RN 0 día(s)",
                    CoquitoRecienNacidoInmediatoCatalog.TextoTrioEsperado());
            }
        }

        foreach (var (idCita, filas) in ds.PorCita)
        {
            if (citasAuditadas.Contains(idCita))
                continue;

            if (CoquitoRecienNacidoPrematuroCatalog.EsCitaPrematuro(ds, idCita))
                continue;

            var representante = filas.FirstOrDefault(f =>
                CoquitoRecienNacidoInmediatoCatalog.EsRn0Dias(f) &&
                CoquitoRecienNacidoInmediatoCatalog.EsVigenteAuditoria(f.FechaNacimiento) &&
                CalidadCodigos.EsDefinitivo(f.Tdx));

            if (representante == null)
                continue;

            citasAuditadas.Add(idCita);

            foreach (var codigo in CoquitoRecienNacidoInmediatoCatalog.CodigosRequeridos)
            {
                if (ds.CitaTiene(idCita, codigo))
                    continue;

                var slug = CoquitoRecienNacidoInmediatoCatalog.CodigoObs(codigo);
                yield return Obs(representante, "RecienNacido", $"RN-INM-FALTA-{slug}",
                    $"RN 0 DÍAS — falta {codigo} ({CoquitoRecienNacidoInmediatoCatalog.Descripcion(codigo)}) en Id_Cita {idCita}",
                    CoquitoRecienNacidoInmediatoCatalog.TextoTrioEsperado());
            }
        }
    }

    /// <summary>
    /// RN prematuro: 99436 + 99436.02 + 99431 + (P073 o P0712) en mismo Id_Cita, sin LAB, 0–1 día(s).
    /// </summary>
    private static IEnumerable<CalidadObservacionVm> ReglasAtencionInmediataRnPrematuro(CalidadDataset ds)
    {
        var citasAuditadas = new HashSet<long>();

        foreach (var f in ds.Filas)
        {
            if (!CoquitoRecienNacidoPrematuroCatalog.EsCodigo(f.Dx))
                continue;

            if (!string.IsNullOrWhiteSpace(f.Lab))
            {
                yield return Obs(f, "RecienNacidoPrematuro", "RN-PRE-LAB",
                    $"{f.Dx} NO DEBE LLEVAR VALOR LAB — atención inmediata RN prematuro (HIS)",
                    "99436, 99436.02, 99431, P073 y P0712 van sin LAB");
            }

            if (!CoquitoRecienNacidoPrematuroCatalog.EsEdadPrematuro(f))
            {
                yield return Obs(f, "RecienNacidoPrematuro", "RN-PRE-EDAD",
                    $"{f.Dx} ({CoquitoRecienNacidoPrematuroCatalog.Descripcion(f.Dx)}) en {f.EdadTexto} — solo aplica a RN prematuro 0–1 día(s)",
                    CoquitoRecienNacidoPrematuroCatalog.TextoCuadruploEsperado());
            }
        }

        foreach (var (idCita, filas) in ds.PorCita)
        {
            if (citasAuditadas.Contains(idCita))
                continue;

            if (!CoquitoRecienNacidoPrematuroCatalog.EsCitaPrematuro(ds, idCita))
                continue;

            var representante = filas.FirstOrDefault(f =>
                CoquitoRecienNacidoPrematuroCatalog.EsEdadPrematuro(f) &&
                CoquitoRecienNacidoPrematuroCatalog.EsVigenteAuditoria(f.FechaNacimiento) &&
                CalidadCodigos.EsDefinitivo(f.Tdx));

            if (representante == null)
                continue;

            citasAuditadas.Add(idCita);

            if (ds.CitaTiene(idCita, CoquitoRecienNacidoPrematuroCatalog.CodigoPrematuro) &&
                ds.CitaTiene(idCita, CoquitoRecienNacidoPrematuroCatalog.CodigoBajoPeso))
            {
                yield return Obs(representante, "RecienNacidoPrematuro", "RN-PRE-DX-DUP",
                    $"RN PREMATURO — P073 y P0712 juntos en Id_Cita {idCita}; registrar solo el DX que corresponde",
                    "P073 (prematuro) o P0712 (bajo peso), no ambos (HIS)");
            }

            foreach (var codigo in CoquitoRecienNacidoPrematuroCatalog.CodigosBaseRequeridos)
            {
                if (ds.CitaTiene(idCita, codigo))
                    continue;

                var slug = CoquitoRecienNacidoPrematuroCatalog.CodigoObs(codigo);
                yield return Obs(representante, "RecienNacidoPrematuro", $"RN-PRE-FALTA-{slug}",
                    $"RN PREMATURO — falta {codigo} ({CoquitoRecienNacidoPrematuroCatalog.Descripcion(codigo)}) en Id_Cita {idCita}",
                    CoquitoRecienNacidoPrematuroCatalog.TextoCuadruploEsperado());
            }
        }
    }

    private static IEnumerable<CalidadObservacionVm> ReglasControlRnDias(CalidadDataset ds)
    {
        foreach (var visita in CoquitoRnControlDiasCatalog.Visitas)
        {
            foreach (var obs in ReglasControlRnVisita(ds, visita))
                yield return obs;
        }
    }

    private static IEnumerable<CalidadObservacionVm> ReglasControlRnVisita(
        CalidadDataset ds, RnControlVisitaDef v)
    {
        var citasAuditadas = new HashSet<long>();
        var edadLabel = $"{v.EdadDias} día(s)";

        foreach (var f in ds.Filas)
        {
            if (f.TipoEdad != "D")
                continue;

            if (!CoquitoRnControlDiasCatalog.EsCodigoVisita(f.Dx, v))
                continue;

            // Válido en la edad real del RN → solo auditar en su visita (17d no se compara con 3d ni 9M)
            if (CoquitoRnControlDiasCatalog.EsComboValidoEnEdadPaciente(f) &&
                !CoquitoRnControlDiasCatalog.EsEdadVisita(f, v))
                continue;

            if (!CoquitoRnControlDiasCatalog.EsEdadVisita(f, v))
            {
                if (!CoquitoRnControlDiasCatalog.DebeValidarEdad(ds, f, v))
                    continue;

                yield return Obs(f, v.Categoria, $"{v.PrefijoObs}-EDAD",
                    $"{f.Dx} ({CoquitoRnControlDiasCatalog.Descripcion(f.Dx)}) en {f.EdadTexto} — solo aplica a RN {edadLabel}",
                    CoquitoRnControlDiasCatalog.TextoPaqueteEsperado(v));
                continue;
            }

            if (CoquitoRnControlDiasCatalog.EsCodigoSinLab(f.Dx) &&
                !string.IsNullOrWhiteSpace(f.Lab))
            {
                yield return Obs(f, v.Categoria, $"{v.PrefijoObs}-LAB",
                    $"{f.Dx} NO DEBE LLEVAR VALOR LAB — control RN {edadLabel} (HIS)",
                    $"{CoquitoRnControlDiasCatalog.Descripcion(f.Dx)} va sin LAB");
            }

            if (CalidadCodigos.DxEq(f.Dx, CoquitoRnControlDiasCatalog.CodigoControlTecnico) &&
                CoquitoRnControlDiasCatalog.EsEdadVisita(f, v) &&
                !CalidadCodigos.DxEq(f.Lab, v.LabNumeroControl))
            {
                yield return Obs(f, v.Categoria, $"{v.PrefijoObs}-LAB-99211",
                    $"99211 en {edadLabel} — LAB {f.Lab ?? "vacío"} incorrecto (técnico enfermería)",
                    CoquitoRnControlDiasCatalog.TextoControlTecnicoEsperado(v));
            }

            if (CalidadCodigos.DxEq(f.Dx, CoquitoRnControlDiasCatalog.CodigoCredRn) &&
                CoquitoRnControlDiasCatalog.EsEdadVisita(f, v) &&
                !CalidadCodigos.DxEq(f.Lab, v.LabNumeroControl))
            {
                yield return Obs(f, v.Categoria, $"{v.PrefijoObs}-LAB-9938101",
                    $"99381.01 en {edadLabel} — LAB {f.Lab ?? "vacío"} incorrecto ({v.LabNumeroControl}.º control RN)",
                    $"99381.01 LAB {v.LabNumeroControl} (HIS {edadLabel})");
            }

            foreach (var (codigo, lab) in v.CodigosConLabRequeridos)
            {
                if (!CalidadCodigos.DxEq(f.Dx, codigo) ||
                    CalidadCodigos.DxEq(codigo, CoquitoRnControlDiasCatalog.CodigoCredRn))
                    continue;

                if (CoquitoRnControlDiasCatalog.EsEdadVisita(f, v) && !CalidadCodigos.DxEq(f.Lab, lab))
                {
                    var slug = CoquitoRnControlDiasCatalog.CodigoObs(codigo);
                    yield return Obs(f, v.Categoria, $"{v.PrefijoObs}-LAB-{slug}",
                        $"{codigo} en {edadLabel} — LAB {f.Lab ?? "vacío"} incorrecto",
                        $"{codigo} LAB {lab} (HIS control RN {edadLabel})");
                }
            }

            foreach (var (codigo, lab) in v.CodigosSoloLicenciada)
            {
                if (!CalidadCodigos.DxEq(f.Dx, codigo))
                    continue;

                if (!CoquitoRnControlDiasCatalog.EsEdadVisita(f, v))
                    continue;

                if (!CalidadCodigos.DxEq(f.Lab, lab))
                {
                    var slug = CoquitoRnControlDiasCatalog.CodigoObs(codigo);
                    yield return Obs(f, v.Categoria, $"{v.PrefijoObs}-LAB-{slug}",
                        $"{codigo} en {edadLabel} — LAB {f.Lab ?? "vacío"} incorrecto (enfermera licenciada)",
                        $"{codigo} LAB {lab} (HIS control RN {edadLabel}, solo Z001)");
                }
            }
        }

        foreach (var (idCita, filas) in ds.PorCita)
        {
            if (citasAuditadas.Contains(idCita))
                continue;

            if (!CoquitoRnControlDiasCatalog.EsCitaVisita(ds, idCita, v))
                continue;

            var representante = filas.FirstOrDefault(f =>
                CoquitoRnControlDiasCatalog.EsEdadVisita(f, v) &&
                CoquitoRnControlDiasCatalog.EsVigenteAuditoria(f.FechaNacimiento) &&
                CalidadCodigos.EsDefinitivo(f.Tdx));

            if (representante == null)
                continue;

            citasAuditadas.Add(idCita);

            if (ds.CitaTiene(idCita, CoquitoRnControlDiasCatalog.CodigoControlEnfermera) &&
                ds.CitaTiene(idCita, CoquitoRnControlDiasCatalog.CodigoControlTecnico))
            {
                yield return Obs(representante, v.Categoria, $"{v.PrefijoObs}-DX-DUP",
                    $"RN {v.EdadDias} DÍAS — Z001 y 99211 juntos en Id_Cita {idCita}; Z001 sin LAB (licenciada) o 99211 LAB {v.LabNumeroControl} (técnico)",
                    CoquitoRnControlDiasCatalog.TextoPaqueteEsperado(v));
            }

            if (!CoquitoRnControlDiasCatalog.CitaTieneControlPersonal(ds, idCita, v))
            {
                if (ds.CitaTiene(idCita, CoquitoRnControlDiasCatalog.CodigoControlTecnico))
                {
                    yield return Obs(representante, v.Categoria, $"{v.PrefijoObs}-FALTA-99211",
                        $"RN {v.EdadDias} DÍAS — 99211 sin LAB {v.LabNumeroControl} en Id_Cita {idCita}",
                        CoquitoRnControlDiasCatalog.TextoControlTecnicoEsperado(v));
                }
                else
                {
                    yield return Obs(representante, v.Categoria, $"{v.PrefijoObs}-FALTA-ENF",
                        $"RN {v.EdadDias} DÍAS — falta Z001 (sin LAB) o 99211 LAB {v.LabNumeroControl} en Id_Cita {idCita}",
                        CoquitoRnControlDiasCatalog.TextoPaqueteEsperado(v));
                }
            }

            if (!CoquitoRnControlDiasCatalog.CitaTieneCodigoLab(
                    ds, idCita, CoquitoRnControlDiasCatalog.CodigoCredRn, v.LabNumeroControl))
            {
                yield return Obs(representante, v.Categoria, $"{v.PrefijoObs}-FALTA-9938101",
                    $"RN {v.EdadDias} DÍAS — falta 99381.01 LAB {v.LabNumeroControl} en Id_Cita {idCita}",
                    CoquitoRnControlDiasCatalog.TextoPaqueteEsperado(v));
            }

            foreach (var codigo in v.CodigosSinLabRequeridos)
            {
                if (!CoquitoRnControlDiasCatalog.CitaTieneCodigo(ds, idCita, codigo))
                {
                    var slug = CoquitoRnControlDiasCatalog.CodigoObs(codigo);
                    yield return Obs(representante, v.Categoria, $"{v.PrefijoObs}-FALTA-{slug}",
                        $"RN {v.EdadDias} DÍAS — falta {codigo} ({CoquitoRnControlDiasCatalog.Descripcion(codigo)}) en Id_Cita {idCita}",
                        CoquitoRnControlDiasCatalog.TextoPaqueteEsperado(v));
                }
            }

            foreach (var (codigo, lab) in v.CodigosConLabRequeridos)
            {
                if (CalidadCodigos.DxEq(codigo, CoquitoRnControlDiasCatalog.CodigoCredRn))
                    continue;

                if (CoquitoRnControlDiasCatalog.CitaTieneCodigoLab(ds, idCita, codigo, lab))
                    continue;

                var slug = CoquitoRnControlDiasCatalog.CodigoObs(codigo);
                yield return Obs(representante, v.Categoria, $"{v.PrefijoObs}-FALTA-{slug}",
                    $"RN {v.EdadDias} DÍAS — falta {codigo} LAB {lab} ({CoquitoRnControlDiasCatalog.Descripcion(codigo)}) en Id_Cita {idCita}",
                    CoquitoRnControlDiasCatalog.TextoPaqueteEsperado(v));
            }

            if (CoquitoRnControlDiasCatalog.EsCitaLicenciada(ds, idCita))
            {
                foreach (var (codigo, lab) in v.CodigosSoloLicenciada)
                {
                    if (CoquitoRnControlDiasCatalog.CitaTieneCodigoLab(ds, idCita, codigo, lab))
                        continue;

                    var slug = CoquitoRnControlDiasCatalog.CodigoObs(codigo);
                    yield return Obs(representante, v.Categoria, $"{v.PrefijoObs}-FALTA-{slug}",
                        $"RN {v.EdadDias} DÍAS — falta {codigo} LAB {lab} ({CoquitoRnControlDiasCatalog.Descripcion(codigo)}) en Id_Cita {idCita} — solo enfermera licenciada (Z001)",
                        CoquitoRnControlDiasCatalog.TextoPaqueteEsperado(v));
                }
            }
        }
    }

    private static IEnumerable<CalidadObservacionVm> ReglasSuplementacion(CalidadDataset ds)
    {
        foreach (var f in ds.Filas)
        {
            if (!CoquitoEdadDiagnostico.EsNinoCred(f))
                continue;

            if (!CalidadCodigos.DxIn(f.Dx, DxSuplementacion) || !CalidadCodigos.EsDefinitivo(f.Tdx))
                continue;

            if (string.IsNullOrWhiteSpace(f.Lab))
            {
                yield return Obs(f, "Suplementacion", "SUPL-COD-SIN-LAB",
                    $"{f.Dx} SIN VALOR LAB — corregir esta atención en HISMINSA",
                    CoquitoReferencia.SuplementacionEsperada(CoquitoEdadDiagnostico.EdadMeses(f)));
                continue;
            }

            var labNorm = CoquitoSuplementacionCatalog.NormalizarLab(f.Lab) ?? "";

            if (!LabsSupleValidos.Contains(labNorm, StringComparer.OrdinalIgnoreCase))
            {
                yield return Obs(f, "Suplementacion", "SUPL-LAB-INVALIDO",
                    "PARA SUPLEMENTACION EL VALOR LAB ES (1-6, TA, SF/PO o AH). CORREGIR LAB",
                    CoquitoReferencia.SuplementacionEsperada(CoquitoEdadDiagnostico.EdadMeses(f)));
                continue;
            }

            if (f.TipoEdad != "M" && f.TipoEdad != "A" && f.TipoEdad != "D") continue;
            if (ds.EsPacientePrematuro(f.Dni)) continue;
            if (ds.EsPacienteAnemiaTratamiento(f.Dni)) continue;
            if (ds.CitaTieneAlguno(f.IdCita, "C0011", "P0712", "P073")) continue;

            var meses = CoquitoEdadDiagnostico.EdadMeses(f);

            // En meses con control CRED, 99199.17 lo valida el paquete COQUITO (evita duplicar vs CRED 18M, 30M…)
            if (CalidadCodigos.DxEq(f.Dx, "99199.17") && CoquitoEdadDiagnostico.EsMesControlCred(f))
                continue;

            if (CoquitoSuplementacionCatalog.EsLabTa(f.Lab))
            {
                if (!CoquitoSuplementacionCatalog.EsLabTaPermitido(meses) &&
                    !EsLabTaEnPaqueteCred(f))
                {
                    yield return Obs(f, "Suplementacion", $"SUPL-TA-{meses}M",
                        $"99199.17 LAB TA en {f.EdadTexto} — COQUITO: TA no corresponde (esperado {CoquitoSuplementacionCatalog.LabEsperadoPorMeses(meses) ?? "revisar paquete CRED"})",
                        CoquitoReferencia.SuplementacionEsperada(meses));
                }
                else if (meses == 6 &&
                         !ds.CitaTieneSuplementacion(f.IdCita, "1") &&
                         !ds.PacienteTieneSuplementacionEnMes(f.Dni, f.FechaAtencion.Year, f.FechaAtencion.Month, "1"))
                {
                    yield return Obs(f, "Suplementacion", "SUPL-6M-SF1",
                        "NIÑO(A) 6 MESES — registró TA pero falta 99199.17 LAB 1 (reinicio preventivo)",
                        CoquitoReferencia.SuplementacionEsperada(6));
                }
                continue;
            }

            var esperado = CoquitoSuplementacionCatalog.LabEsperadoPorMeses(meses);

            if (esperado != null && !CoquitoSuplementacionCatalog.LabCoincide(f.Lab, esperado))
            {
                yield return Obs(f, "Suplementacion", $"SUPL-EDAD-{meses}M",
                    $"PACIENTE {f.EdadTexto} — suplementación 99199.17 incorrecta (recibió LAB {f.Lab}, esperado {esperado})",
                    CoquitoReferencia.SuplementacionEsperada(meses));
            }

            if (meses == 6 &&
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

    /// <summary>99199.17 debe ir con control CRED o 99403.01; desde 1 año también exige 99403.01 (COQUITO ene 2026).</summary>
    private static IEnumerable<CalidadObservacionVm> ReglasSuplementacionAnclaPar(CalidadDataset ds)
    {
        foreach (var f in ds.Filas)
        {
            if (!CalidadCodigos.DxEq(f.Dx, "99199.17") || !CalidadCodigos.EsDefinitivo(f.Tdx))
                continue;
            if (ds.EsPacientePrematuro(f.Dni)) continue;
            if (ds.EsPacienteAnemiaTratamiento(f.Dni)) continue;
            if (ds.CitaTieneAlguno(f.IdCita, "C0011", "P0712", "P073")) continue;

            var filasCita = ds.FilasCita(f.IdCita).ToList();
            if (CoquitoEdadDiagnostico.Supl99199InvalidoEnCita(f, filasCita))
            {
                yield return Obs(f, "Suplementacion", "SUPL-GESTANTE",
                    "99199.17 en atención con gestante (Z35.91/Z35.92/Z35.93) — suplementación hierro niño no aplica",
                    "Gestante no lleva 99199.17 (COQUITO materno)");
                continue;
            }

            if (!CoquitoEdadDiagnostico.EsNinoCred(f))
            {
                yield return Obs(f, "Suplementacion", "SUPL-NO-NINO",
                    $"99199.17 en {f.EdadTexto} — código preventivo solo para niños CRED (COQUITO)",
                    CoquitoSuplementacionCatalog.TextoAnclaSupl());
                continue;
            }

            if (!ds.CitaTieneAnclaSupl(f.IdCita))
            {
                yield return Obs(f, "Suplementacion", "SUPL-SIN-ANCLA",
                    "99199.17 sin control CRED (99381/99382/99383) ni 99403.01 en el mismo Id_Cita",
                    CoquitoSuplementacionCatalog.TextoAnclaSupl());
                continue;
            }

            var meses = CoquitoEdadDiagnostico.EdadMeses(f);
            if (CoquitoSuplementacionCatalog.RequiereConsejeria99403EnCita(meses) &&
                !ds.CitaTieneConsejeriaAlimentacion(f.IdCita))
            {
                yield return Obs(f, "Suplementacion", $"SUPL-{meses}M-SIN-99403",
                    $"{f.EdadTexto} — 99199.17 LAB {f.Lab ?? "?"} sin 99403.01 en el mismo Id_Cita",
                    CoquitoSuplementacionCatalog.TextoParSuplConsejeria(meses));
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
            if (ds.EsPacientePrematuro(f.Dni))
                continue;
            if (ds.EsPacienteAnemiaTratamiento(f.Dni))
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
            if (ds.EsPacientePrematuro(f.Dni)) continue;
            if (ds.EsPacienteAnemiaTratamiento(f.Dni)) continue;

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
                    "99199.11 es suplementación con TARJETA — no usar en CRED preventivo pediátrico",
                    CoquitoSuplementacionCatalog.Texto99199_11());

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
            ["99382|1"] = "DUPLICADO 1 CTRL CRED 1 AÑO (12M)",
            ["99382|2"] = "DUPLICADO 2 CTRL CRED 1 AÑO (15M)",
            ["99382|3"] = "DUPLICADO 3 CTRL CRED 1 AÑO (18M)",
            ["99382|4"] = "DUPLICADO 4 CTRL CRED 1 AÑO (21M)",
            ["99211|1"] = "DUPLICADO 99211 LAB 1 — 1 AÑO",
            ["99211|2"] = "DUPLICADO 99211 LAB 2 — 1 AÑO 3M",
            ["99211|3"] = "DUPLICADO 99211 LAB 3 — 1 AÑO 6M",
            ["99211|4"] = "DUPLICADO 99211 LAB 4 — 1 AÑO 9M",
        };

        var emitidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var f in ds.Filas)
        {
            if (string.IsNullOrWhiteSpace(f.Dni) || string.IsNullOrWhiteSpace(f.Lab)) continue;
            var key = $"{CalidadCodigos.Norm(f.Dx)}|{f.Lab}";
            if (!mensajes.TryGetValue(key, out var msg)) continue;
            if (!ds.EsDuplicadoDniDxLab(f)) continue;
            var dupKey = $"{f.Dni}|{key}";
            if (!emitidos.Add(dupKey)) continue;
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

                if (!CoquitoVitaminaCatalog.EdadPermitida(CoquitoEdadDiagnostico.EdadMeses(f), f.TipoEdad) &&
                    !CoquitoCred1A4AnosCatalog.CodigoValidoEnEdad(f, f.Dx) &&
                    !CoquitoCredMenor1AnoCatalog.CodigoValidoEnEdad(f, f.Dx) &&
                    !(CoquitoEdadDiagnostico.EdadMeses(f) == 18 && ds.EsPacienteAnemiaTratamiento(f.Dni)))
                {
                    yield return Obs(f, "VitaminaTamizaje", "VA-EDAD",
                        $"VITAMINA A en {f.EdadTexto} — revisar LAB según paquete CRED de la edad",
                        "99199.27 VA1/VA2 según visita COQUITO");
                    continue;
                }

                var mesesVa = CoquitoEdadDiagnostico.EdadMeses(f);
                var esperado = CoquitoVitaminaCatalog.LabEsperadoCoquito(mesesVa);
                if (esperado != null && !string.Equals(labVa, esperado, StringComparison.OrdinalIgnoreCase))
                {
                    yield return Obs(f, "VitaminaTamizaje", $"VA-LAB-{mesesVa}M",
                        $"VITAMINA A {mesesVa}M — recibió {f.Lab}, COQUITO espera {esperado}",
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

            if (CoquitoVacunaCatalog.EsCodigoVacuna(f.Dx))
                continue;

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

    private static bool EsLabTaEnPaqueteCred(CalidadFila f) =>
        CoquitoCred1A4AnosCatalog.EsComboValidoEnEdadPaciente(f) ||
        CoquitoCredMenor1AnoCatalog.EsComboValidoEnEdadPaciente(f) ||
        CoquitoCred5A11AnosCatalog.EsComboValidoEnEdadPaciente(f) ||
        (f.TipoEdad == "D" && CoquitoRnControlDiasCatalog.EsComboEnCatalogoRn(f.Dx, f.Lab));

    public static string LabelCategoria(string cat) => cat switch
    {
        "ControlesCRED" => "Controles CRED",
        "RecienNacido" => "RN — atención inmediata",
        "RecienNacidoPrematuro" => "RN — prematuro",
        "PrematuroSupMes1" => CoquitoPrematuroSuplementacionCatalog.LabelCategoria("PrematuroSupMes1"),
        "PrematuroSupMes2" => CoquitoPrematuroSuplementacionCatalog.LabelCategoria("PrematuroSupMes2"),
        "PrematuroSupMes3" => CoquitoPrematuroSuplementacionCatalog.LabelCategoria("PrematuroSupMes3"),
        "PrematuroSupMes4" => CoquitoPrematuroSuplementacionCatalog.LabelCategoria("PrematuroSupMes4"),
        "PrematuroSupMes5" => CoquitoPrematuroSuplementacionCatalog.LabelCategoria("PrematuroSupMes5"),
        "PrematuroSupMes6" => CoquitoPrematuroSuplementacionCatalog.LabelCategoria("PrematuroSupMes6"),
        "PrematuroSupMes7" => CoquitoPrematuroSuplementacionCatalog.LabelCategoria("PrematuroSupMes7"),
        "PrematuroSupMes8" => CoquitoPrematuroSuplementacionCatalog.LabelCategoria("PrematuroSupMes8"),
        "PrematuroSupMes9" => CoquitoPrematuroSuplementacionCatalog.LabelCategoria("PrematuroSupMes9"),
        "PrematuroSupMes10" => CoquitoPrematuroSuplementacionCatalog.LabelCategoria("PrematuroSupMes10"),
        "PrematuroSupMes11" => CoquitoPrematuroSuplementacionCatalog.LabelCategoria("PrematuroSupMes11"),
        "PrematuroSupMes12" => CoquitoPrematuroSuplementacionCatalog.LabelCategoria("PrematuroSupMes12"),
        "AnemiaTratMes6" => CoquitoAnemiaTratamientoCatalog.LabelCategoria("AnemiaTratMes6"),
        "AnemiaTratMes7" => CoquitoAnemiaTratamientoCatalog.LabelCategoria("AnemiaTratMes7"),
        "AnemiaTratMes8" => CoquitoAnemiaTratamientoCatalog.LabelCategoria("AnemiaTratMes8"),
        "AnemiaTratMes9" => CoquitoAnemiaTratamientoCatalog.LabelCategoria("AnemiaTratMes9"),
        "AnemiaTratMes10" => CoquitoAnemiaTratamientoCatalog.LabelCategoria("AnemiaTratMes10"),
        "AnemiaTratMes11" => CoquitoAnemiaTratamientoCatalog.LabelCategoria("AnemiaTratMes11"),
        "AnemiaTratMes12" => CoquitoAnemiaTratamientoCatalog.LabelCategoria("AnemiaTratMes12"),
        "AnemiaTratMes13" => CoquitoAnemiaTratamientoCatalog.LabelCategoria("AnemiaTratMes13"),
        "AnemiaTratMes14" => CoquitoAnemiaTratamientoCatalog.LabelCategoria("AnemiaTratMes14"),
        "AnemiaTratMes15" => CoquitoAnemiaTratamientoCatalog.LabelCategoria("AnemiaTratMes15"),
        "AnemiaTratMes16" => CoquitoAnemiaTratamientoCatalog.LabelCategoria("AnemiaTratMes16"),
        "AnemiaTratMes17" => CoquitoAnemiaTratamientoCatalog.LabelCategoria("AnemiaTratMes17"),
        "AnemiaTratMes18" => CoquitoAnemiaTratamientoCatalog.LabelCategoria("AnemiaTratMes18"),
        "RnControl3Dias" => CoquitoRnControlDiasCatalog.LabelCategoria("RnControl3Dias"),
        "RnControl10Dias" => CoquitoRnControlDiasCatalog.LabelCategoria("RnControl10Dias"),
        "RnControl17Dias" => CoquitoRnControlDiasCatalog.LabelCategoria("RnControl17Dias"),
        "CredMenor1Mes1" => CoquitoCredMenor1AnoCatalog.LabelCategoria("CredMenor1Mes1"),
        "CredMenor1Mes2" => CoquitoCredMenor1AnoCatalog.LabelCategoria("CredMenor1Mes2"),
        "CredMenor1Mes3" => CoquitoCredMenor1AnoCatalog.LabelCategoria("CredMenor1Mes3"),
        "CredMenor1Mes4" => CoquitoCredMenor1AnoCatalog.LabelCategoria("CredMenor1Mes4"),
        "CredMenor1Mes5" => CoquitoCredMenor1AnoCatalog.LabelCategoria("CredMenor1Mes5"),
        "CredMenor1Mes6" => CoquitoCredMenor1AnoCatalog.LabelCategoria("CredMenor1Mes6"),
        "CredMenor1Mes7" => CoquitoCredMenor1AnoCatalog.LabelCategoria("CredMenor1Mes7"),
        "CredMenor1Mes8" => CoquitoCredMenor1AnoCatalog.LabelCategoria("CredMenor1Mes8"),
        "CredMenor1Mes9" => CoquitoCredMenor1AnoCatalog.LabelCategoria("CredMenor1Mes9"),
        "CredMenor1Mes10" => CoquitoCredMenor1AnoCatalog.LabelCategoria("CredMenor1Mes10"),
        "CredMenor1Mes11" => CoquitoCredMenor1AnoCatalog.LabelCategoria("CredMenor1Mes11"),
        "Cred1A4Mes12" => CoquitoCred1A4AnosCatalog.LabelCategoria("Cred1A4Mes12"),
        "Cred1A4Mes15" => CoquitoCred1A4AnosCatalog.LabelCategoria("Cred1A4Mes15"),
        "Cred1A4Mes16" => CoquitoCred1A4AnosCatalog.LabelCategoria("Cred1A4Mes16"),
        "Cred1A4Mes17" => CoquitoCred1A4AnosCatalog.LabelCategoria("Cred1A4Mes17"),
        "Cred1A4Mes18" => CoquitoCred1A4AnosCatalog.LabelCategoria("Cred1A4Mes18"),
        "Cred1A4Mes19" => CoquitoCred1A4AnosCatalog.LabelCategoria("Cred1A4Mes19"),
        "Cred1A4Mes20" => CoquitoCred1A4AnosCatalog.LabelCategoria("Cred1A4Mes20"),
        "Cred1A4Mes21" => CoquitoCred1A4AnosCatalog.LabelCategoria("Cred1A4Mes21"),
        "Cred1A4Mes24" => CoquitoCred1A4AnosCatalog.LabelCategoria("Cred1A4Mes24"),
        "Cred1A4Mes25" => CoquitoCred1A4AnosCatalog.LabelCategoria("Cred1A4Mes25"),
        "Cred1A4Mes26" => CoquitoCred1A4AnosCatalog.LabelCategoria("Cred1A4Mes26"),
        "Cred1A4Mes27" => CoquitoCred1A4AnosCatalog.LabelCategoria("Cred1A4Mes27"),
        "Cred1A4Mes28" => CoquitoCred1A4AnosCatalog.LabelCategoria("Cred1A4Mes28"),
        "Cred1A4Mes29" => CoquitoCred1A4AnosCatalog.LabelCategoria("Cred1A4Mes29"),
        "Cred1A4Mes30" => CoquitoCred1A4AnosCatalog.LabelCategoria("Cred1A4Mes30"),
        "Cred1A4Mes36" => CoquitoCred1A4AnosCatalog.LabelCategoria("Cred1A4Mes36"),
        "Cred1A4Mes37" => CoquitoCred1A4AnosCatalog.LabelCategoria("Cred1A4Mes37"),
        "Cred1A4Mes38" => CoquitoCred1A4AnosCatalog.LabelCategoria("Cred1A4Mes38"),
        "Cred1A4Mes39" => CoquitoCred1A4AnosCatalog.LabelCategoria("Cred1A4Mes39"),
        "Cred1A4Mes42" => CoquitoCred1A4AnosCatalog.LabelCategoria("Cred1A4Mes42"),
        "Cred1A4Mes48" => CoquitoCred1A4AnosCatalog.LabelCategoria("Cred1A4Mes48"),
        "Cred1A4Mes54" => CoquitoCred1A4AnosCatalog.LabelCategoria("Cred1A4Mes54"),
        "Cred5A11Mes60" => CoquitoCred5A11AnosCatalog.LabelCategoria("Cred5A11Mes60"),
        "Cred5A11Mes61" => CoquitoCred5A11AnosCatalog.LabelCategoria("Cred5A11Mes61"),
        "Cred5A11Mes62" => CoquitoCred5A11AnosCatalog.LabelCategoria("Cred5A11Mes62"),
        "Cred5A11Mes63" => CoquitoCred5A11AnosCatalog.LabelCategoria("Cred5A11Mes63"),
        "Cred5A11Mes66" => CoquitoCred5A11AnosCatalog.LabelCategoria("Cred5A11Mes66"),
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
