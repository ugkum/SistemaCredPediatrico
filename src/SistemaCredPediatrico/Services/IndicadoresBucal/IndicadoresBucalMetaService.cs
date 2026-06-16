using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Services.IndicadoresBucal;

public interface IIndicadoresBucalMetaService
{
    Task<IReadOnlyDictionary<string, int>> ObtenerMapaMetasAsync(int anio, int? idRed);
    Task<List<IndicadoresBucalMetaVm>> ListarAsync(int anio, int? idRed);
    Task<IndicadoresBucalMetaImportResultVm> ImportarExcelAsync(Stream excel, int anio, int? idRed, string? usuario);
    Task GuardarAsync(IndicadoresBucalMetaGuardarVm vm, int? idRed, string? usuario);
    Task<byte[]> GenerarPlantillaExcelAsync(int anio);
}

public class IndicadoresBucalMetaService : IIndicadoresBucalMetaService
{
    private readonly DatabaseContext _context;

    public IndicadoresBucalMetaService(DatabaseContext context) => _context = context;

    public async Task<IReadOnlyDictionary<string, int>> ObtenerMapaMetasAsync(int anio, int? idRed)
    {
        var rows = await CargarFilasAsync(anio, idRed);
        return rows.ToDictionary(
            r => $"{r.ClaveGrafico}|{r.ClaveCategoria}",
            r => r.ValorMeta,
            StringComparer.OrdinalIgnoreCase);
    }

    public async Task<List<IndicadoresBucalMetaVm>> ListarAsync(int anio, int? idRed)
    {
        var existentes = await CargarFilasAsync(anio, idRed);
        var map = existentes.ToDictionary(e => e.IdMeta, e => e, StringComparer.OrdinalIgnoreCase);

        return BucalMetaCatalogo.Todas.Select(def =>
        {
            if (map.TryGetValue(def.IdMeta, out var row))
            {
                return new IndicadoresBucalMetaVm
                {
                    Id = row.Id,
                    Anio = row.Anio,
                    IdIndicador = row.IdIndicador,
                    IdMeta = row.IdMeta,
                    ClaveGrafico = row.ClaveGrafico,
                    ClaveCategoria = row.ClaveCategoria,
                    Descripcion = row.Descripcion,
                    ValorMeta = row.ValorMeta,
                    IndicadorTitulo = TituloIndicador(def.IdIndicador)
                };
            }

            return new IndicadoresBucalMetaVm
            {
                Anio = anio,
                IdIndicador = def.IdIndicador,
                IdMeta = def.IdMeta,
                ClaveGrafico = def.ClaveGrafico,
                ClaveCategoria = def.ClaveCategoria,
                Descripcion = def.DescripcionDefault,
                ValorMeta = 0,
                IndicadorTitulo = TituloIndicador(def.IdIndicador)
            };
        }).ToList();
    }

    public async Task<IndicadoresBucalMetaImportResultVm> ImportarExcelAsync(
        Stream excel, int anio, int? idRed, string? usuario)
    {
        using var wb = new XLWorkbook(excel);
        var ws = wb.Worksheet("Metas")
            ?? wb.Worksheets.FirstOrDefault(w => w.Name.Contains("Meta", StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException("No se encontró la pestaña «Metas» en el archivo Excel.");

        var parsed = ParsearHojaMetas(ws);
        var existentes = await _context.IndicadorBucalMetas
            .Where(m => m.Anio == anio && (idRed == null ? m.IdRed == null : m.IdRed == idRed))
            .ToListAsync();
        var idx = existentes.ToDictionary(e => e.IdMeta, e => e, StringComparer.OrdinalIgnoreCase);

        var result = new IndicadoresBucalMetaImportResultVm { Anio = anio };
        foreach (var item in parsed)
        {
            var def = BucalMetaCatalogo.Buscar(item.IdIndicador, item.IdMeta);
            if (def is null)
            {
                result.Omitidas++;
                result.Advertencias.Add($"Fila omitida: {item.IdIndicador}/{item.IdMeta} no reconocido.");
                continue;
            }

            if (idx.TryGetValue(def.Value.IdMeta, out var row))
            {
                row.ValorMeta = item.ValorMeta;
                row.Descripcion = string.IsNullOrWhiteSpace(item.Descripcion) ? def.Value.DescripcionDefault : item.Descripcion.Trim();
                row.FechaActualizacion = DateTime.Now;
                row.UsuarioActualizacion = usuario;
                result.Actualizadas++;
            }
            else
            {
                _context.IndicadorBucalMetas.Add(new IndicadorBucalMeta
                {
                    Anio = anio,
                    IdRed = idRed,
                    IdIndicador = def.Value.IdIndicador,
                    IdMeta = def.Value.IdMeta,
                    ClaveGrafico = def.Value.ClaveGrafico,
                    ClaveCategoria = def.Value.ClaveCategoria,
                    Descripcion = string.IsNullOrWhiteSpace(item.Descripcion) ? def.Value.DescripcionDefault : item.Descripcion.Trim(),
                    ValorMeta = item.ValorMeta,
                    FechaActualizacion = DateTime.Now,
                    UsuarioActualizacion = usuario
                });
                result.Insertadas++;
            }
        }

        await _context.SaveChangesAsync();
        return result;
    }

    public async Task GuardarAsync(IndicadoresBucalMetaGuardarVm vm, int? idRed, string? usuario)
    {
        var existentes = await _context.IndicadorBucalMetas
            .Where(m => m.Anio == vm.Anio && (idRed == null ? m.IdRed == null : m.IdRed == idRed))
            .ToListAsync();
        var idx = existentes.ToDictionary(e => e.IdMeta, e => e, StringComparer.OrdinalIgnoreCase);

        foreach (var item in vm.Items)
        {
            if (!BucalMetaCatalogo.TryPorIdMeta(item.IdMeta, out var def)) continue;
            if (item.ValorMeta < 0) continue;

            if (idx.TryGetValue(def.IdMeta, out var row))
            {
                row.ValorMeta = item.ValorMeta;
                row.FechaActualizacion = DateTime.Now;
                row.UsuarioActualizacion = usuario;
            }
            else if (item.ValorMeta > 0)
            {
                _context.IndicadorBucalMetas.Add(new IndicadorBucalMeta
                {
                    Anio = vm.Anio,
                    IdRed = idRed,
                    IdIndicador = def.IdIndicador,
                    IdMeta = def.IdMeta,
                    ClaveGrafico = def.ClaveGrafico,
                    ClaveCategoria = def.ClaveCategoria,
                    Descripcion = def.DescripcionDefault,
                    ValorMeta = item.ValorMeta,
                    FechaActualizacion = DateTime.Now,
                    UsuarioActualizacion = usuario
                });
            }
        }

        await _context.SaveChangesAsync();
    }

    public Task<byte[]> GenerarPlantillaExcelAsync(int anio)
    {
        using var wb = new XLWorkbook();
        var wsInd = wb.Worksheets.Add("Indicadores");
        wsInd.Cell(2, 1).Value = "ID_PK";
        wsInd.Cell(2, 2).Value = "INDICADORES";
        var r = 3;
        foreach (var g in BucalMetaCatalogo.Todas.GroupBy(m => m.IdIndicador))
        {
            wsInd.Cell(r, 1).Value = g.Key;
            wsInd.Cell(r, 2).Value = TituloIndicador(g.Key);
            r++;
        }

        var ws = wb.Worksheets.Add("Metas");
        ws.Cell(1, 1).Value = $"Metas odontología — año {anio}";
        r = 2;
        foreach (var g in BucalMetaCatalogo.Todas.GroupBy(m => m.IdIndicador))
        {
            ws.Cell(r, 1).Value = TituloIndicador(g.Key);
            r++;
            ws.Cell(r, 1).Value = "ID_PK";
            ws.Cell(r, 2).Value = "ID_MK";
            ws.Cell(r, 3).Value = "DESCRIPCION";
            ws.Cell(r, 4).Value = "META";
            r++;
            foreach (var def in g)
            {
                ws.Cell(r, 1).Value = def.IdIndicador;
                ws.Cell(r, 2).Value = def.IdMeta;
                ws.Cell(r, 3).Value = def.DescripcionDefault;
                ws.Cell(r, 4).Value = 0;
                r++;
            }
            r++;
        }

        ws.Columns().AdjustToContents();
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return Task.FromResult(ms.ToArray());
    }

    private async Task<List<IndicadorBucalMeta>> CargarFilasAsync(int anio, int? idRed) =>
        await _context.IndicadorBucalMetas.AsNoTracking()
            .Where(m => m.Anio == anio && (idRed == null ? m.IdRed == null : m.IdRed == idRed))
            .ToListAsync();

    private static List<MetaExcelRow> ParsearHojaMetas(IXLWorksheet ws)
    {
        var rows = new List<MetaExcelRow>();
        var last = ws.LastRowUsed()?.RowNumber() ?? 0;
        for (var i = 1; i <= last; i++)
        {
            var a = CeldaTexto(ws, i, 1);
            var b = CeldaTexto(ws, i, 2);
            var c = CeldaTexto(ws, i, 3);
            var d = ws.Cell(i, 4).GetValue<double?>();

            if (string.IsNullOrWhiteSpace(a) || a.Equals("ID_PK", StringComparison.OrdinalIgnoreCase))
                continue;
            if (!a.StartsWith("ODO-", StringComparison.OrdinalIgnoreCase))
                continue;
            if (string.IsNullOrWhiteSpace(b) || !b.Contains('-'))
                continue;
            if (d is null or < 0)
                continue;

            rows.Add(new MetaExcelRow(a.Trim().ToUpperInvariant(), b.Trim().ToUpperInvariant(), c?.Trim() ?? "", (int)d.Value));
        }
        return rows;
    }

    private static string? CeldaTexto(IXLWorksheet ws, int row, int col)
    {
        var v = ws.Cell(row, col).GetString();
        return string.IsNullOrWhiteSpace(v) ? null : v.Trim();
    }

    private static string TituloIndicador(string id) => id switch
    {
        "ODO-001" => "Niños <11 años — paquete preventivo estomatológico",
        "ODO-002" => "Niños 3–11 años — alta básica odontológica",
        "ODO-003" => "Adolescentes — paquete preventivo estomatológico",
        "ODO-004" => "Procedimientos recuperativos",
        "ODO-005" => "Procedimientos recuperativos menores de 11 años",
        "ODO-006" => "Gestantes con atención odontológica",
        _ => id
    };

    private readonly record struct MetaExcelRow(string IdIndicador, string IdMeta, string Descripcion, int ValorMeta);
}
