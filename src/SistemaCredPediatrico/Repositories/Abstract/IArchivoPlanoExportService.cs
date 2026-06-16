using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Respositories.Abstract;

public interface IArchivoPlanoExportService
{
    Task<ArchivoPlanoContextoVm> ObtenerContextoAsync(HisAlcance alcance, int? filtroMicrored, int? filtroIpress);

    Task<ArchivoPlanoConteoVm> ContarAsync(
        HisAlcance alcance, DateTime fechaInicio, DateTime fechaFin,
        int? filtroMicrored, int? filtroIpress, string? busqueda);

    Task<byte[]> ExportarTxtAsync(
        HisAlcance alcance, DateTime fechaInicio, DateTime fechaFin,
        int? filtroMicrored, int? filtroIpress, string? busqueda);

    Task<byte[]> ExportarExcelAsync(
        HisAlcance alcance, DateTime fechaInicio, DateTime fechaFin,
        int? filtroMicrored, int? filtroIpress, string? busqueda);
}
