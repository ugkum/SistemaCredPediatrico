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

    private static readonly string[] Columnas = {
        "MicroRed", "Nombre_Establecimiento", "Anio", "MES", "Dia",
        "Numero_Documento_Paciente", "APELLIDOS_Y_NOMBRES", "Id_Genero", "Fecha_Nacimiento_Paciente",
        "Codigo_Item", "Descripcion_Item", "Lote", "Num_Pag", "Num_Reg", "Valor_Lab", "Tipo_Diagnostico",
        "Id_Correlativo_Item", "Fecha_Atencion", "Fecha_Registro", "Id_Correlativo_Lab",
        "Edad_Reg", "Tipo_Edad", "Descripcion_Ups", "Historia_Clinica", "Ficha_Familiar",
        "Talla", "Peso", "Hemoglobina", "Fecha_Solicitud_Hb", "Fecha_Resultado_Hb",
        "NOMBRES_PERSONAL", "Descripcion_Profesion", "Descripcion_Condicion", "digitador",
        "Fecha_Modificacion", "Anio_Actual_Paciente", "Mes_Actual_Paciente", "Dia_Actual_Paciente"
    };

    private readonly DatabaseContext _context;

    public ArchivoPlanoExportService(DatabaseContext context) => _context = context;

    public Task<ArchivoPlanoContextoVm> ObtenerContextoAsync(HisAlcance alcance, int? filtroMicrored, int? filtroIpress)
    {
        return Task.FromResult(new ArchivoPlanoContextoVm
        {
            Rol = alcance.Rol ?? "",
            AlcanceTexto = TextoAlcance(alcance, filtroMicrored, filtroIpress)
        });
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
        var sb = new StringBuilder(filas.Count * 200);
        sb.AppendLine(string.Join('\t', Columnas));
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
        for (var c = 0; c < Columnas.Length; c++)
        {
            hoja.Cell(1, c + 1).Value = Columnas[c];
            hoja.Cell(1, c + 1).Style.Font.Bold = true;
            hoja.Cell(1, c + 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#e8f1f7");
        }
        var row = 2;
        foreach (var celdas in filas)
        {
            for (var c = 0; c < celdas.Length; c++)
                hoja.Cell(row, c + 1).Value = celdas[c];
            row++;
        }
        hoja.Columns().AdjustToContents(1, Math.Min(row, 120));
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

        var pacIds = nominal.Select(n => n.IdPacienteHis).Distinct().ToList();
        var perIds = nominal.Select(n => n.IdPersonalHis).Distinct().ToList();
        var regIds = nominal.Select(n => n.IdRegistradorHis).Distinct().ToList();
        var estIds = nominal.Select(n => n.IdEstablecimiento).Distinct().ToList();
        var codigos = nominal.Select(n => n.CodigoItem).Distinct().ToList();

        var pacMap = await CargarPacientesAsync(pacIds);
        var perMap = await CargarPersonalAsync(perIds);
        var regMap = await CargarRegistradoresAsync(regIds);
        var estMap = await CargarEstablecimientosAsync(estIds);
        var catMap = await CargarCatalogoAsync(codigos);

        var filas = new List<string[]>(nominal.Count);
        foreach (var n in nominal)
        {
            pacMap.TryGetValue(n.IdPacienteHis, out var pac);
            perMap.TryGetValue(n.IdPersonalHis, out var per);
            regMap.TryGetValue(n.IdRegistradorHis, out var reg);
            estMap.TryGetValue(n.IdEstablecimiento, out var est);
            catMap.TryGetValue(n.CodigoItem, out var descItem);

            var nombrePac = pac == null ? "" :
                TextSanitizer.Persona(pac.ApellidoPaterno, pac.ApellidoMaterno, pac.Nombres);
            var nombrePer = per == null ? "" :
                TextSanitizer.Persona(per.ApellidoPaterno, per.ApellidoMaterno, per.Nombres);
            var digitador = reg == null ? "" :
                TextSanitizer.Persona(reg.ApellidoPaterno, reg.ApellidoMaterno, reg.Nombres);

            filas.Add(new[]
            {
                TextSanitizer.Entidad(est?.MicroRed) ?? "",
                TextSanitizer.Entidad(est?.Nombre) ?? "",
                n.Anio.ToString(CultureInfo.InvariantCulture),
                n.Mes.ToString(CultureInfo.InvariantCulture),
                n.Dia.ToString(CultureInfo.InvariantCulture),
                pac?.NumeroDocumento ?? "",
                nombrePac,
                pac?.Genero ?? "",
                pac?.FechaNacimiento.ToString("dd/MM/yyyy") ?? "",
                n.CodigoItem,
                descItem ?? "",
                n.CodigoLote ?? "",
                n.NumeroPagina?.ToString(CultureInfo.InvariantCulture) ?? "",
                n.NumeroRegistro?.ToString(CultureInfo.InvariantCulture) ?? "",
                n.ValorLab ?? "",
                n.TipoDiagnostico ?? "",
                n.IdCorrelativo.ToString(CultureInfo.InvariantCulture),
                n.FechaAtencion.ToString("dd/MM/yyyy"),
                n.FechaRegistro?.ToString("dd/MM/yyyy") ?? "",
                n.IdDosis?.ToString(CultureInfo.InvariantCulture) ?? "",
                n.EdadReg.ToString(CultureInfo.InvariantCulture),
                n.TipoEdad,
                n.IdUps,
                pac?.HistoriaClinica ?? "",
                "",
                n.Talla?.ToString(CultureInfo.InvariantCulture) ?? "",
                n.Peso?.ToString(CultureInfo.InvariantCulture) ?? "",
                n.Hemoglobina?.ToString(CultureInfo.InvariantCulture) ?? "",
                "",
                n.FechaResultadoHb?.ToString("dd/MM/yyyy") ?? "",
                nombrePer,
                per?.IdProfesion.ToString(CultureInfo.InvariantCulture) ?? "",
                "",
                digitador,
                "",
                n.AnioActualPaciente.ToString(CultureInfo.InvariantCulture),
                n.MesActualPaciente.ToString(CultureInfo.InvariantCulture),
                n.DiaActualPaciente.ToString(CultureInfo.InvariantCulture)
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

        var (idRed, idMicrored, idIpress) = ResolverFiltros(alcance, filtroMicrored, filtroIpress);
        var q = _context.HisNominalStaging.AsNoTracking()
            .Where(n => n.FechaAtencion >= inicio && n.FechaAtencion < fin);

        if (TieneAlcanceRestrictivo(idRed, idMicrored, idIpress))
        {
            var estIds = await ObtenerEstablecimientosAlcanceAsync(idRed, idMicrored, idIpress);
            if (estIds.Count == 0)
                return _context.HisNominalStaging.AsNoTracking().Where(_ => false);
            q = q.Where(n => estIds.Contains(n.IdEstablecimiento));
        }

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
        var q = _context.HisPacientesStaging.AsNoTracking();
        if (busqueda.All(char.IsDigit))
            q = q.Where(p => p.NumeroDocumento.Contains(busqueda));
        else
        {
            q = q.Where(p =>
                p.Nombres.Contains(busqueda) ||
                p.ApellidoPaterno.Contains(busqueda) ||
                p.ApellidoMaterno.Contains(busqueda) ||
                (p.ApellidoPaterno + " " + p.ApellidoMaterno + " " + p.Nombres).Contains(busqueda));
        }
        return (await q.Select(p => p.IdPacienteHis).Distinct().Take(5000).ToListAsync()).ToHashSet();
    }

    private async Task<Dictionary<long, HisPacienteStaging>> CargarPacientesAsync(List<long> ids)
    {
        var map = new Dictionary<long, HisPacienteStaging>();
        foreach (var lote in ids.Chunk(1500))
        {
            var rows = await _context.HisPacientesStaging.AsNoTracking()
                .Where(p => lote.Contains(p.IdPacienteHis)).ToListAsync();
            foreach (var p in rows) map.TryAdd(p.IdPacienteHis, p);
        }
        return map;
    }

    private async Task<Dictionary<long, HisPersonalStaging>> CargarPersonalAsync(List<long> ids)
    {
        var map = new Dictionary<long, HisPersonalStaging>();
        foreach (var lote in ids.Chunk(1500))
        {
            var rows = await _context.HisPersonalStaging.AsNoTracking()
                .Where(p => lote.Contains(p.IdPersonalHis)).ToListAsync();
            foreach (var p in rows) map.TryAdd(p.IdPersonalHis, p);
        }
        return map;
    }

    private async Task<Dictionary<long, HisRegistradorStaging>> CargarRegistradoresAsync(List<long> ids)
    {
        var map = new Dictionary<long, HisRegistradorStaging>();
        foreach (var lote in ids.Chunk(1500))
        {
            var rows = await _context.HisRegistradoresStaging.AsNoTracking()
                .Where(r => lote.Contains(r.IdRegistradorHis)).ToListAsync();
            foreach (var r in rows) map.TryAdd(r.IdRegistradorHis, r);
        }
        return map;
    }

    private async Task<Dictionary<int, EstInfo>> CargarEstablecimientosAsync(List<int> ids)
    {
        var map = new Dictionary<int, EstInfo>();
        foreach (var lote in ids.Chunk(1500))
        {
            var rows = await _context.HisEstablecimientos.AsNoTracking()
                .Where(e => lote.Contains(e.IdEstablecimientoHis))
                .Select(e => new { e.IdEstablecimientoHis, e.Nombre, e.MicroRed })
                .ToListAsync();
            foreach (var e in rows)
                map.TryAdd(e.IdEstablecimientoHis, new EstInfo(e.Nombre, e.MicroRed));
        }
        return map;
    }

    private async Task<Dictionary<string, string>> CargarCatalogoAsync(List<string> codigos)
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

    private sealed record EstInfo(string? Nombre, string? MicroRed);
}
