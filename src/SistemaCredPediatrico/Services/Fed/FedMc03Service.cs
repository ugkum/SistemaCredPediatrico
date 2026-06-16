using System.Globalization;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.Domain.Fed;
using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Services.Fed;

public interface IFedMc03Service
{
    Task<FedSi02PaginaVm> EvaluarAsync(
        HisAlcance alcance, int anio, int mes, int? idPadron,
        int? filtroMicrored, int? filtroIpress, int pagina, int tamano);
    Task<byte[]> GenerarExcelAsync(
        HisAlcance alcance, int anio, int mes, int? idPadron,
        int? filtroMicrored, int? filtroIpress);
}

public class FedMc03Service : IFedMc03Service
{
    private const string Ficha = "MC-03.01";
    private const string Titulo = "Paquete RN: BCG + HvB + 3 CRED + tamizaje neonatal";
    private const string Meta = "Meta verificación Nov-2026: ≥ meta regional en 5/6 meses (Jun–Nov 2026)";

    private readonly DatabaseContext _context;
    private readonly IFedPadronImportService _padronService;

    public FedMc03Service(DatabaseContext context, IFedPadronImportService padronService)
    {
        _context = context;
        _padronService = padronService;
    }

    public Task<FedSi02PaginaVm> EvaluarAsync(
        HisAlcance alcance, int anio, int mes, int? idPadron,
        int? filtroMicrored, int? filtroIpress, int pagina, int tamano) =>
        EvaluarInternoAsync(alcance, anio, mes, idPadron, filtroMicrored, filtroIpress, pagina, tamano);

    public async Task<byte[]> GenerarExcelAsync(
        HisAlcance alcance, int anio, int mes, int? idPadron,
        int? filtroMicrored, int? filtroIpress)
    {
        var data = await EvaluarInternoAsync(
            alcance, anio, mes, idPadron, filtroMicrored, filtroIpress, 1, int.MaxValue, sinPaginacion: true);

        using var wb = new XLWorkbook();
        var hoja = wb.Worksheets.Add("MC-03-01");
        var res = data.Resumen;

        hoja.Cell(1, 1).Value = Titulo;
        hoja.Cell(2, 1).Value = $"Periodo: {res.PeriodoTexto}";
        hoja.Cell(3, 1).Value = $"Denominador: {res.Denominador}  Numerador: {res.Numerador}  Avance: {res.Porcentaje}%";

        var headers = new[]
        {
            "Microred", "IPRESS", "Tipo doc", "N° documento", "Niño", "F. nacimiento",
            "Edad (días ref.)", "Cumple", "Detalle", "Criterios pendientes"
        };
        const int hdrRow = 5;
        for (var c = 0; c < headers.Length; c++)
        {
            hoja.Cell(hdrRow, c + 1).Value = headers[c];
            hoja.Cell(hdrRow, c + 1).Style.Font.Bold = true;
            hoja.Cell(hdrRow, c + 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#e8f1f7");
        }

        var row = hdrRow + 1;
        foreach (var f in data.Items)
        {
            hoja.Cell(row, 1).Value = f.Microred ?? "";
            hoja.Cell(row, 2).Value = f.Establecimiento ?? "";
            hoja.Cell(row, 3).Value = f.TipoDoc;
            hoja.Cell(row, 4).Value = f.NumDoc ?? "";
            hoja.Cell(row, 5).Value = f.NombreCompleto;
            hoja.Cell(row, 6).Value = f.FechaNacimiento ?? "";
            hoja.Cell(row, 7).Value = f.EdadDias;
            hoja.Cell(row, 8).Value = f.Cumple ? "Sí" : "No";
            hoja.Cell(row, 9).Value = f.DetalleCumplimiento ?? "";
            hoja.Cell(row, 10).Value = string.Join("; ", f.Criterios.Where(c => !c.Cumple).Select(c => c.Codigo));
            row++;
        }

        hoja.Columns().AdjustToContents(1, Math.Min(row, 200));
        hoja.SheetView.FreezeRows(hdrRow);

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private async Task<FedSi02PaginaVm> EvaluarInternoAsync(
        HisAlcance alcance, int anio, int mes, int? idPadron,
        int? filtroMicrored, int? filtroIpress, int pagina, int tamano, bool sinPaginacion = false)
    {
        pagina = Math.Max(1, pagina);
        tamano = sinPaginacion ? int.MaxValue : Math.Clamp(tamano, 10, 200);

        var padronImp = idPadron.HasValue
            ? await _context.FedPadronImportaciones.AsNoTracking().FirstOrDefaultAsync(p => p.IdImportacion == idPadron)
            : await _padronService.ObtenerActivoAsync();

        var finMes = new DateTime(anio, mes, DateTime.DaysInMonth(anio, mes));
        var cultura = CultureInfo.GetCultureInfo("es-PE");

        var resumen = new FedSi02ResumenVm
        {
            Ficha = Ficha,
            Titulo = Titulo,
            Anio = anio,
            Mes = mes,
            PeriodoTexto = $"{cultura.DateTimeFormat.GetMonthName(mes)} {anio}",
            MetaTexto = Meta
        };

        if (padronImp == null)
            return new FedSi02PaginaVm { Resumen = resumen, Pagina = pagina, Tamano = tamano };

        var (idRed, idMicrored, idIpress) = FedOrgHelper.ResolverFiltros(alcance, filtroMicrored, filtroIpress);
        var filtrarOrg = FedOrgHelper.TieneAlcanceRestrictivo(idRed, idMicrored, idIpress);
        var codigosPermitidos = await FedOrgHelper.ObtenerCodigosRenipressAlcanceAsync(_context, idRed, idMicrored, idIpress);
        var mapaOrg = await FedOrgHelper.CargarMapaRenipressAsync(_context);

        var candidatos = await _context.FedPadronNinos.AsNoTracking()
            .Where(n => n.IdImportacion == padronImp.IdImportacion && n.EsDenominadorFed && n.FechaNacimiento != null)
            .Where(n => n.TipoSeguro == null || n.TipoSeguro == 0 || n.TipoSeguro == 1)
            .ToListAsync();

        if (filtrarOrg)
            candidatos = candidatos.Where(n => FedOrgHelper.PasaFiltroOrg(n, codigosPermitidos, true)).ToList();

        candidatos = candidatos
            .Where(n => n.FechaNacimiento != null && FedMc03HisHelper.EsDenominador29DiasEnMes(n.FechaNacimiento.Value, anio, mes))
            .ToList();

        var docs = candidatos
            .Where(c => !string.IsNullOrWhiteSpace(c.NumeroDocumento))
            .Select(c => c.NumeroDocumento!.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var hisPorDoc = await FedHisDocumentLoader.CargarPorDocumentosAsync(
            _context, docs, finMes.AddDays(-60), finMes);

        var filasEval = new List<FedSi02FilaVm>();
        foreach (var n in candidatos)
        {
            if (n.FechaNacimiento == null || string.IsNullOrWhiteSpace(n.NumeroDocumento)) continue;
            var fnac = n.FechaNacimiento.Value;
            var edadRef = FedMc03HisHelper.EdadDias(fnac, finMes);

            hisPorDoc.TryGetValue(n.NumeroDocumento.Trim().ToUpperInvariant(), out var hisRows);
            var eventos = FedMc03HisHelper.MapearEventos(hisRows ?? [], fnac);
            var (microred, ipress) = FedOrgHelper.ResolverOrgPadron(n, mapaOrg);
            filasEval.Add(EvaluarNino(n, fnac, edadRef, eventos, microred, ipress));
        }

        resumen.Denominador = filasEval.Count;
        resumen.Numerador = filasEval.Count(f => f.Cumple);
        resumen.Porcentaje = resumen.Denominador > 0
            ? Math.Round(100m * resumen.Numerador / resumen.Denominador, 1)
            : 0;

        var items = filasEval
            .OrderBy(f => f.Microred)
            .ThenBy(f => f.Establecimiento)
            .ThenBy(f => f.NombreCompleto)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .ToList();

        return new FedSi02PaginaVm
        {
            Resumen = resumen,
            Total = filasEval.Count,
            Pagina = pagina,
            Tamano = sinPaginacion ? filasEval.Count : tamano,
            Items = items,
            Padron = new FedPadronResumenVm
            {
                IdImportacion = padronImp.IdImportacion,
                ArchivoNombre = padronImp.ArchivoNombre,
                TotalFilas = padronImp.TotalFilas,
                FilasDenominador = padronImp.FilasDenominador,
                FechaCarga = padronImp.FechaCarga,
                Activo = padronImp.Activo
            }
        };
    }

    private static FedSi02FilaVm EvaluarNino(
        FedPadronNino n, DateTime fnac, int edadRef, List<FedEventoHis> ev,
        string? microred, string? ipress)
    {
        var nombre = $"{n.ApellidoPaterno} {n.ApellidoMaterno} {n.Nombres}".Trim();
        var tipoDoc = n.TipoDocumentoResuelto == 1 ? "DNI" : "CNV";

        var bcg = FedMc03HisHelper.PrimeraVacuna(ev, FedMc03HisHelper.CodigoBcg, 1);
        var hvb = FedMc03HisHelper.PrimeraVacuna(ev, FedMc03HisHelper.CodigoHvb, 1);
        var tamizaje = FedMc03HisHelper.PrimerTamizaje(ev);
        var cred1 = FedMc03HisHelper.PrimerCredEnVentana(ev, 3, 6);
        var cred2 = FedMc03HisHelper.PrimerCredEnVentana(ev, 7, 14);
        var cred3 = FedMc03HisHelper.PrimerCredEnVentana(ev, 15, 21);
        var intervaloOk = cred1 != null && cred2 != null && cred3 != null
            && (cred2.Fecha - cred1.Fecha).Days >= 7
            && (cred3.Fecha - cred2.Fecha).Days >= 7;

        var criterios = new List<FedSi02CriterioVm>
        {
            FedCriterioHelper.Criterio("BCG-24H", "BCG (90585) ≤24h de vida", bcg != null, fnac, 0, 1, bcg?.Fecha, bcg?.ValorLab),
            FedCriterioHelper.Criterio("HVB-24H", "HvB (90744) ≤24h de vida", hvb != null, fnac, 0, 1, hvb?.Fecha, hvb?.ValorLab),
            FedCriterioHelper.Criterio("CRED-1", "1er CRED (99381.01) días 3-6", cred1 != null, fnac, 3, 6, cred1?.Fecha, null),
            FedCriterioHelper.Criterio("CRED-2", "2do CRED (99381.01) días 7-14", cred2 != null, fnac, 7, 14, cred2?.Fecha, null),
            FedCriterioHelper.Criterio("CRED-3", "3er CRED (99381.01) días 15-21", cred3 != null, fnac, 15, 21, cred3?.Fecha, null),
            FedCriterioHelper.CriterioSinVentana("CRED-INT", "Intervalo ≥7 días entre CRED", intervaloOk, cred3?.Fecha, null,
                cred1 != null ? $"{fnac.AddDays(7):dd/MM/yy}+" : "7d entre CRED"),
            FedCriterioHelper.Criterio("TAMIZAJE", "Tamizaje neonatal (36416) días 2-6", tamizaje != null, fnac, 2, 6, tamizaje?.Fecha, tamizaje?.ValorLab)
        };

        var cumple = criterios.All(c => c.Cumple);
        var falta = string.Join(", ", criterios.Where(c => !c.Cumple).Select(c => c.Codigo));
        var detalle = cumple ? "Cumple paquete MC-03.01" : $"Falta: {falta}";

        return new FedSi02FilaVm
        {
            Microred = microred,
            Establecimiento = ipress ?? n.NombreEess,
            TipoDoc = tipoDoc,
            NumDoc = n.NumeroDocumento,
            NombreCompleto = nombre,
            FechaNacimiento = fnac.ToString("yyyy-MM-dd"),
            EdadDias = edadRef,
            Cumple = cumple,
            Criterios = criterios,
            DetalleCumplimiento = detalle
        };
    }
}
