using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Respositories.Abstract;
using SistemaCredPediatrico.Services.CredCalidad;

namespace SistemaCredPediatrico.Services;

public class CredRegistroDiarioService : ICredRegistroDiarioService
{
    private readonly DatabaseContext _context;
    private readonly ICredCalidadDatosService _calidadService;

    private static readonly (string Tab, string Hoja, int MaxControles)[] ConfigHojas =
    {
        ("rn", "CRED RN", 3),
        ("m1", "CRED MENOR DE 1 AÑO", 7),
        ("1", "CRED NIÑOS 1 AÑO", 4),
        ("2", "CRED DE 2 AÑOS", 2),
        ("3", "CRED DE 3 AÑOS", 2),
        ("4", "CRED DE 4 AÑOS", 2),
        ("5", "CRED DE 5 AÑOS", 1)
    };

    public CredRegistroDiarioService(DatabaseContext context, ICredCalidadDatosService calidadService)
    {
        _context = context;
        _calidadService = calidadService;
    }

    public Task<PaginacionResultado<RegistroDiarioFilaVm>> ListarFilasPaginadoAsync(
        string? grupoEdad, int? filtroAnio, int? filtroMes, int? filtroDia,
        int? idIpress, int? idMicrored, int? idRed, string? buscar,
        int pagina, int tamanoPagina) =>
        ListarInternoPaginadoAsync(grupoEdad, filtroAnio, filtroMes, filtroDia,
            idIpress, idMicrored, idRed, buscar, pagina, tamanoPagina);

    public Task<List<RegistroDiarioFilaVm>> ListarFilasAsync(
        string? grupoEdad, int? filtroAnio, int? filtroMes, int? filtroDia,
        int? idIpress, int? idMicrored, int? idRed, string? buscar = null) =>
        ListarInternoAsync(grupoEdad, filtroAnio, filtroMes, filtroDia, idIpress, idMicrored, idRed, buscar);

    public async Task<int> ContarImportadosAsync(
        int? filtroAnio, int? filtroMes, int? filtroDia,
        int? idIpress, int? idMicrored, int? idRed, string? buscar = null)
    {
        var query = ConstruirQuery(null, filtroAnio, filtroMes, filtroDia, idIpress, idMicrored, idRed, buscar);
        return await query.CountAsync(c => c.ImportadoHis || c.Paciente!.ImportadoHis);
    }

    public async Task<Dictionary<string, int>> ContarFilasPorGrupoAsync(
        int? filtroAnio, int? filtroMes, int? filtroDia,
        int? idIpress, int? idMicrored, int? idRed, string? buscar = null)
    {
        var baseQuery = ConstruirQuery(null, filtroAnio, filtroMes, filtroDia, idIpress, idMicrored, idRed, buscar);
        var resultado = new Dictionary<string, int>
        {
            [""] = await baseQuery.CountAsync()
        };

        foreach (var tab in CredGrupoEdadHelper.TabsPediatricos)
            resultado[tab.Clave] = await FiltrarPorGrupo(baseQuery, tab.Clave).CountAsync();

        return resultado;
    }

    public async Task<byte[]> GenerarExcelRegistroDiarioAsync(
        int? filtroAnio, int? filtroMes, int? filtroDia,
        int? idIpress, int? idMicrored, int? idRed)
    {
        var todas = await ListarInternoAsync(null, filtroAnio, filtroMes, filtroDia, idIpress, idMicrored, idRed, null);

        using var wb = new XLWorkbook();
        foreach (var cfg in ConfigHojas)
        {
            var filas = todas.Where(f => f.TabGrupo == cfg.Tab).OrderBy(f => f.FechaAtencion).ToList();
            CrearHojaRegistro(wb, cfg.Hoja, cfg.MaxControles, filas);
        }

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private async Task<PaginacionResultado<RegistroDiarioFilaVm>> ListarInternoPaginadoAsync(
        string? grupoEdad, int? filtroAnio, int? filtroMes, int? filtroDia,
        int? idIpress, int? idMicrored, int? idRed, string? buscar,
        int pagina, int tamanoPagina)
    {
        var query = ConstruirQuery(grupoEdad, filtroAnio, filtroMes, filtroDia, idIpress, idMicrored, idRed, buscar);
        var total = await query.CountAsync();

        var lista = await query
            .OrderBy(c => c.FechaControl)
            .ThenBy(c => c.Paciente!.Apellidos)
            .Skip((pagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .ToListAsync();

        return new PaginacionResultado<RegistroDiarioFilaVm>
        {
            Items = await MapFilasAsync(lista, idIpress, idMicrored, idRed),
            TotalRegistros = total,
            PaginaActual = pagina,
            TamanoPagina = tamanoPagina
        };
    }

    private async Task<List<RegistroDiarioFilaVm>> ListarInternoAsync(
        string? grupoEdad, int? filtroAnio, int? filtroMes, int? filtroDia,
        int? idIpress, int? idMicrored, int? idRed, string? buscar)
    {
        var query = ConstruirQuery(grupoEdad, filtroAnio, filtroMes, filtroDia, idIpress, idMicrored, idRed, buscar);
        var lista = await query
            .OrderBy(c => c.FechaControl)
            .ThenBy(c => c.Paciente!.Apellidos)
            .ToListAsync();

        return await MapFilasAsync(lista, idIpress, idMicrored, idRed);
    }

    private async Task<Dictionary<long, (string? Lote, int Pagina, int Registro)>> CargarTrazabilidadPorCitaAsync(
        IEnumerable<long> idCitas)
    {
        var ids = idCitas.Distinct().ToList();
        var map = new Dictionary<long, (string? Lote, int Pagina, int Registro)>();
        if (ids.Count == 0) return map;

        foreach (var loteIds in ids.Chunk(800))
        {
            var rows = await _context.HisNominalStaging.AsNoTracking()
                .Where(n => loteIds.Contains(n.IdCita))
                .OrderBy(n => n.IdCita)
                .ThenBy(n => n.IdCorrelativo)
                .Select(n => new
                {
                    n.IdCita,
                    n.CodigoLote,
                    n.NumeroPagina,
                    n.NumeroRegistro,
                    n.IdImportacion,
                    n.IdCorrelativo
                })
                .ToListAsync();

            foreach (var g in rows.GroupBy(r => r.IdCita))
            {
                var h = g.First();
                var tr = CoquitoTrazabilidadHelper.Resolver(
                    h.CodigoLote, h.NumeroPagina, h.NumeroRegistro,
                    h.IdImportacion, h.IdCorrelativo, 0, 0);
                map[g.Key] = (tr.Lote, tr.Pagina, tr.Registro);
            }
        }

        return map;
    }

    private async Task<List<RegistroDiarioFilaVm>> MapFilasAsync(
        List<ControlIntegrado> lista,
        int? idIpress, int? idMicrored, int? idRed)
    {
        var traza = await CargarTrazabilidadPorCitaAsync(
            lista.Where(c => c.HisIdCita is > 0).Select(c => c.HisIdCita!.Value));
        var filas = lista.Select(c => MapFila(c, traza)).ToList();
        await EnriquecerObservacionesCoquitoAsync(filas, lista, idIpress, idMicrored, idRed);
        return filas;
    }

    private async Task EnriquecerObservacionesCoquitoAsync(
        List<RegistroDiarioFilaVm> filas,
        List<ControlIntegrado> controles,
        int? idIpress, int? idMicrored, int? idRed)
    {
        var porMes = controles
            .Where(c => c.HisIdCita is > 0)
            .GroupBy(c => (c.FechaControl.Year, c.FechaControl.Month))
            .ToList();
        if (porMes.Count == 0) return;

        var obsPorCita = new Dictionary<long, List<RegistroCoquitoObservacionVm>>();
        foreach (var g in porMes)
        {
            var ids = g.Select(c => c.HisIdCita!.Value).Distinct();
            var parcial = await _calidadService.ObservacionesPorCitasAsync(
                idRed, idMicrored, idIpress, g.Key.Year, g.Key.Month, ids);
            foreach (var kv in parcial)
                obsPorCita[kv.Key] = kv.Value;
        }

        for (var i = 0; i < filas.Count; i++)
        {
            var c = controles[i];
            if (c.HisIdCita is not > 0) continue;

            filas[i].HisIdCita = c.HisIdCita;
            if (!obsPorCita.TryGetValue(c.HisIdCita.Value, out var obs) || obs.Count == 0)
                continue;

            filas[i].ObservacionesCoquito = obs;
            filas[i].CantidadObservacionesCoquito = obs.Count;
            filas[i].TieneObservacionCoquito = true;
        }
    }

    private IQueryable<ControlIntegrado> ConstruirQuery(
        string? grupoEdad, int? filtroAnio, int? filtroMes, int? filtroDia,
        int? idIpress, int? idMicrored, int? idRed, string? buscar)
    {
        var query = _context.ControlIntegrados
            .AsNoTracking()
            .Include(c => c.Paciente!).ThenInclude(p => p.TipoDocumento)
            .Include(c => c.Paciente!).ThenInclude(p => p.Ipress)
            .Where(c => c.Realizado && c.Paciente != null)
            .AsQueryable();

        if (idIpress.HasValue)
            query = query.Where(c => c.Paciente!.IdIpress == idIpress);
        else if (idMicrored.HasValue)
            query = query.Where(c => c.Paciente!.Ipress != null && c.Paciente.Ipress.IdMicrored == idMicrored);
        else if (idRed.HasValue)
            query = query.Where(c => c.Paciente!.Ipress != null && c.Paciente.Ipress.Microred != null
                && c.Paciente.Ipress.Microred.IdRed == idRed);

        if (filtroAnio.HasValue)
            query = query.Where(c => c.FechaControl.Year == filtroAnio.Value);
        if (filtroMes.HasValue)
            query = query.Where(c => c.FechaControl.Month == filtroMes.Value);
        if (filtroDia.HasValue)
            query = query.Where(c => c.FechaControl.Day == filtroDia.Value);

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            buscar = buscar.Trim().ToLower();
            query = query.Where(c =>
                (c.Paciente!.Dni != null && c.Paciente.Dni.ToLower().Contains(buscar)) ||
                (c.Paciente.Nombres != null && c.Paciente.Nombres.ToLower().Contains(buscar)) ||
                (c.Paciente.Apellidos != null && c.Paciente.Apellidos.ToLower().Contains(buscar)) ||
                (c.Paciente.HistoriClinica != null && c.Paciente.HistoriClinica.ToLower().Contains(buscar)));
        }

        if (!string.IsNullOrWhiteSpace(grupoEdad))
            query = FiltrarPorGrupo(query, grupoEdad);

        return query;
    }

    private static IQueryable<ControlIntegrado> FiltrarPorGrupo(IQueryable<ControlIntegrado> query, string grupoEdad) =>
        grupoEdad switch
        {
            "rn" => query.Where(c =>
                EF.Functions.DateDiffDay(c.Paciente!.FechaNacimiento, c.FechaControl) >= 0 &&
                EF.Functions.DateDiffDay(c.Paciente.FechaNacimiento, c.FechaControl) < 30),
            "m1" => query.Where(c =>
                EF.Functions.DateDiffDay(c.Paciente!.FechaNacimiento, c.FechaControl) >= 30 &&
                EF.Functions.DateDiffDay(c.Paciente.FechaNacimiento, c.FechaControl) < 365),
            "1" => query.Where(c =>
                EF.Functions.DateDiffDay(c.Paciente!.FechaNacimiento, c.FechaControl) >= 365 &&
                EF.Functions.DateDiffDay(c.Paciente.FechaNacimiento, c.FechaControl) < 730),
            "2" => query.Where(c =>
                EF.Functions.DateDiffDay(c.Paciente!.FechaNacimiento, c.FechaControl) >= 730 &&
                EF.Functions.DateDiffDay(c.Paciente.FechaNacimiento, c.FechaControl) < 1095),
            "3" => query.Where(c =>
                EF.Functions.DateDiffDay(c.Paciente!.FechaNacimiento, c.FechaControl) >= 1095 &&
                EF.Functions.DateDiffDay(c.Paciente.FechaNacimiento, c.FechaControl) < 1460),
            "4" => query.Where(c =>
                EF.Functions.DateDiffDay(c.Paciente!.FechaNacimiento, c.FechaControl) >= 1460 &&
                EF.Functions.DateDiffDay(c.Paciente.FechaNacimiento, c.FechaControl) < 1825),
            "5" => query.Where(c =>
                EF.Functions.DateDiffDay(c.Paciente!.FechaNacimiento, c.FechaControl) >= 1825 &&
                EF.Functions.DateDiffDay(c.Paciente.FechaNacimiento, c.FechaControl) < 2190),
            _ => query
        };

    private static RegistroDiarioFilaVm MapFila(
        ControlIntegrado c,
        IReadOnlyDictionary<long, (string? Lote, int Pagina, int Registro)>? traza = null)
    {
        var p = c.Paciente!;
        var tab = CredGrupoEdadHelper.MapearNombreGrupoATab(c.GrupoEdad)
            ?? CredGrupoEdadHelper.ObtenerClaveGrupo(p.FechaNacimiento, c.FechaControl);

        var fila = new RegistroDiarioFilaVm
        {
            IdControl = c.IdControl,
            IdPaciente = c.IdPaciente,
            FechaAtencion = c.FechaControl,
            Dni = p.Dni,
            HistoriaClinica = p.HistoriClinica,
            NombreCompleto = $"{p.Nombres} {p.Apellidos}".Trim(),
            FechaNacimiento = p.FechaNacimiento,
            Sexo = p.Sexo ?? "M",
            EdadTexto = FormatearEdad(c.EdadDias, c.EdadMeses),
            GrupoEdad = c.GrupoEdad,
            TabGrupo = tab,
            NumeroControl = c.NumeroControl,
            Peso = c.Peso,
            Talla = c.Talla,
            PerimetroCefalico = c.PerimetroCefalico,
            PerimetroAbdominal = c.PerimetroAbdominal,
            DxNut = AbreviarDx(c.DiagnosticoNutricional),
            DxDes = AbreviarDx(c.DiagnosticoTalla),
            Hemoglobina = c.HemoglobinaAjustada ?? c.Hemoglobina,
            VitaminaA = c.VitaminaAEntregada
                ? CoquitoVitaminaCatalog.EtiquetaPresentacion(c.DosisVitaminaA, c.EdadMeses)
                : null,
            Polimaltosado = c.SuplementoEntregado && c.TipoSuplemento == "POLIMALTOSADO"
                ? CoquitoSuplementacionCatalog.EtiquetaPresentacionControl(
                    c.Observaciones, c.NumeroSuplemento, c.TipoSuplemento)
                : null,
            SulfatoFerroso = c.SuplementoEntregado && c.TipoSuplemento == "SULFATO_FERROSO"
                ? CoquitoSuplementacionCatalog.EtiquetaPresentacionControl(
                    c.Observaciones, c.NumeroSuplemento, c.TipoSuplemento)
                : null,
            ConsejeriaNut = c.Observaciones,
            IpressNombre = p.Ipress?.Nombre,
            Observaciones = c.Observaciones,
            ImportadoHis = c.ImportadoHis || p.ImportadoHis
        };

        if (c.HisIdCita is > 0 && traza != null && traza.TryGetValue(c.HisIdCita.Value, out var tr))
        {
            fila.CodigoLote = tr.Lote;
            fila.PaginaNominal = tr.Pagina > 0 ? tr.Pagina : null;
            fila.RegistroNominal = tr.Registro > 0 ? tr.Registro : null;
            fila.Trazabilidad = CoquitoTrazabilidadHelper.Formatear(tr.Lote, tr.Pagina, tr.Registro);
        }

        return fila;
    }

    private static void CrearHojaRegistro(
        XLWorkbook wb, string nombreHoja, int maxControles, List<RegistroDiarioFilaVm> filas)
    {
        var ws = wb.Worksheets.Add(nombreHoja.Length > 31 ? nombreHoja[..31] : nombreHoja);
        var colFin = 20 + maxControles;
        var colCtrlIni = 21;

        const string verdeMinsa = "#1B5E20";
        const string zebra = "#F5F8F5";
        const string borde = "#D0D7D0";

        var headers = new[] { "FECHA DE ATENCIÓN", "DNI/CNV", "HC", "LOTE", "PÁG", "REG", "NOMBRES Y APELLIDOS", "FECHA DE NACIMIENTO", "EDAD", "",
            "PESO", "TALLA", "PC", "DX. NUT", "DX. DES", "HB", "VA", "PO", "SF", "MN" };
        for (var i = 0; i < headers.Length; i++)
            ws.Cell(1, i + 1).Value = headers[i];

        ws.Range(1, 9, 1, 10).Merge();
        ws.Cell(1, colCtrlIni).Value = "Nº CONTROL CRED";
        if (maxControles > 1)
            ws.Range(1, colCtrlIni, 1, colFin).Merge();

        ws.Cell(2, 9).Value = "M";
        ws.Cell(2, 10).Value = "F";
        for (var n = 1; n <= maxControles; n++)
            ws.Cell(2, 20 + n).Value = n;

        for (var c = 1; c <= 8; c++)
            ws.Range(1, c, 2, c).Merge();
        for (var c = 11; c <= 20; c++)
            ws.Range(1, c, 2, c).Merge();

        var hdr = ws.Range(1, 1, 2, colFin);
        hdr.Style.Font.SetBold().Font.SetFontName("Calibri").Font.SetFontSize(9);
        hdr.Style.Fill.SetBackgroundColor(XLColor.FromHtml(verdeMinsa));
        hdr.Style.Font.SetFontColor(XLColor.White);
        hdr.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        hdr.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        hdr.Style.Alignment.WrapText = true;
        hdr.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        hdr.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        hdr.Style.Border.OutsideBorderColor = XLColor.FromHtml(borde);
        hdr.Style.Border.InsideBorderColor = XLColor.FromHtml(borde);
        ws.Row(1).Height = 24;
        ws.Row(2).Height = 20;

        var fila = 3;
        foreach (var f in filas)
        {
            ws.Cell(fila, 1).Value = f.FechaAtencion;
            ws.Cell(fila, 1).Style.DateFormat.Format = "dd/MM/yyyy";
            ws.Cell(fila, 2).Value = f.Dni ?? "";
            ws.Cell(fila, 3).Value = f.HistoriaClinica ?? "";
            ws.Cell(fila, 4).Value = f.CodigoLote ?? "";
            ws.Cell(fila, 5).Value = f.PaginaNominal.HasValue ? f.PaginaNominal.Value : "";
            ws.Cell(fila, 6).Value = f.RegistroNominal.HasValue ? f.RegistroNominal.Value : "";
            ws.Cell(fila, 7).Value = f.NombreCompleto;
            ws.Cell(fila, 8).Value = f.FechaNacimiento;
            ws.Cell(fila, 8).Style.DateFormat.Format = "dd/MM/yyyy";
            if (f.Sexo == "M")
                ws.Cell(fila, 9).Value = f.EdadTexto;
            else
                ws.Cell(fila, 10).Value = f.EdadTexto;
            if (f.Peso.HasValue) ws.Cell(fila, 11).Value = f.Peso.Value;
            if (f.Talla.HasValue) ws.Cell(fila, 12).Value = f.Talla.Value;
            if (f.PerimetroCefalico.HasValue) ws.Cell(fila, 13).Value = f.PerimetroCefalico.Value;
            ws.Cell(fila, 14).Value = f.DxNut;
            ws.Cell(fila, 15).Value = f.DxDes;
            if (f.Hemoglobina.HasValue) ws.Cell(fila, 16).Value = f.Hemoglobina.Value;
            if (f.VitaminaA != null) ws.Cell(fila, 17).Value = f.VitaminaA;
            if (f.Polimaltosado != null) ws.Cell(fila, 18).Value = f.Polimaltosado;
            if (f.SulfatoFerroso != null) ws.Cell(fila, 19).Value = f.SulfatoFerroso;
            if (f.ConsejeriaNut != null) ws.Cell(fila, 20).Value = f.ConsejeriaNut;

            if (f.NumeroControl >= 1 && f.NumeroControl <= maxControles)
            {
                var colCtrl = 20 + f.NumeroControl;
                ws.Cell(fila, colCtrl).Value = "X";
                ws.Cell(fila, colCtrl).Style
                    .Font.SetBold().Font.SetFontColor(XLColor.FromHtml("#BF360C"))
                    .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
            }

            var rng = ws.Range(fila, 1, fila, colFin);
            rng.Style.Font.SetFontName("Calibri").Font.SetFontSize(10);
            rng.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            rng.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            rng.Style.Border.OutsideBorderColor = XLColor.FromHtml(borde);
            rng.Style.Border.InsideBorderColor = XLColor.FromHtml(borde);
            rng.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            ws.Range(fila, 1, fila, 6).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
            ws.Range(fila, 8, fila, 10).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
            ws.Range(fila, 11, fila, colFin).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
            ws.Cell(fila, 7).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Left);

            if (fila % 2 == 0)
                rng.Style.Fill.SetBackgroundColor(XLColor.FromHtml(zebra));

            fila++;
        }

        ws.Column(1).Width = 14;
        ws.Column(2).Width = 14;
        ws.Column(3).Width = 10;
        ws.Column(4).Width = 10;
        ws.Column(5).Width = 5;
        ws.Column(6).Width = 5;
        ws.Column(7).Width = 32;
        ws.Column(8).Width = 14;
        ws.Column(9).Width = 6;
        ws.Column(10).Width = 6;
        for (var c = 11; c <= colFin; c++)
            ws.Column(c).Width = 9;

        if (filas.Count > 0)
            ws.Range(1, 1, fila - 1, colFin).SetAutoFilter();

        ws.SheetView.FreezeRows(2);
    }

    private static string FormatearEdad(int edadDias, int edadMeses)
    {
        if (edadDias < 30) return $"{edadDias}D";
        if (edadMeses < 12) return $"{edadMeses}M";
        var años = edadMeses / 12;
        var meses = edadMeses % 12;
        return meses == 0 ? $"{años}A" : $"{años}A{meses}M";
    }

    private static string AbreviarDx(string? dx) =>
        string.IsNullOrWhiteSpace(dx) ? "" :
        dx.Equals("Normal", StringComparison.OrdinalIgnoreCase) ? "N" :
        dx.Length > 8 ? dx[..8] : dx;
}
