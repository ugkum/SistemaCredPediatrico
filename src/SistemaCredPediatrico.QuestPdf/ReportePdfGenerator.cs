using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SistemaCredPediatrico.Models.Reportes;

namespace SistemaCredPediatrico.QuestPdf;

public static class ReportePdfGenerator
{
    private static int _licencia;

    public static byte[] Generar(ControlIntegradoPdfDto dto)
    {
        if (Interlocked.Exchange(ref _licencia, 1) == 0)
            QuestPDF.Settings.License = LicenseType.Community;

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
                            AgregarFilaTabla(table, "Nombres y Apellidos", $"{dto.Nombres} {dto.Apellidos}");
                            AgregarFilaTabla(table, "Tipo Documento", dto.TipoDocumento ?? "-");
                            AgregarFilaTabla(table, "N° Documento", dto.Dni ?? "-");
                            AgregarFilaTabla(table, "Historia Clínica", dto.HistoriaClinica ?? "-");
                            AgregarFilaTabla(table, "Fecha Nacimiento", dto.FechaNacimiento.ToString("dd/MM/yyyy"));
                            AgregarFilaTabla(table, "Sexo", dto.Sexo == "M" ? "Masculino" : "Femenino");
                            AgregarFilaTabla(table, "IPRESS", dto.Ipress ?? "-");
                            AgregarFilaTabla(table, "Microred / Red", $"{dto.Microred ?? "-"} / {dto.Red ?? "-"}");
                        });
                    });

                    col.Item().PaddingTop(12).Background(Colors.Green.Lighten4).Padding(10).Column(section =>
                    {
                        section.Item().Text($"CONTROL N° {dto.NumeroControl} — {dto.GrupoEdad}").Bold().FontSize(12).FontColor(Colors.Green.Darken2);
                        section.Item().PaddingTop(6).Table(table =>
                        {
                            table.ColumnsDefinition(c =>
                            {
                                c.RelativeColumn();
                                c.RelativeColumn();
                            });
                            AgregarFilaTabla(table, "Fecha Control", dto.FechaControl.ToString("dd/MM/yyyy"));
                            AgregarFilaTabla(table, "Edad", $"{dto.EdadMeses} meses ({dto.EdadDias} días)");
                            AgregarFilaTabla(table, "Peso", FormatearDecimal(dto.Peso, " kg"));
                            AgregarFilaTabla(table, "Talla", FormatearDecimal(dto.Talla, " cm"));
                            AgregarFilaTabla(table, "Perímetro Cefálico", FormatearDecimal(dto.PerimetroCefalico, " cm"));
                            AgregarFilaTabla(table, "Perímetro Abdominal", FormatearDecimal(dto.PerimetroAbdominal, " cm"));
                            AgregarFilaTabla(table, "IMC", FormatearDecimal(dto.IMC, ""));
                            AgregarFilaTabla(table, "Diagnóstico Nutricional", dto.DiagnosticoNutricional ?? "-");
                            AgregarFilaTabla(table, "Diagnóstico Talla", dto.DiagnosticoTalla ?? "-");
                            AgregarFilaTabla(table, "Tendencia Crecimiento", dto.TendenciaCrecimiento ?? "-");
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
                            AgregarFilaTabla(table, "Hemoglobina", FormatearDecimal(dto.Hemoglobina, " g/dL"));
                            AgregarFilaTabla(table, "Hb Ajustada", FormatearDecimal(dto.HemoglobinaAjustada, " g/dL"));
                            AgregarFilaTabla(table, "Diagnóstico Anemia", dto.DiagnosticoAnemia ?? "-");
                            AgregarFilaTabla(table, "Severidad", dto.SeveridadAnemia ?? "-");
                            AgregarFilaTabla(table, "Suplemento", dto.SuplementoEntregado ? dto.EtiquetaSuplemento ?? dto.TipoSuplemento ?? "-" : "-");
                            AgregarFilaTabla(table, "Dosis", FormatearDecimal(dto.DosisSuplemento, " mg"));
                            AgregarFilaTabla(table, "Vitamina A", dto.VitaminaAEntregada ? dto.EtiquetaVitaminaA ?? "Entregada" : "No entregada");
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
                            AgregarFilaTabla(table, "Vacunas", dto.VacunasCorresponden ?? "-");
                            AgregarFilaTabla(table, "Vacunas Verificadas", dto.VacunasVerificadas ? "Sí" : "No");
                            AgregarFilaTabla(table, "Vigilancia Desarrollo", dto.ResultadoVigilanciaDesarrollo ?? "-");
                            AgregarFilaTabla(table, "Tamizaje EDI", dto.ResultadoTamizajeEDI ?? "-");
                            AgregarFilaTabla(table, "Requiere ATD", dto.RequiereATD ? "Sí" : "No");
                            AgregarFilaTabla(table, "Próximo Control", dto.FechaProximoControl?.ToString("dd/MM/yyyy") ?? "-");
                            AgregarFilaTabla(table, "Motivo Próximo", dto.MotivoProximoControl ?? "-");
                            AgregarFilaTabla(table, "Registrado por", dto.UsuarioRegistro ?? "-");
                        });
                    });

                    if (!string.IsNullOrWhiteSpace(dto.Observaciones) || !string.IsNullOrWhiteSpace(dto.Recomendaciones))
                    {
                        col.Item().PaddingTop(12).Column(section =>
                        {
                            if (!string.IsNullOrWhiteSpace(dto.Observaciones))
                            {
                                section.Item().Text("Observaciones:").Bold();
                                section.Item().Text(dto.Observaciones);
                            }
                            if (!string.IsNullOrWhiteSpace(dto.Recomendaciones))
                            {
                                section.Item().PaddingTop(6).Text("Recomendaciones:").Bold();
                                section.Item().Text(dto.Recomendaciones);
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

    private static string FormatearDecimal(decimal? valor, string sufijo) =>
        valor.HasValue ? $"{valor.Value:0.##}{sufijo}" : "-";
}
