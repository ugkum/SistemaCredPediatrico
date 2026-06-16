using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Respositories.Abstract;

namespace SistemaCredPediatrico.Services;

public class ReporteService : IReporteService
{
    private readonly DatabaseContext _context;

    public ReporteService(DatabaseContext context)
    {
        _context = context;
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public async Task<List<ControlIntegrado>> ListarControlesAsync(
        int? idIpress = null,
        int? idMicrored = null,
        int? idRed = null)
    {
        var query = _context.ControlIntegrados
            .Include(c => c.Paciente!)
                .ThenInclude(p => p.TipoDocumento)
            .Include(c => c.Paciente!)
                .ThenInclude(p => p.Ipress!)
                    .ThenInclude(i => i.Microred!)
                        .ThenInclude(m => m.Red)
            .Where(c => c.Realizado)
            .AsQueryable();

        if (idIpress.HasValue)
            query = query.Where(c => c.Paciente!.IdIpress == idIpress.Value);
        else if (idMicrored.HasValue)
            query = query.Where(c => c.Paciente!.Ipress != null && c.Paciente.Ipress.IdMicrored == idMicrored.Value);
        else if (idRed.HasValue)
            query = query.Where(c => c.Paciente!.Ipress != null && c.Paciente.Ipress.Microred != null && c.Paciente.Ipress.Microred.IdRed == idRed.Value);

        return await query
            .OrderBy(c => c.Paciente!.Apellidos)
            .ThenBy(c => c.Paciente!.Nombres)
            .ThenBy(c => c.FechaControl)
            .ToListAsync();
    }

    public async Task<ControlIntegrado?> ObtenerControlCompletoAsync(int idControl)
    {
        return await _context.ControlIntegrados
            .Include(c => c.Paciente!)
                .ThenInclude(p => p.TipoDocumento)
            .Include(c => c.Paciente!)
                .ThenInclude(p => p.Ipress!)
                    .ThenInclude(i => i.Microred!)
                        .ThenInclude(m => m.Red)
            .FirstOrDefaultAsync(c => c.IdControl == idControl);
    }

    public async Task<byte[]> GenerarExcelHistorialAsync(
        int? idIpress = null,
        int? idMicrored = null,
        int? idRed = null)
    {
        var controles = await ListarControlesAsync(idIpress, idMicrored, idRed);

        using var workbook = new XLWorkbook();

        var wsResumen = workbook.Worksheets.Add("Resumen Pacientes");
        var wsDetalle = workbook.Worksheets.Add("Historial Controles");

        var headersResumen = new[]
        {
            "ID", "Tipo Doc.", "N° Documento", "Historia Clínica", "Nombres", "Apellidos",
            "Fecha Nac.", "Sexo", "Prematuro", "IPRESS", "Microred", "Red", "Total Controles"
        };

        for (var i = 0; i < headersResumen.Length; i++)
            wsResumen.Cell(1, i + 1).Value = headersResumen[i];

        var headerRange = wsResumen.Range(1, 1, 1, headersResumen.Length);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#1e3a5f");
        headerRange.Style.Font.FontColor = XLColor.White;

        var pacientes = controles
            .GroupBy(c => c.IdPaciente)
            .Select(g => g.First().Paciente!)
            .OrderBy(p => p.Apellidos)
            .ThenBy(p => p.Nombres)
            .ToList();

        var fila = 2;
        foreach (var p in pacientes)
        {
            var total = controles.Count(c => c.IdPaciente == p.IdPaciente);
            wsResumen.Cell(fila, 1).Value = p.IdPaciente;
            wsResumen.Cell(fila, 2).Value = p.TipoDocumento?.AbrevTipoDoc ?? "";
            wsResumen.Cell(fila, 3).Value = p.Dni ?? "";
            wsResumen.Cell(fila, 4).Value = p.HistoriClinica ?? "";
            wsResumen.Cell(fila, 5).Value = p.Nombres ?? "";
            wsResumen.Cell(fila, 6).Value = p.Apellidos ?? "";
            wsResumen.Cell(fila, 7).Value = p.FechaNacimiento.ToString("dd/MM/yyyy");
            wsResumen.Cell(fila, 8).Value = p.Sexo == "M" ? "Masculino" : "Femenino";
            wsResumen.Cell(fila, 9).Value = p.Prematuro ? "Sí" : "No";
            wsResumen.Cell(fila, 10).Value = p.Ipress?.Nombre ?? "";
            wsResumen.Cell(fila, 11).Value = p.Ipress?.Microred?.Nombre ?? "";
            wsResumen.Cell(fila, 12).Value = p.Ipress?.Microred?.Red?.Nombre ?? "";
            wsResumen.Cell(fila, 13).Value = total;
            fila++;
        }
        wsResumen.Columns().AdjustToContents();

        var headersDetalle = new[]
        {
            "Paciente", "Tipo Doc.", "N° Documento", "HC", "Control N°", "Grupo Edad",
            "Fecha Control", "Edad (meses)", "Peso (kg)", "Talla (cm)", "PC (cm)", "PA (cm)",
            "IMC", "Dx Nutricional", "Dx Talla", "Hb", "Dx Anemia", "Severidad",
            "Suplemento", "Dosis", "Vitamina A", "Vacunas", "Vigilancia Desarrollo",
            "Tamizaje EDI", "Observaciones", "Recomendaciones", "IPRESS"
        };

        for (var i = 0; i < headersDetalle.Length; i++)
            wsDetalle.Cell(1, i + 1).Value = headersDetalle[i];

        var headerDetalle = wsDetalle.Range(1, 1, 1, headersDetalle.Length);
        headerDetalle.Style.Font.Bold = true;
        headerDetalle.Style.Fill.BackgroundColor = XLColor.FromHtml("#2563eb");
        headerDetalle.Style.Font.FontColor = XLColor.White;

        fila = 2;
        foreach (var c in controles)
        {
            var p = c.Paciente!;
            wsDetalle.Cell(fila, 1).Value = $"{p.Apellidos}, {p.Nombres}";
            wsDetalle.Cell(fila, 2).Value = p.TipoDocumento?.AbrevTipoDoc ?? "";
            wsDetalle.Cell(fila, 3).Value = p.Dni ?? "";
            wsDetalle.Cell(fila, 4).Value = p.HistoriClinica ?? "";
            wsDetalle.Cell(fila, 5).Value = c.NumeroControl;
            wsDetalle.Cell(fila, 6).Value = c.GrupoEdad;
            wsDetalle.Cell(fila, 7).Value = c.FechaControl.ToString("dd/MM/yyyy");
            wsDetalle.Cell(fila, 8).Value = c.EdadMeses;
            wsDetalle.Cell(fila, 9).Value = c.Peso;
            wsDetalle.Cell(fila, 10).Value = c.Talla;
            wsDetalle.Cell(fila, 11).Value = c.PerimetroCefalico;
            wsDetalle.Cell(fila, 12).Value = c.PerimetroAbdominal;
            wsDetalle.Cell(fila, 13).Value = c.IMC;
            wsDetalle.Cell(fila, 14).Value = c.DiagnosticoNutricional ?? "";
            wsDetalle.Cell(fila, 15).Value = c.DiagnosticoTalla ?? "";
            wsDetalle.Cell(fila, 16).Value = c.Hemoglobina;
            wsDetalle.Cell(fila, 17).Value = c.DiagnosticoAnemia ?? "";
            wsDetalle.Cell(fila, 18).Value = c.SeveridadAnemia ?? "";
            wsDetalle.Cell(fila, 19).Value = c.SuplementoEntregado
                ? CoquitoSuplementacionCatalog.EtiquetaPresentacionControl(
                    c.Observaciones, c.NumeroSuplemento, c.TipoSuplemento) ?? c.TipoSuplemento ?? ""
                : "";
            wsDetalle.Cell(fila, 20).Value = c.DosisSuplemento;
            wsDetalle.Cell(fila, 21).Value = c.VitaminaAEntregada
                ? CoquitoVitaminaCatalog.EtiquetaPresentacion(c.DosisVitaminaA, c.EdadMeses) ?? "Sí"
                : "No";
            wsDetalle.Cell(fila, 22).Value = c.VacunasCorresponden ?? "";
            wsDetalle.Cell(fila, 23).Value = c.ResultadoVigilanciaDesarrollo ?? "";
            wsDetalle.Cell(fila, 24).Value = c.ResultadoTamizajeEDI ?? "";
            wsDetalle.Cell(fila, 25).Value = c.Observaciones ?? "";
            wsDetalle.Cell(fila, 26).Value = c.Recomendaciones ?? "";
            wsDetalle.Cell(fila, 27).Value = p.Ipress?.Nombre ?? "";
            fila++;
        }
        wsDetalle.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public async Task<byte[]> GenerarPdfControlAsync(int idControl)
    {
        var control = await ObtenerControlCompletoAsync(idControl)
            ?? throw new InvalidOperationException("Control no encontrado.");

        var p = control.Paciente!;
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(x => x.FontSize(10));

                page.Header().Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text("SISTEMA CRED PEDIÁTRICO").Bold().FontSize(16).FontColor(Colors.Blue.Darken2);
                            c.Item().Text("Ficha de Control Integrado del Niño").FontSize(11).Italic();
                        });
                        row.ConstantItem(120).AlignRight().Column(c =>
                        {
                            c.Item().Text($"Impreso: {DateTime.Now:dd/MM/yyyy HH:mm}").FontSize(8);
                        });
                    });
                    col.Item().PaddingTop(8).LineHorizontal(2).LineColor(Colors.Blue.Medium);
                });

                page.Content().PaddingTop(15).Column(col =>
                {
                    col.Item().Background(Colors.Blue.Lighten4).Padding(10).Column(section =>
                    {
                        section.Item().Text("DATOS DEL PACIENTE").Bold().FontSize(12).FontColor(Colors.Blue.Darken2);
                        section.Item().PaddingTop(6).Table(table =>
                        {
                            table.ColumnsDefinition(c =>
                            {
                                c.RelativeColumn();
                                c.RelativeColumn();
                            });
                            AgregarFilaTabla(table, "Nombres y Apellidos", $"{p.Nombres} {p.Apellidos}");
                            AgregarFilaTabla(table, "Tipo Documento", p.TipoDocumento?.DescripcionTipoDocumento ?? "-");
                            AgregarFilaTabla(table, "N° Documento", p.Dni ?? "-");
                            AgregarFilaTabla(table, "Historia Clínica", p.HistoriClinica ?? "-");
                            AgregarFilaTabla(table, "Fecha Nacimiento", p.FechaNacimiento.ToString("dd/MM/yyyy"));
                            AgregarFilaTabla(table, "Sexo", p.Sexo == "M" ? "Masculino" : "Femenino");
                            AgregarFilaTabla(table, "IPRESS", p.Ipress?.Nombre ?? "-");
                            AgregarFilaTabla(table, "Microred / Red", $"{p.Ipress?.Microred?.Nombre ?? "-"} / {p.Ipress?.Microred?.Red?.Nombre ?? "-"}");
                        });
                    });

                    col.Item().PaddingTop(12).Background(Colors.Green.Lighten4).Padding(10).Column(section =>
                    {
                        section.Item().Text($"CONTROL N° {control.NumeroControl} — {control.GrupoEdad}").Bold().FontSize(12).FontColor(Colors.Green.Darken2);
                        section.Item().PaddingTop(6).Table(table =>
                        {
                            table.ColumnsDefinition(c =>
                            {
                                c.RelativeColumn();
                                c.RelativeColumn();
                            });
                            AgregarFilaTabla(table, "Fecha Control", control.FechaControl.ToString("dd/MM/yyyy"));
                            AgregarFilaTabla(table, "Edad", $"{control.EdadMeses} meses ({control.EdadDias} días)");
                            AgregarFilaTabla(table, "Peso", FormatearDecimal(control.Peso, " kg"));
                            AgregarFilaTabla(table, "Talla", FormatearDecimal(control.Talla, " cm"));
                            AgregarFilaTabla(table, "Perímetro Cefálico", FormatearDecimal(control.PerimetroCefalico, " cm"));
                            AgregarFilaTabla(table, "Perímetro Abdominal", FormatearDecimal(control.PerimetroAbdominal, " cm"));
                            AgregarFilaTabla(table, "IMC", FormatearDecimal(control.IMC, ""));
                            AgregarFilaTabla(table, "Diagnóstico Nutricional", control.DiagnosticoNutricional ?? "-");
                            AgregarFilaTabla(table, "Diagnóstico Talla", control.DiagnosticoTalla ?? "-");
                            AgregarFilaTabla(table, "Tendencia Crecimiento", control.TendenciaCrecimiento ?? "-");
                        });
                    });

                    col.Item().PaddingTop(12).Background(Colors.Orange.Lighten4).Padding(10).Column(section =>
                    {
                        section.Item().Text("HEMOGLOBINA Y SUPLEMENTACIÓN").Bold().FontSize(12).FontColor(Colors.Orange.Darken2);
                        section.Item().PaddingTop(6).Table(table =>
                        {
                            table.ColumnsDefinition(c =>
                            {
                                c.RelativeColumn();
                                c.RelativeColumn();
                            });
                            AgregarFilaTabla(table, "Hemoglobina", FormatearDecimal(control.Hemoglobina, " g/dL"));
                            AgregarFilaTabla(table, "Hb Ajustada", FormatearDecimal(control.HemoglobinaAjustada, " g/dL"));
                            AgregarFilaTabla(table, "Diagnóstico Anemia", control.DiagnosticoAnemia ?? "-");
                            AgregarFilaTabla(table, "Severidad", control.SeveridadAnemia ?? "-");
                            AgregarFilaTabla(table, "Suplemento", control.SuplementoEntregado
                                ? CoquitoSuplementacionCatalog.EtiquetaPresentacionControl(
                                    control.Observaciones, control.NumeroSuplemento, control.TipoSuplemento)
                                  ?? control.TipoSuplemento ?? "-"
                                : "-");
                            AgregarFilaTabla(table, "Dosis", FormatearDecimal(control.DosisSuplemento, " mg"));
                            AgregarFilaTabla(table, "Vitamina A", control.VitaminaAEntregada
                                ? CoquitoVitaminaCatalog.EtiquetaPresentacion(control.DosisVitaminaA, control.EdadMeses) ?? "Entregada"
                                : "No entregada");
                        });
                    });

                    col.Item().PaddingTop(12).Background(Colors.Grey.Lighten3).Padding(10).Column(section =>
                    {
                        section.Item().Text("DESARROLLO, VACUNAS Y SEGUIMIENTO").Bold().FontSize(12);
                        section.Item().PaddingTop(6).Table(table =>
                        {
                            table.ColumnsDefinition(c =>
                            {
                                c.RelativeColumn();
                                c.RelativeColumn();
                            });
                            AgregarFilaTabla(table, "Vacunas", control.VacunasCorresponden ?? "-");
                            AgregarFilaTabla(table, "Vacunas Verificadas", control.VacunasVerificadas ? "Sí" : "No");
                            AgregarFilaTabla(table, "Vigilancia Desarrollo", control.ResultadoVigilanciaDesarrollo ?? "-");
                            AgregarFilaTabla(table, "Tamizaje EDI", control.ResultadoTamizajeEDI ?? "-");
                            AgregarFilaTabla(table, "Requiere ATD", control.RequiereATD ? "Sí" : "No");
                            AgregarFilaTabla(table, "Próximo Control", control.FechaProximoControl?.ToString("dd/MM/yyyy") ?? "-");
                            AgregarFilaTabla(table, "Motivo Próximo", control.MotivoProximoControl ?? "-");
                            AgregarFilaTabla(table, "Registrado por", control.UsuarioRegistro ?? "-");
                        });
                    });

                    if (!string.IsNullOrWhiteSpace(control.Observaciones) || !string.IsNullOrWhiteSpace(control.Recomendaciones))
                    {
                        col.Item().PaddingTop(12).Column(section =>
                        {
                            if (!string.IsNullOrWhiteSpace(control.Observaciones))
                            {
                                section.Item().Text("Observaciones:").Bold();
                                section.Item().Text(control.Observaciones);
                            }
                            if (!string.IsNullOrWhiteSpace(control.Recomendaciones))
                            {
                                section.Item().PaddingTop(6).Text("Recomendaciones:").Bold();
                                section.Item().Text(control.Recomendaciones);
                            }
                        });
                    }
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("Página ");
                    text.CurrentPageNumber();
                    text.Span(" de ");
                    text.TotalPages();
                });
            });
        });

        return document.GeneratePdf();
    }

    private static void AgregarFilaTabla(TableDescriptor table, string etiqueta, string valor)
    {
        table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4)
            .Text(etiqueta).SemiBold();
        table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4)
            .Text(valor);
    }

    private static string FormatearDecimal(decimal? valor, string sufijo)
    {
        return valor.HasValue ? $"{valor.Value:0.##}{sufijo}" : "-";
    }
}
