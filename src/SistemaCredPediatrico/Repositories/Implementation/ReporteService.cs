using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.Reportes;
using SistemaCredPediatrico.Respositories.Abstract;

namespace SistemaCredPediatrico.Services;

public class ReporteService : IReporteService
{
    private readonly DatabaseContext _context;

    public ReporteService(DatabaseContext context) => _context = context;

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
        var dto = new ControlIntegradoPdfDto
        {
            NumeroControl = control.NumeroControl,
            GrupoEdad = control.GrupoEdad,
            FechaControl = control.FechaControl,
            EdadMeses = control.EdadMeses,
            EdadDias = control.EdadDias,
            Peso = control.Peso,
            Talla = control.Talla,
            PerimetroCefalico = control.PerimetroCefalico,
            PerimetroAbdominal = control.PerimetroAbdominal,
            IMC = control.IMC,
            DiagnosticoNutricional = control.DiagnosticoNutricional,
            DiagnosticoTalla = control.DiagnosticoTalla,
            TendenciaCrecimiento = control.TendenciaCrecimiento,
            Hemoglobina = control.Hemoglobina,
            HemoglobinaAjustada = control.HemoglobinaAjustada,
            DiagnosticoAnemia = control.DiagnosticoAnemia,
            SeveridadAnemia = control.SeveridadAnemia,
            SuplementoEntregado = control.SuplementoEntregado,
            TipoSuplemento = control.TipoSuplemento,
            DosisSuplemento = control.DosisSuplemento,
            NumeroSuplemento = control.NumeroSuplemento,
            Observaciones = control.Observaciones,
            VitaminaAEntregada = control.VitaminaAEntregada,
            DosisVitaminaA = control.DosisVitaminaA,
            VacunasCorresponden = control.VacunasCorresponden,
            VacunasVerificadas = control.VacunasVerificadas,
            ResultadoVigilanciaDesarrollo = control.ResultadoVigilanciaDesarrollo,
            ResultadoTamizajeEDI = control.ResultadoTamizajeEDI,
            RequiereATD = control.RequiereATD,
            FechaProximoControl = control.FechaProximoControl,
            MotivoProximoControl = control.MotivoProximoControl,
            UsuarioRegistro = control.UsuarioRegistro,
            Recomendaciones = control.Recomendaciones,
            EtiquetaSuplemento = control.SuplementoEntregado
                ? CoquitoSuplementacionCatalog.EtiquetaPresentacionControl(
                    control.Observaciones, control.NumeroSuplemento, control.TipoSuplemento)
                : null,
            EtiquetaVitaminaA = control.VitaminaAEntregada
                ? CoquitoVitaminaCatalog.EtiquetaPresentacion(control.DosisVitaminaA, control.EdadMeses)
                : null,
            Nombres = p.Nombres ?? "",
            Apellidos = p.Apellidos ?? "",
            TipoDocumento = p.TipoDocumento?.DescripcionTipoDocumento,
            Dni = p.Dni,
            HistoriaClinica = p.HistoriClinica,
            FechaNacimiento = p.FechaNacimiento,
            Sexo = p.Sexo,
            Ipress = p.Ipress?.Nombre,
            Microred = p.Ipress?.Microred?.Nombre,
            Red = p.Ipress?.Microred?.Red?.Nombre
        };

        return ReportePdfPluginLoader.Generar(dto);
    }
}
