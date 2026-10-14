using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.Domain.His;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Respositories.Abstract;

namespace SistemaCredPediatrico.Services;

public class ArchivoPlanoExportService : IArchivoPlanoExportService
{
    private const int MaxFilasExport = 250_000;

    private readonly DatabaseContext _context;

    public ArchivoPlanoExportService(DatabaseContext context) => _context = context;

    public async Task<ArchivoPlanoContextoVm> ObtenerContextoAsync(HisAlcance alcance, int? filtroMicrored, int? filtroIpress)
    {
        var stagingPac = await _context.HisPacientesStaging.AsNoTracking().CountAsync();
        var pacSistema = await _context.Pacientes.AsNoTracking().CountAsync(p => p.HisIdPaciente != null);

        string? aviso = null;
        if (stagingPac == 0 && pacSistema == 0)
            aviso = "No hay maestro de pacientes cargado. Importe MAESTRO PACIENTE en Gestión HIS antes de exportar (DNI y nombres saldrán vacíos).";
        else if (stagingPac == 0)
            aviso = "Maestro paciente HIS vacío; se usarán datos de pacientes sincronizados al CRED cuando existan.";

        return new ArchivoPlanoContextoVm
        {
            Rol = alcance.Rol ?? "",
            AlcanceTexto = TextoAlcance(alcance, filtroMicrored, filtroIpress),
            MaestroPacientesStaging = stagingPac,
            PacientesSistema = pacSistema,
            AvisoMaestro = aviso
        };
    }

    public async Task<ArchivoPlanoConteoVm> ContarAsync(
        HisAlcance alcance, DateTime fechaInicio, DateTime fechaFin,
        int? filtroMicrored, int? filtroIpress, string? busqueda)
    {
        var total = await ContarQueryAsync(alcance, fechaInicio, fechaFin, filtroMicrored, filtroIpress, busqueda);
        return new ArchivoPlanoConteoVm
        {
            Total = total,
            MaxPermitido = MaxFilasExport,
            PuedeExportar = total > 0 && total <= MaxFilasExport
        };
    }

    public async Task<byte[]> ExportarTxtAsync(
        HisAlcance alcance, DateTime fechaInicio, DateTime fechaFin,
        int? filtroMicrored, int? filtroIpress, string? busqueda)
    {
        var filas = await CargarFilasAsync(alcance, fechaInicio, fechaFin, filtroMicrored, filtroIpress, busqueda);
        var sb = new StringBuilder(filas.Count * 280);
        sb.AppendLine(string.Join('\t', ArchivoPlanoSpColumns.Headers));
        foreach (var c in filas)
            sb.AppendLine(string.Join('\t', c.Select(CeldaTsv)));
        return new UTF8Encoding(encoderShouldEmitUTF8Identifier: true).GetBytes(sb.ToString());
    }

    public async Task<byte[]> ExportarExcelAsync(
        HisAlcance alcance, DateTime fechaInicio, DateTime fechaFin,
        int? filtroMicrored, int? filtroIpress, string? busqueda)
    {
        var filas = await CargarFilasAsync(alcance, fechaInicio, fechaFin, filtroMicrored, filtroIpress, busqueda);
        using var wb = new XLWorkbook();
        var hoja = wb.Worksheets.Add("Archivo plano");
        var cols = ArchivoPlanoSpColumns.Headers;
        for (var c = 0; c < cols.Length; c++)
        {
            hoja.Cell(1, c + 1).Value = cols[c];
            hoja.Cell(1, c + 1).Style.Font.Bold = true;
            hoja.Cell(1, c + 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#e8f1f7");
            hoja.Cell(1, c + 1).Style.Alignment.WrapText = true;
        }
        var row = 2;
        foreach (var celdas in filas)
        {
            for (var c = 0; c < celdas.Length; c++)
                hoja.Cell(row, c + 1).Value = celdas[c];
            row++;
        }
        hoja.Columns().AdjustToContents(1, Math.Min(row, 80));
        hoja.SheetView.FreezeRows(1);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private async Task<List<string[]>> CargarFilasAsync(
        HisAlcance alcance, DateTime fechaInicio, DateTime fechaFin,
        int? filtroMicrored, int? filtroIpress, string? busqueda)
    {
        var total = await ContarQueryAsync(alcance, fechaInicio, fechaFin, filtroMicrored, filtroIpress, busqueda);
        if (total == 0)
            throw new InvalidOperationException("No hay registros con los filtros indicados.");
        if (total > MaxFilasExport)
            throw new InvalidOperationException(
                $"Demasiadas filas ({total:N0}). Acote fechas, IPRESS o paciente (máx. {MaxFilasExport:N0}).");

        var query = await ConstruirQueryAsync(alcance, fechaInicio, fechaFin, filtroMicrored, filtroIpress, busqueda);
        var nominal = await query
            .OrderBy(n => n.FechaAtencion)
            .ThenBy(n => n.IdEstablecimiento)
            .ThenBy(n => n.IdPacienteHis)
            .ThenBy(n => n.IdCorrelativo)
            .ToListAsync();

        var pacRefs = nominal.Select(n => (n.IdImportacion, n.IdPacienteHis)).Distinct();
        var perRefs = nominal.Select(n => (n.IdImportacion, n.IdPersonalHis)).Distinct();
        var regRefs = nominal.Select(n => (n.IdImportacion, n.IdRegistradorHis)).Distinct();
        var estIds = nominal.Select(n => n.IdEstablecimiento).Distinct().ToList();
        var codigos = nominal.Select(n => n.CodigoItem).Distinct().ToList();
        var upsIds = nominal.Select(n => n.IdUps).Where(u => !string.IsNullOrWhiteSpace(u)).Distinct().ToList();

        var pacMap = await HisStagingLookupHelper.ResolverPacientesAsync(_context, pacRefs);
        var perMap = await HisStagingLookupHelper.ResolverPersonalAsync(_context, perRefs);
        var regMap = await HisStagingLookupHelper.ResolverRegistradoresAsync(_context, regRefs);
        var estMap = await CargarEstablecimientosAsync(estIds);
        var catMap = await CargarCatalogoCpmsAsync(codigos);
        var upsMap = await CargarUpsAsync(upsIds);
        var tiposDoc = await _context.TiposDocumento.AsNoTracking()
            .ToDictionaryAsync(t => t.IdTipoDocumento, t => t.AbrevTipoDoc);
        var etnias = await CargarCatalogoHisAsync("ETNIA");
        var profesiones = await CargarCatalogoHisAsync("PROFESION");

        var filas = new List<string[]>(nominal.Count);
        foreach (var n in nominal)
        {
            pacMap.TryGetValue(n.IdPacienteHis, out var pac);
            perMap.TryGetValue(n.IdPersonalHis, out var per);
            regMap.TryGetValue(n.IdRegistradorHis, out var reg);
            estMap.TryGetValue(n.IdEstablecimiento, out var est);
            catMap.TryGetValue(n.CodigoItem, out var descItem);
            upsMap.TryGetValue(n.IdUps, out var descUps);

            var nombrePac = pac == null ? "" :
                TextSanitizer.Persona(pac.ApellidoPaterno, pac.ApellidoMaterno, pac.Nombres);
            var nombrePer = per == null ? "" :
                TextSanitizer.Persona(per.ApellidoPaterno, per.ApellidoMaterno, per.Nombres);
            var nombreReg = reg == null ? "" :
                TextSanitizer.Persona(reg.ApellidoPaterno, reg.ApellidoMaterno, reg.Nombres);

            var tipoDoc = pac != null && tiposDoc.TryGetValue(pac.IdTipoDocumento, out var td) ? td : "";
            var etnia = pac?.IdEtnia is var idE and > 0 && etnias.TryGetValue(idE.ToString(), out var et) ? et : "";
            var profesion = per != null && profesiones.TryGetValue(per.IdProfesion.ToString(), out var pr) ? pr : "";

            filas.Add(new[]
            {
                n.IdCita.ToString(CultureInfo.InvariantCulture),
                n.Anio.ToString(CultureInfo.InvariantCulture),
                n.Mes.ToString(CultureInfo.InvariantCulture),
                n.Dia.ToString(CultureInfo.InvariantCulture),
                TextSanitizer.Entidad(est?.Departamento) ?? "",
                TextSanitizer.Entidad(est?.Provincia) ?? "",
                TextSanitizer.Entidad(est?.Distrito) ?? "",
                TextSanitizer.Entidad(est?.MicroRed) ?? "",
                TextSanitizer.Entidad(est?.Nombre) ?? "",
                tipoDoc,
                pac?.NumeroDocumento ?? "",
                pac?.HistoriaClinica ?? "",
                nombrePac,
                pac?.Genero ?? "",
                etnia,
                pac?.FechaNacimiento.ToString("dd/MM/yyyy") ?? "",
                n.TipoEdad,
                n.EdadReg.ToString(CultureInfo.InvariantCulture),
                n.AnioActualPaciente.ToString(CultureInfo.InvariantCulture),
                n.MesActualPaciente.ToString(CultureInfo.InvariantCulture),
                n.DiaActualPaciente.ToString(CultureInfo.InvariantCulture),
                ArchivoPlanoSpColumns.GrupoEtareo(n.TipoEdad, n.EdadReg),
                n.FechaAtencion.ToString("dd/MM/yyyy"),
                n.CodigoLote ?? "",
                n.NumeroPagina?.ToString(CultureInfo.InvariantCulture) ?? "",
                n.NumeroRegistro?.ToString(CultureInfo.InvariantCulture) ?? "",
                "",
                descUps ?? "",
                n.CodigoItem,
                descItem ?? "",
                n.IdCorrelativo.ToString(CultureInfo.InvariantCulture),
                n.TipoDiagnostico ?? "",
                n.ValorLab ?? "",
                n.CondicionGestante ?? "",
                "",
                "",
                FormatoDecimal(n.Talla),
                FormatoDecimal(n.Peso),
                FormatoDecimal(n.Hemoglobina),
                FormatoDecimal(n.PerimetroAbdominal),
                FormatoDecimal(n.PerimetroCefalico),
                "",
                "",
                FormatoFechaIso(n.FechaRegistro),
                "",
                nombrePer,
                profesion,
                "",
                nombreReg
            });
        }
        return filas;
    }

    private async Task<int> ContarQueryAsync(
        HisAlcance alcance, DateTime fechaInicio, DateTime fechaFin,
        int? filtroMicrored, int? filtroIpress, string? busqueda)
    {
        var q = await ConstruirQueryAsync(alcance, fechaInicio, fechaFin, filtroMicrored, filtroIpress, busqueda);
        return await q.CountAsync();
    }

    private async Task<IQueryable<HisNominalStaging>> ConstruirQueryAsync(
        HisAlcance alcance, DateTime fechaInicio, DateTime fechaFin,
        int? filtroMicrored, int? filtroIpress, string? busqueda)
    {
        var fin = fechaFin.Date.AddDays(1);
        var inicio = fechaInicio.Date;
        if (fin <= inicio)
            throw new InvalidOperationException("La fecha final debe ser posterior a la fecha inicial.");

        var (idRed, idMicrored, idIpress) = HisNominalAlcanceHelper.ResolverFiltros(alcance, filtroMicrored, filtroIpress);
        var q = _context.HisNominalStaging.AsNoTracking()
            .Where(n => n.FechaAtencion >= inicio && n.FechaAtencion < fin);

        q = await HisNominalAlcanceHelper.FiltrarNominalAsync(_context, q, alcance, filtroMicrored, filtroIpress);

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var pacIds = await BuscarPacientesIdsAsync(busqueda.Trim());
            if (pacIds.Count == 0)
                return _context.HisNominalStaging.AsNoTracking().Where(_ => false);
            q = q.Where(n => pacIds.Contains(n.IdPacienteHis));
        }

        return q;
    }

    private async Task<HashSet<long>> BuscarPacientesIdsAsync(string busqueda)
    {
        if (busqueda.All(char.IsDigit))
            return await HisStagingLookupHelper.BuscarIdsPacienteAsync(_context, busqueda, null);
        return await HisStagingLookupHelper.BuscarIdsPacienteAsync(_context, null, busqueda);
    }

    private async Task<Dictionary<int, EstInfo>> CargarEstablecimientosAsync(List<int> ids)
    {
        var map = new Dictionary<int, EstInfo>();
        foreach (var lote in ids.Chunk(1500))
        {
            var rows = await _context.HisEstablecimientos.AsNoTracking()
                .Where(e => lote.Contains(e.IdEstablecimientoHis))
                .Select(e => new
                {
                    e.IdEstablecimientoHis,
                    e.Nombre,
                    e.MicroRed,
                    e.Departamento,
                    e.Provincia,
                    e.Distrito
                })
                .ToListAsync();
            foreach (var e in rows)
                map.TryAdd(e.IdEstablecimientoHis,
                    new EstInfo(e.Nombre, e.MicroRed, e.Departamento, e.Provincia, e.Distrito));
        }
        return map;
    }

    private async Task<Dictionary<string, string>> CargarCatalogoCpmsAsync(List<string> codigos)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var lote in codigos.Chunk(500))
        {
            var rows = await _context.HisCatalogoCpms.AsNoTracking()
                .Where(c => lote.Contains(c.CodigoItem))
                .Select(c => new { c.CodigoItem, c.Descripcion })
                .ToListAsync();
            foreach (var c in rows)
                map.TryAdd(c.CodigoItem, c.Descripcion);
        }
        return map;
    }

    private async Task<Dictionary<string, string>> CargarUpsAsync(List<string> ids)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var lote in ids.Chunk(500))
        {
            var rows = await _context.HisCatalogoUps.AsNoTracking()
                .Where(u => lote.Contains(u.IdUps))
                .Select(u => new { u.IdUps, u.Descripcion })
                .ToListAsync();
            foreach (var u in rows)
                map.TryAdd(u.IdUps, u.Descripcion);
        }
        return map;
    }

    private async Task<Dictionary<string, string>> CargarCatalogoHisAsync(string categoria)
    {
        return await _context.HisCatalogoItems.AsNoTracking()
            .Where(c => c.Categoria == categoria)
            .ToDictionaryAsync(c => c.Codigo, c => c.Descripcion);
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

    private static bool TieneAlcanceRestrictivo(int? idRed, int? idMicrored, int? idIpress) =>
        idRed.HasValue || idMicrored.HasValue || idIpress.HasValue;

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

    private static string CeldaTsv(string? v)
    {
        if (string.IsNullOrEmpty(v)) return "";
        return v.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');
    }

    private static string FormatoDecimal(decimal? v) =>
        v?.ToString(CultureInfo.InvariantCulture) ?? "";

    private static string FormatoFechaIso(DateTime? d) =>
        d?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "";

    private sealed record EstInfo(
        string? Nombre,
        string? MicroRed,
        string? Departamento,
        string? Provincia,
        string? Distrito);
}
