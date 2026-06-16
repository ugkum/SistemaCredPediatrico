using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.Domain.Fed;

namespace SistemaCredPediatrico.Services.Fed;

public class FedQuintilResumenVm
{
    public int TotalDistritos { get; set; }
    public int DistritosQ1Q2 { get; set; }
}

public class FedQuintilImportResultVm
{
    public int FilasLeidas { get; set; }
    public int DistritosGuardados { get; set; }
    public int DistritosQ1Q2 { get; set; }
}

public interface IFedQuintilCatalogoService
{
    Task<FedQuintilResumenVm> ObtenerResumenAsync();
    Task<bool> EsQuintilQ1Q2Async(string? ubigeo);
    Task<FedQuintilImportResultVm> ImportarExcelAsync(Stream excel, string? usuario);
}

public class FedQuintilCatalogoService : IFedQuintilCatalogoService
{
    private readonly DatabaseContext _context;
    private HashSet<string>? _cacheQ1Q2;

    public FedQuintilCatalogoService(DatabaseContext context) => _context = context;

    public async Task<FedQuintilResumenVm> ObtenerResumenAsync()
    {
        var rows = await _context.FedDistritosQuintil.AsNoTracking().ToListAsync();
        return new FedQuintilResumenVm
        {
            TotalDistritos = rows.Count,
            DistritosQ1Q2 = rows.Count(r => r.Quintil is 1 or 2)
        };
    }

    public async Task<bool> EsQuintilQ1Q2Async(string? ubigeo)
    {
        var key = NormalizarUbigeo(ubigeo);
        if (key == null) return false;

        _cacheQ1Q2 ??= (await _context.FedDistritosQuintil.AsNoTracking()
            .Where(d => d.Quintil == 1 || d.Quintil == 2)
            .Select(d => d.UbigeoDistrito)
            .ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return _cacheQ1Q2.Contains(key);
    }

    public async Task<FedQuintilImportResultVm> ImportarExcelAsync(Stream excel, string? usuario)
    {
        using var wb = new XLWorkbook(excel);
        var ws = wb.Worksheets.FirstOrDefault(w =>
            w.Name.Contains("Quintil", StringComparison.OrdinalIgnoreCase)
            || w.Name.Contains("Distrito", StringComparison.OrdinalIgnoreCase))
            ?? wb.Worksheet(1);

        var parsed = new List<FedDistritoQuintil>();
        var lastRow = ws.LastRowUsed()?.RowNumber() ?? 1;
        for (var r = 2; r <= lastRow; r++)
        {
            var ubigeo = NormalizarUbigeo(ws.Cell(r, 1).GetString());
            if (ubigeo == null) continue;

            var quintilRaw = ws.Cell(r, 2).GetString().Trim();
            if (!int.TryParse(quintilRaw, out var quintil) || quintil is < 1 or > 5)
            {
                var soloNum = new string(quintilRaw.Where(char.IsDigit).ToArray());
                if (!int.TryParse(soloNum, out quintil) || quintil is < 1 or > 5)
                    continue;
            }

            parsed.Add(new FedDistritoQuintil
            {
                UbigeoDistrito = ubigeo,
                Quintil = quintil,
                NombreDistrito = ws.Cell(r, 3).GetString().Trim(),
                FechaCarga = DateTime.UtcNow,
                UsuarioCarga = usuario
            });
        }

        if (parsed.Count == 0)
            throw new InvalidOperationException(
                "No se encontraron filas válidas. Use columnas: Ubigeo (6 dígitos) | Quintil (1-5) | Distrito.");

        _context.FedDistritosQuintil.RemoveRange(_context.FedDistritosQuintil);
        await _context.FedDistritosQuintil.AddRangeAsync(parsed);
        await _context.SaveChangesAsync();
        _cacheQ1Q2 = null;

        return new FedQuintilImportResultVm
        {
            FilasLeidas = lastRow - 1,
            DistritosGuardados = parsed.Count,
            DistritosQ1Q2 = parsed.Count(p => p.Quintil is 1 or 2)
        };
    }

    private static string? NormalizarUbigeo(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var digits = new string(raw.Where(char.IsDigit).ToArray());
        if (digits.Length < 6) return null;
        return digits[..6];
    }
}
