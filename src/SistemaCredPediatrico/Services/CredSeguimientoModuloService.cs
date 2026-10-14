using System.Globalization;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.Domain.His;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Respositories.Abstract;
using SistemaCredPediatrico.Services.CredCalidad;

namespace SistemaCredPediatrico.Services;

public class CredSeguimientoModuloService : ICredSeguimientoModuloService
{
    private const int MaxNominalMes = 80_000;

    private readonly DatabaseContext _context;

    public CredSeguimientoModuloService(DatabaseContext context) => _context = context;

    public async Task<SeguimientoModuloContextoVm> ObtenerContextoAsync(
        HisAlcance alcance, string modulo, string? tabGrupo,
        int? filtroMicrored, int? filtroIpress)
    {
        modulo = (modulo ?? "").Trim().ToLowerInvariant();

        var hoy = DateTime.Today;
        var (idRed, idMicrored, idIpress) = ResolverFiltros(alcance, filtroMicrored, filtroIpress);
        var anio = hoy.Year;
        var mes = hoy.Month;

        var ultimo = await ObtenerUltimoMesNominalAsync(alcance, filtroMicrored, filtroIpress);
        if (ultimo.HasValue)
        {
            anio = ultimo.Value.Anio;
            mes = ultimo.Value.Mes;
        }

        var pagina = await ListarAsync(alcance, modulo, anio, mes, null, tabGrupo, null, 1, 1, filtroMicrored, filtroIpress);
        var columnas = pagina.Columnas;

        return new SeguimientoModuloContextoVm
        {
            Modulo = modulo,
            ModuloLabel = LabelModulo(modulo),
            AnioDefault = anio,
            MesDefault = mes,
            AlcanceTexto = HisNominalAlcanceHelper.TextoAlcance(alcance, filtroMicrored, filtroIpress),
            Tabs = pagina.ConteosTabs,
            Columnas = columnas
        };
    }

    public async Task<SeguimientoModuloPaginaVm> ListarAsync(
        HisAlcance alcance, string modulo, int anio, int mes, int? filtroDia,
        string? tabGrupo, string? busqueda, int pagina, int tamano,
        int? filtroMicrored, int? filtroIpress, bool sinPaginacion = false)
    {
        pagina = Math.Max(1, pagina);
        tamano = sinPaginacion ? 50_000 : Math.Clamp(tamano, 10, 80);
        modulo = (modulo ?? "").Trim().ToLowerInvariant();

        var refDate = new DateTime(anio, mes, DateTime.DaysInMonth(anio, mes));
        var esMonitoreoVacunas = modulo == "vacunas" && tabGrupo == "monitoreo";
        var tabVacio = string.IsNullOrEmpty(tabGrupo);
        var columnasDef = esMonitoreoVacunas
            ? CoquitoEsquemaCatalog.ColumnasVacunasMonitoreo()
            : tabVacio
                ? CoquitoEsquemaCatalog.ColumnasModuloUnion(modulo)
                : CoquitoEsquemaCatalog.ColumnasModulo(modulo, tabGrupo);
        var columnasVm = MapColumnasVm(columnasDef, esMonitoreoVacunas);
        var vacio = new SeguimientoModuloPaginaVm
        {
            Pagina = pagina,
            Tamano = tamano,
            Columnas = columnasVm,
            ConteosTabs = TabsConConteo(Array.Empty<SeguimientoFilaVm>())
        };

        var (idRed, idMicrored, idIpress) = HisNominalAlcanceHelper.ResolverFiltros(alcance, filtroMicrored, filtroIpress);

        var nominalQuery = _context.HisNominalStaging.AsNoTracking()
            .Where(n =>
                (n.Anio == anio && n.Mes == mes) ||
                (n.FechaAtencion.Year == anio && n.FechaAtencion.Month == mes));
        if (filtroDia.HasValue)
            nominalQuery = nominalQuery.Where(n => n.Dia == filtroDia.Value);
        nominalQuery = await HisNominalAlcanceHelper.FiltrarNominalAsync(
            _context, nominalQuery, alcance, filtroMicrored, filtroIpress);
        if (alcance.UsaWorkspace && !await nominalQuery.AnyAsync())
            return vacio;

        var nominal = await nominalQuery.Take(MaxNominalMes).ToListAsync();

        if (modulo == "vacunas")
            nominal = nominal
                .Where(n => CoquitoVacunaCatalog.IncluirNominal(n.CodigoItem, n.CodigoLote))
                .ToList();

        if (nominal.Count == 0) return vacio;

        var pacIds = nominal.Select(n => n.IdPacienteHis).Distinct().ToList();
        var pacMap = await CargarPacientesMapAsync(pacIds);
        var estMap = await CargarEstablecimientosMapAsync(nominal.Select(n => n.IdEstablecimiento).Distinct().ToList());

        var porPaciente = nominal.GroupBy(n => n.IdPacienteHis).ToList();
        var filas = new List<SeguimientoFilaVm>(porPaciente.Count);

        foreach (var g in porPaciente)
        {
            if (modulo is "anemia" or "suplementacion" &&
                !g.Any(n => NominalRelevanteModulo(modulo, n)))
                continue;

            pacMap.TryGetValue(g.Key, out var pac);
            var fnac = pac?.FechaNacimiento ?? refDate.AddMonths(-6);
            var tab = CredGrupoEdadHelper.ObtenerClaveGrupo(fnac, refDate);
            var edadMeses = CredGrupoEdadHelper.CalcularEdadMeses(fnac, refDate);
            var (edadAnios, edadMesesParte, edadDias) = CredGrupoEdadHelper.EdadDesglosada(fnac, refDate);

            var ultima = g.OrderByDescending(x => x.FechaAtencion).First();
            estMap.TryGetValue(ultima.IdEstablecimiento, out var estInfo);

            var tr = CoquitoTrazabilidadHelper.Resolver(
                ultima.CodigoLote, ultima.NumeroPagina, ultima.NumeroRegistro,
                ultima.IdImportacion, ultima.IdCorrelativo, 0, 0);

            var nombre = pac == null
                ? $"Paciente HIS {g.Key}"
                : TextSanitizer.Persona(pac.ApellidoPaterno, pac.ApellidoMaterno, pac.Nombres);

            var fila = new SeguimientoFilaVm
            {
                IdPacienteHis = g.Key,
                Dni = pac?.NumeroDocumento,
                HistoriaClinica = pac?.HistoriaClinica,
                NombreCompleto = nombre,
                FechaNacimiento = fnac.ToString("yyyy-MM-dd"),
                EdadTexto = FormatearEdad(edadMeses, fnac, refDate),
                EdadAnios = edadAnios,
                EdadMeses = edadMesesParte,
                EdadDias = edadDias,
                TabGrupo = tab,
                Ipress = estInfo.Nombre,
                UltimaAtencion = ultima.FechaAtencion.ToString("yyyy-MM-dd"),
                Trazabilidad = CoquitoTrazabilidadHelper.Formatear(tr.Lote, tr.Pagina, tr.Registro)
            };

            var colsFila = esMonitoreoVacunas || tabVacio
                ? columnasDef
                : CoquitoEsquemaCatalog.ColumnasModulo(modulo, tab);

            foreach (var col in colsFila)
            {
                var hit = g
                    .Where(n => modulo != "vacunas" ||
                                CoquitoVacunaCatalog.IncluirNominal(n.CodigoItem, n.CodigoLote))
                    .Where(n => CoquitoEsquemaCatalog.CoincideColumna(
                        col, n.CodigoItem, n.ValorLab, n.Hemoglobina, n.IdDosis,
                        EdadMesesNominal(n, fnac)))
                    .OrderByDescending(n => n.FechaAtencion)
                    .FirstOrDefault();

                string? valorCelda = null;
                if (hit != null)
                {
                    if (esMonitoreoVacunas)
                        valorCelda = hit.FechaAtencion.ToString("d-MMM-yy", CultureInfo.GetCultureInfo("es-PE"));
                    else if (col.CodigosCpms.Any(c => c.StartsWith("85018")))
                        valorCelda = hit.Hemoglobina?.ToString("0.0", CultureInfo.InvariantCulture);
                    else if (modulo == "vacunas")
                        valorCelda = CoquitoVacunaCatalog.EtiquetaCelda(hit.ValorLab, hit.IdDosis);
                    else if (modulo == "suplementacion" &&
                             col.CodigosCpms.Any(CoquitoSuplementacionCatalog.EsCodigoSuplementacion))
                        valorCelda = HisValorLabHelper.EtiquetaCeldaSuplementacion(hit.ValorLab, hit.IdDosis);
                    else if (col.CodigosCpms.Any(c => c.StartsWith("99199.27")))
                        valorCelda = CoquitoVitaminaCatalog.EtiquetaCelda(
                            hit.ValorLab, hit.TipoEdad == "M" ? hit.EdadReg : null);
                    else
                        valorCelda = HisValorLabHelper.EtiquetaCelda(hit.ValorLab, col.Lab, hit.IdDosis);
                }

                fila.Celdas[col.Clave] = new SeguimientoCeldaVm
                {
                    Realizado = hit != null,
                    Valor = valorCelda,
                    Fecha = hit?.FechaAtencion.ToString("yyyy-MM-dd")
                };
            }

            filas.Add(fila);
        }

        await EnriquecerDesdeControlesAsync(filas, anio, mes, filtroDia, modulo, idIpress, idMicrored, idRed);

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var b = busqueda.Trim();
            filas = filas.Where(f =>
                (f.Dni?.Contains(b, StringComparison.OrdinalIgnoreCase) ?? false) ||
                f.NombreCompleto.Contains(b, StringComparison.OrdinalIgnoreCase) ||
                (f.Ipress?.Contains(b, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        }

        var totalDesdeHis = filas.Count;
        var conteos = TabsConConteo(filas);

        if (!string.IsNullOrEmpty(tabGrupo) && tabGrupo != "monitoreo")
            filas = filas.Where(f => f.TabGrupo == tabGrupo).ToList();

        var resumenColumnas = esMonitoreoVacunas
            ? columnasDef.Select(col => new SeguimientoResumenVm
            {
                Clave = col.Clave,
                Total = nominal
                    .Where(n => CoquitoVacunaCatalog.IncluirNominal(n.CodigoItem, n.CodigoLote))
                    .Where(n => CoquitoEsquemaCatalog.CoincideColumna(
                        col, n.CodigoItem, n.ValorLab, n.Hemoglobina, n.IdDosis,
                        pacMap.TryGetValue(n.IdPacienteHis, out var pRes)
                            ? EdadMesesNominal(n, pRes?.FechaNacimiento ?? refDate.AddMonths(-6))
                            : n.TipoEdad == "M" ? n.EdadReg : null))
                    .Select(n => n.IdPacienteHis)
                    .Distinct()
                    .Count()
            }).ToList()
            : [];

        var total = filas.Count;
        var ordenadas = filas
            .OrderBy(f => f.Ipress)
            .ThenBy(f => f.NombreCompleto)
            .ToList();
        var items = sinPaginacion
            ? ordenadas
            : ordenadas.Skip((pagina - 1) * tamano).Take(tamano).ToList();

        return new SeguimientoModuloPaginaVm
        {
            Total = total,
            Pagina = pagina,
            Tamano = tamano,
            TotalNominal = nominal.Count,
            TotalDesdeHis = totalDesdeHis,
            Items = items,
            ConteosTabs = conteos,
            Columnas = columnasVm.Count > 0 ? columnasVm : MapColumnasVm(columnasDef, esMonitoreoVacunas),
            ResumenColumnas = resumenColumnas
        };
    }

    private static List<SeguimientoColumnaVm> MapColumnasVm(
        IReadOnlyList<CoquitoEsquemaCatalog.Columna> cols, bool monitoreo) =>
        cols.Select(c => new SeguimientoColumnaVm
        {
            Clave = c.Clave,
            Etiqueta = c.Etiqueta,
            Grupo = monitoreo ? CoquitoEsquemaCatalog.EtiquetaGrupoVacuna(c.Clave) : null,
            CodigoDx = monitoreo ? c.CodigosCpms.FirstOrDefault() : null
        }).ToList();

    public async Task<byte[]> GenerarExcelAsync(
        HisAlcance alcance, string modulo, int anio, int mes, int? filtroDia,
        string? tabGrupo, string? busqueda,
        int? filtroMicrored, int? filtroIpress)
    {
        var data = await ListarAsync(
            alcance, modulo, anio, mes, filtroDia, tabGrupo, busqueda,
            1, 80, filtroMicrored, filtroIpress, sinPaginacion: true);

        using var wb = new XLWorkbook();
        var hoja = wb.Worksheets.Add(LabelModulo(modulo));
        var cols = data.Columnas;
        var headers = new[] { "Paciente", "DNI", "Edad", "IPRESS", "Lot-P-R" }
            .Concat(cols.Select(c => c.Etiqueta)).ToList();

        for (var c = 0; c < headers.Count; c++)
        {
            hoja.Cell(1, c + 1).Value = headers[c];
            hoja.Cell(1, c + 1).Style.Font.Bold = true;
            hoja.Cell(1, c + 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#e8f1f7");
        }

        var row = 2;
        foreach (var f in data.Items)
        {
            hoja.Cell(row, 1).Value = f.NombreCompleto;
            hoja.Cell(row, 2).Value = f.Dni ?? "";
            hoja.Cell(row, 3).Value = f.EdadTexto;
            hoja.Cell(row, 4).Value = f.Ipress ?? "";
            hoja.Cell(row, 5).Value = f.Trazabilidad ?? "";
            for (var i = 0; i < cols.Count; i++)
            {
                var clave = cols[i].Clave;
                var cel = f.Celdas.GetValueOrDefault(clave);
                hoja.Cell(row, 6 + i).Value = cel?.Realizado == true ? (cel.Valor ?? "✓") : "";
            }
            row++;
        }

        hoja.Columns().AdjustToContents(1, Math.Min(row, 120));
        hoja.SheetView.FreezeRows(1);

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private async Task EnriquecerDesdeControlesAsync(
        List<SeguimientoFilaVm> filas, int anio, int mes, int? filtroDia, string modulo,
        int? idIpress, int? idMicrored, int? idRed)
    {
        if (filas.Count == 0) return;
        var dnis = filas.Where(f => !string.IsNullOrWhiteSpace(f.Dni)).Select(f => f.Dni!.Trim()).Distinct().ToList();
        if (dnis.Count == 0) return;

        var q = _context.ControlIntegrados.AsNoTracking()
            .Include(c => c.Paciente)
            .Where(c => c.Paciente != null && c.Paciente.Dni != null && dnis.Contains(c.Paciente.Dni))
            .Where(c => c.FechaControl.Year == anio && c.FechaControl.Month == mes);
        if (filtroDia.HasValue)
            q = q.Where(c => c.FechaControl.Day == filtroDia.Value);

        if (idIpress.HasValue) q = q.Where(c => c.Paciente!.IdIpress == idIpress);
        else if (idMicrored.HasValue) q = q.Where(c => c.Paciente!.Ipress != null && c.Paciente.Ipress.IdMicrored == idMicrored);
        else if (idRed.HasValue) q = q.Where(c => c.Paciente!.Ipress != null && c.Paciente.Ipress.Microred != null && c.Paciente.Ipress.Microred.IdRed == idRed);

        var controles = await q.ToListAsync();
        var porDni = controles
            .Where(c => !string.IsNullOrEmpty(c.Paciente!.Dni))
            .GroupBy(c => c.Paciente!.Dni!)
            .ToDictionary(g => g.Key, g => g.ToList());

        foreach (var fila in filas)
        {
            if (string.IsNullOrWhiteSpace(fila.Dni) || !porDni.TryGetValue(fila.Dni, out var ctrls)) continue;
            var cols = CoquitoEsquemaCatalog.ColumnasModuloUnion(modulo)
                .Where(c => fila.Celdas.ContainsKey(c.Clave))
                .ToList();

            foreach (var col in cols)
            {
                if (fila.Celdas.TryGetValue(col.Clave, out var existente) && existente.Realizado) continue;

                foreach (var c in ctrls)
                {
                    if (modulo == "anemia" && c.Hemoglobina.HasValue &&
                        col.CodigosCpms.Any(x => x.StartsWith("85018")))
                    {
                        if (string.IsNullOrEmpty(fila.FechaNacimiento)) continue;
                        var fnacCtrl = DateTime.Parse(fila.FechaNacimiento, CultureInfo.InvariantCulture);
                        var edadCtrl = CredGrupoEdadHelper.CalcularEdadMeses(fnacCtrl, c.FechaControl);
                        if (!CoquitoEsquemaCatalog.CoincideHbTamizaje(col.Clave, edadCtrl)) continue;

                        fila.Celdas[col.Clave] = new SeguimientoCeldaVm
                        {
                            Realizado = true,
                            Valor = c.HemoglobinaAjustada?.ToString("0.0") ?? c.Hemoglobina?.ToString("0.0"),
                            Fecha = c.FechaControl.ToString("yyyy-MM-dd")
                        };
                        break;
                    }

                    if (modulo == "suplementacion" && c.SuplementoEntregado)
                    {
                        var labs = CoquitoSuplementacionCatalog.LabsDesdeObservaciones(c.Observaciones).ToList();
                        if (labs.Count == 0 && c.NumeroSuplemento.HasValue)
                            labs.Add(c.NumeroSuplemento.Value.ToString(CultureInfo.InvariantCulture));

                        foreach (var lab in labs)
                        {
                            foreach (var codigo in CoquitoSuplementacionCatalog.CodigosPreventivos)
                            {
                                if (!CoquitoEsquemaCatalog.CoincideColumna(col, codigo, lab, null))
                                    continue;

                                fila.Celdas[col.Clave] = new SeguimientoCeldaVm
                                {
                                    Realizado = true,
                                    Valor = HisValorLabHelper.EtiquetaCeldaSuplementacion(lab),
                                    Fecha = c.FechaControl.ToString("yyyy-MM-dd")
                                };
                                break;
                            }
                            if (fila.Celdas.TryGetValue(col.Clave, out var ya) && ya.Realizado) break;
                        }

                        if (fila.Celdas.TryGetValue(col.Clave, out var yaSuple) && yaSuple.Realizado) break;
                        if (c.VitaminaAEntregada && col.CodigosCpms.Any(x => x.StartsWith("99199.27")))
                        {
                            var va = CoquitoVitaminaCatalog.NormalizarLab(c.DosisVitaminaA);
                            fila.Celdas[col.Clave] = new SeguimientoCeldaVm
                            {
                                Realizado = va != null,
                                Valor = va ?? "✓",
                                Fecha = c.FechaControl.ToString("yyyy-MM-dd")
                            };
                            break;
                        }
                    }
                }
            }
        }
    }

    private static int? EdadMesesNominal(HisNominalStaging n, DateTime fnac) =>
        n.TipoEdad == "M" ? n.EdadReg : CredGrupoEdadHelper.CalcularEdadMeses(fnac, n.FechaAtencion);

    private static bool NominalRelevanteModulo(string modulo, HisNominalStaging n)
    {
        var dx = CalidadCodigos.Norm(n.CodigoItem);
        return modulo switch
        {
            "anemia" => CalidadCodigos.DxIn(dx, "85018", "85018.01", "D509", "D649") || n.Hemoglobina.HasValue,
            "suplementacion" => CoquitoSuplementacionCatalog.EsCodigoSuplementacion(dx)
                || CoquitoVitaminaCatalog.EsCodigoVitaminaA(dx),
            _ => true
        };
    }

    private static List<SeguimientoTabVm> TabsConConteo(IEnumerable<SeguimientoFilaVm> filas)
    {
        var list = filas.ToList();
        var tabs = new List<SeguimientoTabVm>
        {
            new() { Clave = "", Etiqueta = "Todos", Cantidad = list.Count }
        };
        tabs.AddRange(CredGrupoEdadHelper.TabsPediatricos.Select(t => new SeguimientoTabVm
        {
            Clave = t.Clave,
            Etiqueta = t.Etiqueta,
            Cantidad = list.Count(f => f.TabGrupo == t.Clave)
        }));
        return tabs;
    }

    private async Task<(int Anio, int Mes)?> ObtenerUltimoMesNominalAsync(
        HisAlcance alcance, int? filtroMicrored, int? filtroIpress)
    {
        var q = _context.HisNominalStaging.AsNoTracking();
        q = await HisNominalAlcanceHelper.FiltrarNominalAsync(_context, q, alcance, filtroMicrored, filtroIpress);
        var row = await q.OrderByDescending(n => n.Anio).ThenByDescending(n => n.Mes)
            .Select(n => new { n.Anio, n.Mes }).FirstOrDefaultAsync();
        return row == null ? null : (row.Anio, row.Mes);
    }

    private static bool TieneAlcanceRestrictivo(int? idRed, int? idMicrored, int? idIpress) =>
        idRed.HasValue || idMicrored.HasValue || idIpress.HasValue;

    private async Task<Dictionary<long, HisPacienteStaging>> CargarPacientesMapAsync(List<long> ids)
    {
        var map = new Dictionary<long, HisPacienteStaging>();
        foreach (var lote in ids.Chunk(1500))
        {
            var rows = await _context.HisPacientesStaging.AsNoTracking()
                .Where(p => lote.Contains(p.IdPacienteHis)).ToListAsync();
            foreach (var p in rows)
                map.TryAdd(p.IdPacienteHis, p);
        }
        return map;
    }

    private async Task<Dictionary<int, (string? Nombre, string? Microred)>> CargarEstablecimientosMapAsync(List<int> ids)
    {
        var estRows = await _context.HisEstablecimientos.AsNoTracking()
            .Where(e => ids.Contains(e.IdEstablecimientoHis)).ToListAsync();
        return estRows.ToDictionary(e => e.IdEstablecimientoHis, e => (e.Nombre, e.MicroRed));
    }

    private async Task<HashSet<int>> ObtenerEstablecimientosAlcanceAsync(int? idRed, int? idMicrored, int? idIpress)
    {
        if (!idRed.HasValue && !idMicrored.HasValue && !idIpress.HasValue)
            return new HashSet<int>();

        var ipressQuery = _context.IpressList.AsNoTracking().Where(i => i.Activo);
        if (idIpress.HasValue) ipressQuery = ipressQuery.Where(i => i.IdIpress == idIpress);
        else if (idMicrored.HasValue) ipressQuery = ipressQuery.Where(i => i.IdMicrored == idMicrored);
        else if (idRed.HasValue) ipressQuery = ipressQuery.Where(i => i.Microred != null && i.Microred.IdRed == idRed);

        var ipressIds = await ipressQuery.Select(i => i.IdIpress).ToListAsync();
        if (ipressIds.Count == 0) return new HashSet<int>();

        return (await _context.HisEstablecimientos.AsNoTracking()
            .Where(e => e.IdIpress != null && ipressIds.Contains(e.IdIpress.Value))
            .Select(e => e.IdEstablecimientoHis).ToListAsync()).ToHashSet();
    }

    private static (int? IdRed, int? IdMicrored, int? IdIpress) ResolverFiltros(
        HisAlcance alcance, int? filtroMicrored, int? filtroIpress)
    {
        if (filtroIpress.HasValue) return (alcance.IdRed, filtroMicrored ?? alcance.IdMicrored, filtroIpress);
        if (filtroMicrored.HasValue) return (alcance.IdRed, filtroMicrored, null);
        return (alcance.IdRed, alcance.IdMicrored, alcance.IdIpress);
    }

    private static string TextoAlcance(HisAlcance a, int? filtroMicro, int? filtroIpress)
    {
        if (filtroIpress.HasValue) return "IPRESS seleccionada";
        if (filtroMicro.HasValue) return "Microred seleccionada";
        if (a.IdIpress.HasValue) return "Su IPRESS";
        if (a.IdMicrored.HasValue) return "Su microred";
        if (a.IdRed.HasValue) return "Su red";
        return "Nacional";
    }

    private static string LabelModulo(string m) => m switch
    {
        "vacunas" => "Inmunizaciones",
        "anemia" => "Anemia",
        "suplementacion" => "Suplementación",
        _ => m
    };

    private static string FormatearEdad(int meses, DateTime fnac, DateTime refDate)
    {
        var dias = (int)(refDate.Date - fnac.Date).TotalDays;
        if (dias < 30) return $"{dias}d";
        if (meses < 12) return $"{meses}M";
        var anios = meses / 12;
        var mRest = meses % 12;
        return mRest == 0 ? $"{anios}a" : $"{anios}a {mRest}M";
    }
}
