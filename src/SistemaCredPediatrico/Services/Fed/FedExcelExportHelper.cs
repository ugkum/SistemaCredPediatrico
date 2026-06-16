using ClosedXML.Excel;
using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Services.Fed;

internal static class FedExcelExportHelper
{
    public static byte[] Generar(FedSi02PaginaVm data, string hojaNombre, string titulo, bool incluirFechasEsperadas = false)
    {
        using var wb = new XLWorkbook();
        var hoja = wb.Worksheets.Add(hojaNombre);
        var res = data.Resumen;

        hoja.Cell(1, 1).Value = titulo;
        hoja.Cell(2, 1).Value = $"Periodo: {res.PeriodoTexto}";
        hoja.Cell(3, 1).Value = $"Denominador: {res.Denominador}  Numerador: {res.Numerador}  Avance: {res.Porcentaje}%";

        var headers = new List<string>
        {
            "Microred", "IPRESS", "Tipo doc", "N° documento", "Niño", "F. nacimiento",
            "Edad (días ref.)", "Cumple", "Detalle"
        };
        if (incluirFechasEsperadas)
            headers.Add("Criterios (fecha recibida / ventana esperada)");
        else
            headers.Add("Criterios pendientes");

        const int hdrRow = 5;
        for (var c = 0; c < headers.Count; c++)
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
            hoja.Cell(row, 10).Value = incluirFechasEsperadas
                ? string.Join("; ", f.Criterios.Select(FormatearCriterioExcel))
                : string.Join("; ", f.Criterios.Where(c => !c.Cumple).Select(c => c.Codigo));
            row++;
        }

        hoja.Columns().AdjustToContents(1, Math.Min(row, 200));
        hoja.SheetView.FreezeRows(hdrRow);

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private static string FormatearCriterioExcel(FedSi02CriterioVm c) =>
        c.Cumple
            ? $"{c.Codigo} ✓ {c.Fecha ?? c.Valor ?? ""}"
            : $"{c.Codigo} ✗ esperado ~{c.FechaEsperada ?? "?"}";
}
