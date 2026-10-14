using ClosedXML.Excel;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Services.CredCalidad;

namespace SistemaCredPediatrico.Services;

internal static class ControlCredExcelExportHelper
{
    private static readonly Dictionary<string, (string Header, string Celda)> GrupoColores = new()
    {
        ["Control RN"] = ("#FEF3C7", "#FFFBEB"),
        ["< 1 año"] = ("#FFE4E6", "#FFF1F2"),
        ["1 año"] = ("#EDE9FE", "#F5F3FF"),
        ["2 años"] = ("#E0F2FE", "#F0F9FF"),
        ["3 años"] = ("#CCFBF1", "#F0FDFA"),
        ["4 años"] = ("#E0E7FF", "#EEF2FF"),
        ["5 años"] = ("#D1FAE5", "#ECFDF5")
    };

    public static byte[] Generar(ControlCredSeguimientoPaginaVm data, string? alcanceTexto)
    {
        var cultura = new System.Globalization.CultureInfo("es-PE");
        var rango = FormatearRango(data.FnacDesde, data.FnacHasta, cultura);
        var cols = data.Columnas;
        const int colInicioCred = 12;

        using var wb = new XLWorkbook();
        var hoja = wb.Worksheets.Add("Control CRED");

        hoja.Cell(1, 1).Value = "UGKUM INNOVA — Seguimiento Control CRED";
        hoja.Cell(1, 1).Style.Font.Bold = true;
        hoja.Cell(1, 1).Style.Font.FontSize = 14;
        hoja.Cell(2, 1).Value = alcanceTexto ?? "";
        hoja.Cell(3, 1).Value = data.ModoBusqueda
            ? "Modo: búsqueda individual · historial completo 0–5 años"
            : $"Niños menores de 5 años · nacidos {rango}";
        hoja.Cell(4, 1).Value = $"Generado: {DateTime.Now:dd/MM/yyyy HH:mm} · {data.Total} niño(s) · {data.TotalControles} control(es) registrado(s)";

        const int hdrGrupo = 6;
        const int hdrCol = 7;

        var headersFijos = new[]
        {
            "Microred", "Establecimiento", "DNI", "Apellidos y nombres", "F. nacimiento", "Sexo",
            "Edad A", "Edad M", "Edad D", "Avance", "Estado avance"
        };

        for (var c = 0; c < headersFijos.Length; c++)
        {
            var cell = hoja.Cell(hdrGrupo, c + 1);
            cell.Value = headersFijos[c];
            AplicarHeader(cell, "#F1F5F9");
            hoja.Range(hdrGrupo, c + 1, hdrCol, c + 1).Merge();
        }

        var grupoActual = "";
        var inicioGrupo = colInicioCred;
        for (var i = 0; i < cols.Count; i++)
        {
            var col = cols[i];
            var colIdx = colInicioCred + i;

            if (col.Grupo != grupoActual)
            {
                if (i > 0)
                {
                    var fin = colIdx - 1;
                    MergeGrupo(hoja, hdrGrupo, inicioGrupo, fin, grupoActual);
                }
                grupoActual = col.Grupo;
                inicioGrupo = colIdx;
            }

            var hdr = hoja.Cell(hdrCol, colIdx);
            hdr.Value = col.Etiqueta;
            var (headerColor, _) = GrupoColores.GetValueOrDefault(col.Grupo, ("#E2E8F0", "#F8FAFC"));
            AplicarHeader(hdr, headerColor);
        }

        if (cols.Count > 0)
            MergeGrupo(hoja, hdrGrupo, inicioGrupo, colInicioCred + cols.Count - 1, grupoActual);

        var row = hdrCol + 1;
        foreach (var f in data.Items)
        {
            hoja.Cell(row, 1).Value = f.MicroredActual ?? "";
            hoja.Cell(row, 2).Value = f.IpressActual ?? "";
            hoja.Cell(row, 3).Value = f.Dni ?? "";
            hoja.Cell(row, 4).Value = f.NombreCompleto;
            hoja.Cell(row, 5).Value = f.FechaNacimiento ?? "";
            hoja.Cell(row, 6).Value = f.Sexo ?? "";
            hoja.Cell(row, 7).Value = f.EdadAnios;
            hoja.Cell(row, 8).Value = f.EdadMeses;
            hoja.Cell(row, 9).Value = f.EdadDias;
            hoja.Cell(row, 10).Value = f.ControlesRealizados;
            hoja.Cell(row, 11).Value = $"{f.ControlesRealizados}/{f.ControlesEsperados}";

            for (var i = 0; i < cols.Count; i++)
            {
                var clave = cols[i].Clave;
                var colIdx = colInicioCred + i;
                var cel = f.Celdas.GetValueOrDefault(clave);
                var cell = hoja.Cell(row, colIdx);
                var (_, celdaColor) = GrupoColores.GetValueOrDefault(cols[i].Grupo, ("#E2E8F0", "#F8FAFC"));
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml(celdaColor);

                if (cel == null || cel.Estado == "futuro")
                {
                    cell.Value = "";
                    continue;
                }

                cell.Value = cel.Valor ?? "";
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                switch (cel.Estado)
                {
                    case "realizado":
                        cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#A7F3D0");
                        cell.Style.Font.FontColor = XLColor.FromHtml("#047857");
                        cell.Style.Font.Bold = true;
                        if (!string.IsNullOrEmpty(cel.Ipress))
                        {
                            var cmt = cell.CreateComment();
                            cmt.AddText(cel.Ipress);
                            if (!string.IsNullOrEmpty(cel.Microred))
                                cmt.AddText("\n" + cel.Microred);
                        }
                        break;
                    case "vencido":
                        cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#FECACA");
                        cell.Style.Font.FontColor = XLColor.FromHtml("#B91C1C");
                        cell.Style.Font.Bold = true;
                        if (!string.IsNullOrEmpty(cel.VentanaTexto))
                        {
                            var cmt = cell.CreateComment();
                            cmt.AddText($"No registrado\nVentana: {cel.VentanaTexto}");
                        }
                        break;
                    case "pendiente":
                        cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#FDE68A");
                        cell.Style.Font.FontColor = XLColor.FromHtml("#92400E");
                        cell.Style.Font.Bold = true;
                        if (!string.IsNullOrEmpty(cel.VentanaTexto))
                        {
                            var cmt = cell.CreateComment();
                            cmt.AddText($"En ventana\n{cel.VentanaTexto}");
                        }
                        break;
                }
            }

            row++;
        }

        var ultimaCol = colInicioCred + cols.Count - 1;
        hoja.Range(hdrGrupo, 1, hdrCol, Math.Max(ultimaCol, headersFijos.Length)).Style.Border.OutsideBorder = XLBorderStyleValues.Medium;
        hoja.Range(hdrGrupo, 1, hdrCol, Math.Max(ultimaCol, headersFijos.Length)).Style.Border.InsideBorder = XLBorderStyleValues.Thin;

        hoja.SheetView.FreezeRows(hdrCol);
        hoja.SheetView.FreezeColumns(4);
        hoja.Columns(1, Math.Max(ultimaCol, headersFijos.Length)).AdjustToContents(1, Math.Min(row, 120));
        hoja.Column(4).Width = 28;

        var leyendaRow = row + 2;
        hoja.Cell(leyendaRow, 1).Value = "Leyenda:";
        hoja.Cell(leyendaRow, 1).Style.Font.Bold = true;
        EscribirLeyenda(hoja, leyendaRow, 2, "#A7F3D0", "Verde = control realizado (fecha de atención)");
        EscribirLeyenda(hoja, leyendaRow + 1, 2, "#FDE68A", "Amarillo = en ventana, aún no vencido");
        EscribirLeyenda(hoja, leyendaRow + 2, 2, "#FECACA", "Rojo = venció la ventana sin registro (fecha en que debió controlarse)");

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private static void MergeGrupo(IXLWorksheet hoja, int hdrGrupo, int inicio, int fin, string grupo)
    {
        if (fin < inicio) return;
        var r = hoja.Range(hdrGrupo, inicio, hdrGrupo, fin);
        r.Merge();
        r.Value = grupo;
        r.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        r.Style.Font.Bold = true;
        var (headerColor, _) = GrupoColores.GetValueOrDefault(grupo, ("#E2E8F0", "#F8FAFC"));
        r.Style.Fill.BackgroundColor = XLColor.FromHtml(headerColor);
    }

    private static void AplicarHeader(IXLCell cell, string colorHex)
    {
        cell.Style.Font.Bold = true;
        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        cell.Style.Fill.BackgroundColor = XLColor.FromHtml(colorHex);
        cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
    }

    private static void EscribirLeyenda(IXLWorksheet hoja, int row, int col, string color, string texto)
    {
        hoja.Cell(row, col).Style.Fill.BackgroundColor = XLColor.FromHtml(color);
        hoja.Cell(row, col + 1).Value = texto;
    }

    private static string FormatearRango(string fnacDesde, string fnacHasta, System.Globalization.CultureInfo cultura)
    {
        static string F(string iso, System.Globalization.CultureInfo c) =>
            DateTime.TryParse(iso, out var d) ? d.ToString("dd/MM/yyyy", c) : iso;
        return $"{F(fnacDesde, cultura)} – {F(fnacHasta, cultura)}";
    }
}
