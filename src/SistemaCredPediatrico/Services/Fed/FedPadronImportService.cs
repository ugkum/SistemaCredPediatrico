using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.Domain.Fed;
using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Services.Fed;

public interface IFedPadronImportService
{
    Task<FedPadronResumenVm> ImportarAsync(Stream excel, string archivoNombre, string? usuario);
    Task<List<FedPadronResumenVm>> ListarImportacionesAsync();
    Task<FedPadronImportacion?> ObtenerActivoAsync();
    Task ActivarImportacionAsync(int idImportacion);
}

public class FedPadronImportService : IFedPadronImportService
{
    private readonly DatabaseContext _context;

    public FedPadronImportService(DatabaseContext context) => _context = context;

    public async Task<FedPadronResumenVm> ImportarAsync(Stream excel, string archivoNombre, string? usuario)
    {
        using var wb = new ClosedXML.Excel.XLWorkbook(excel);
        var ws = wb.Worksheet(FedPadronParser.HojaPadron)
            ?? wb.Worksheets.First(w => w.Name.Contains("Padron", StringComparison.OrdinalIgnoreCase));

        var imp = new FedPadronImportacion
        {
            FechaCarga = DateTime.Now,
            Usuario = usuario,
            ArchivoNombre = archivoNombre,
            Activo = true
        };
        _context.FedPadronImportaciones.Add(imp);
        await _context.SaveChangesAsync();

        var previos = await _context.FedPadronImportaciones
            .Where(p => p.IdImportacion != imp.IdImportacion && p.Activo)
            .ToListAsync();
        foreach (var p in previos) p.Activo = false;

        var ninos = new List<FedPadronNino>();
        var lastRow = ws.LastRowUsed()?.RowNumber() ?? FedPadronParser.FilaDatosInicio;
        string? depto = null;

        for (var r = FedPadronParser.FilaDatosInicio; r <= lastRow; r++)
        {
            var row = ws.Row(r);
            if (string.IsNullOrWhiteSpace(FedPadronParser.Celda(row, 11))) continue;

            var n = FedPadronParser.MapearFila(row, imp.IdImportacion);
            if (n == null) continue;

            depto ??= n.Departamento;
            ninos.Add(n);
        }

        if (ninos.Count > 0)
        {
            foreach (var lote in ninos.Chunk(500))
                _context.FedPadronNinos.AddRange(lote);
        }

        imp.TotalFilas = ninos.Count;
        imp.FilasDenominador = ninos.Count(n => n.EsDenominadorFed);
        imp.Departamento = depto;
        await _context.SaveChangesAsync();

        return MapResumen(imp);
    }

    public async Task<List<FedPadronResumenVm>> ListarImportacionesAsync() =>
        await _context.FedPadronImportaciones.AsNoTracking()
            .OrderByDescending(p => p.FechaCarga)
            .Select(p => new FedPadronResumenVm
            {
                IdImportacion = p.IdImportacion,
                FechaCarga = p.FechaCarga,
                ArchivoNombre = p.ArchivoNombre,
                TotalFilas = p.TotalFilas,
                FilasDenominador = p.FilasDenominador,
                Activo = p.Activo
            })
            .ToListAsync();

    public async Task<FedPadronImportacion?> ObtenerActivoAsync() =>
        await _context.FedPadronImportaciones.AsNoTracking()
            .Where(p => p.Activo)
            .OrderByDescending(p => p.FechaCarga)
            .FirstOrDefaultAsync();

    public async Task ActivarImportacionAsync(int idImportacion)
    {
        var todos = await _context.FedPadronImportaciones.ToListAsync();
        foreach (var p in todos)
            p.Activo = p.IdImportacion == idImportacion;
        await _context.SaveChangesAsync();
    }

    private static FedPadronResumenVm MapResumen(FedPadronImportacion p) => new()
    {
        IdImportacion = p.IdImportacion,
        FechaCarga = p.FechaCarga,
        ArchivoNombre = p.ArchivoNombre,
        TotalFilas = p.TotalFilas,
        FilasDenominador = p.FilasDenominador,
        Activo = p.Activo
    };
}
