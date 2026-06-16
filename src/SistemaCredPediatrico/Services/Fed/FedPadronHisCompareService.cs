using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.Domain.Fed;
using SistemaCredPediatrico.Models.Domain.His;
using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Services.Fed;

public interface IFedPadronHisCompareService
{
    Task<FedPadronHisComparePaginaVm> CompararAsync(
        HisAlcance alcance, int? idPadron, int? filtroMicrored, int? filtroIpress,
        string? estado, int pagina, int tamano);
    Task<byte[]> GenerarExcelAsync(
        HisAlcance alcance, int? idPadron, int? filtroMicrored, int? filtroIpress, string? estado);
}

public class FedPadronHisCompareService : IFedPadronHisCompareService
{
    private readonly DatabaseContext _context;
    private readonly IFedPadronImportService _padronService;

    public FedPadronHisCompareService(DatabaseContext context, IFedPadronImportService padronService)
    {
        _context = context;
        _padronService = padronService;
    }

    public Task<FedPadronHisComparePaginaVm> CompararAsync(
        HisAlcance alcance, int? idPadron, int? filtroMicrored, int? filtroIpress,
        string? estado, int pagina, int tamano) =>
        CompararInternoAsync(alcance, idPadron, filtroMicrored, filtroIpress, estado, pagina, tamano);

    public async Task<byte[]> GenerarExcelAsync(
        HisAlcance alcance, int? idPadron, int? filtroMicrored, int? filtroIpress, string? estado)
    {
        var data = await CompararInternoAsync(
            alcance, idPadron, filtroMicrored, filtroIpress, estado, 1, int.MaxValue, sinPaginacion: true);

        using var wb = new XLWorkbook();
        var hoja = wb.Worksheets.Add("Conciliacion");
        hoja.Cell(1, 1).Value = "Conciliación padrón nominal vs HIS (por nombre y F.nacimiento)";
        hoja.Cell(2, 1).Value = $"Coincidencias: {data.Coincidencias}  Actualizar DNI: {data.ActualizarDni}  Sin coincidencia: {data.SinCoincidencia}";

        var headers = new[]
        {
            "Microred", "IPRESS", "Padrón doc", "Padrón nombre", "F. nac. padrón",
            "HIS doc", "HIS nombre", "Id paciente HIS", "Estado", "Recomendación"
        };
        const int hdrRow = 4;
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
            hoja.Cell(row, 3).Value = $"{f.PadronTipoDoc} {f.PadronNumDoc}".Trim();
            hoja.Cell(row, 4).Value = f.PadronNombre;
            hoja.Cell(row, 5).Value = f.PadronFechaNac ?? "";
            hoja.Cell(row, 6).Value = f.HisNumDoc ?? "";
            hoja.Cell(row, 7).Value = f.HisNombre ?? "";
            hoja.Cell(row, 8).Value = f.HisIdPaciente?.ToString() ?? "";
            hoja.Cell(row, 9).Value = f.Estado;
            hoja.Cell(row, 10).Value = f.Recomendacion;
            row++;
        }

        hoja.Columns().AdjustToContents(1, Math.Min(row, 200));
        hoja.SheetView.FreezeRows(hdrRow);

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private async Task<FedPadronHisComparePaginaVm> CompararInternoAsync(
        HisAlcance alcance, int? idPadron, int? filtroMicrored, int? filtroIpress,
        string? estado, int pagina, int tamano, bool sinPaginacion = false)
    {
        pagina = Math.Max(1, pagina);
        tamano = sinPaginacion ? int.MaxValue : Math.Clamp(tamano, 10, 200);

        var padronImp = idPadron.HasValue
            ? await _context.FedPadronImportaciones.AsNoTracking().FirstOrDefaultAsync(p => p.IdImportacion == idPadron)
            : await _padronService.ObtenerActivoAsync();

        if (padronImp == null)
            return new FedPadronHisComparePaginaVm { Pagina = pagina, Tamano = tamano };

        var (idRed, idMicrored, idIpress) = FedOrgHelper.ResolverFiltros(alcance, filtroMicrored, filtroIpress);
        var filtrarOrg = FedOrgHelper.TieneAlcanceRestrictivo(idRed, idMicrored, idIpress);
        var codigosPermitidos = await FedOrgHelper.ObtenerCodigosRenipressAlcanceAsync(_context, idRed, idMicrored, idIpress);
        var mapaOrg = await FedOrgHelper.CargarMapaRenipressAsync(_context);

        var padronRows = await _context.FedPadronNinos.AsNoTracking()
            .Where(n => n.IdImportacion == padronImp.IdImportacion && n.EsDenominadorFed && n.FechaNacimiento != null)
            .ToListAsync();

        if (filtrarOrg)
            padronRows = padronRows.Where(n => FedOrgHelper.PasaFiltroOrg(n, codigosPermitidos, true)).ToList();

        var hisIndex = await CargarIndiceHisPorIdentidadAsync();
        var filas = new List<FedPadronHisCompareFilaVm>();

        foreach (var n in padronRows)
        {
            var clave = FedIdentityHelper.ClavePadron(n);
            if (string.IsNullOrEmpty(clave)) continue;

            var (microred, ipress) = FedOrgHelper.ResolverOrgPadron(n, mapaOrg);
            var fila = new FedPadronHisCompareFilaVm
            {
                Microred = microred,
                Establecimiento = ipress ?? n.NombreEess,
                PadronTipoDoc = n.TipoDocumentoResuelto == 1 ? "DNI" : "CNV",
                PadronNumDoc = n.NumeroDocumento,
                PadronNombre = FedIdentityHelper.NombrePadron(n),
                PadronFechaNac = n.FechaNacimiento?.ToString("yyyy-MM-dd")
            };

            if (hisIndex.TryGetValue(clave, out var his))
            {
                fila.CoincidenciaNominal = true;
                fila.HisIdPaciente = his.IdPacienteHis;
                fila.HisNumDoc = FedIdentityHelper.DocumentoVacio(his.NumeroDocumento) ? null : his.NumeroDocumento.Trim();
                fila.HisTipoDoc = his.IdTipoDocumento;
                fila.HisNombre = FedIdentityHelper.NombreHis(his);

                var padronDni = FedIdentityHelper.PadronTieneDni(n);
                var hisDni = FedIdentityHelper.HisTieneDni(his);
                var docsIguales = padronDni && hisDni
                    && string.Equals(n.NumeroDocumento?.Trim(), his.NumeroDocumento.Trim(), StringComparison.OrdinalIgnoreCase);

                fila.DocumentoCoincide = docsIguales || (!padronDni && !hisDni);

                if (padronDni && !hisDni)
                {
                    fila.Estado = "ACTUALIZAR_DNI";
                    fila.Recomendacion = $"Actualizar HIS: el niño tiene DNI en padrón ({n.NumeroDocumento})";
                }
                else if (padronDni && hisDni && !docsIguales)
                {
                    fila.Estado = "DOC_DIFIERE";
                    fila.Recomendacion = $"Documentos difieren — padrón: {n.NumeroDocumento}, HIS: {his.NumeroDocumento}";
                }
                else if (padronDni && hisDni && docsIguales)
                {
                    fila.Estado = "COINCIDE";
                    fila.Recomendacion = "Coincidencia nominal y documento DNI";
                }
                else if (!padronDni)
                {
                    fila.Estado = "COINCIDE_CNV";
                    fila.Recomendacion = hisDni
                        ? "Coincidencia nominal; padrón con CNV, HIS tiene DNI"
                        : "Coincidencia nominal (CNV / sin DNI en ambos)";
                }
                else
                {
                    fila.Estado = "COINCIDE";
                    fila.Recomendacion = "Coincidencia nominal";
                }
            }
            else
            {
                fila.CoincidenciaNominal = false;
                fila.Estado = "SIN_COINCIDENCIA";
                fila.Recomendacion = "Sin coincidencia en HIS por apellidos, nombres y F.nacimiento";
            }

            filas.Add(fila);
        }

        if (!string.IsNullOrWhiteSpace(estado))
        {
            var est = estado.Trim().ToUpperInvariant();
            filas = filas.Where(f => f.Estado.Equals(est, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        var resultado = new FedPadronHisComparePaginaVm
        {
            Total = filas.Count,
            Pagina = pagina,
            Tamano = sinPaginacion ? filas.Count : tamano,
            Coincidencias = filas.Count(f => f.CoincidenciaNominal),
            ActualizarDni = filas.Count(f => f.Estado == "ACTUALIZAR_DNI"),
            SinCoincidencia = filas.Count(f => f.Estado == "SIN_COINCIDENCIA"),
            Items = filas
                .OrderBy(f => f.Estado == "ACTUALIZAR_DNI" ? 0 : f.Estado == "SIN_COINCIDENCIA" ? 1 : 2)
                .ThenBy(f => f.Microred)
                .ThenBy(f => f.PadronNombre)
                .Skip((pagina - 1) * tamano)
                .Take(tamano)
                .ToList()
        };

        return resultado;
    }

    private async Task<Dictionary<string, HisPacienteStaging>> CargarIndiceHisPorIdentidadAsync()
    {
        var rows = await _context.HisPacientesStaging.AsNoTracking().ToListAsync();
        var latest = rows
            .GroupBy(p => p.IdPacienteHis)
            .Select(g => g.OrderByDescending(p => p.IdImportacion).First())
            .ToList();

        var index = new Dictionary<string, HisPacienteStaging>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in latest)
        {
            var clave = FedIdentityHelper.ClaveHis(p);
            if (string.IsNullOrEmpty(clave)) continue;
            index.TryAdd(clave, p);
        }
        return index;
    }
}
