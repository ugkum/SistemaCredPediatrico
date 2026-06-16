using SistemaCredPediatrico.Models.Domain;

namespace SistemaCredPediatrico.Respositories.Abstract;

public interface IReporteService
{
    Task<List<ControlIntegrado>> ListarControlesAsync(
        int? idIpress = null,
        int? idMicrored = null,
        int? idRed = null);

    Task<ControlIntegrado?> ObtenerControlCompletoAsync(int idControl);

    Task<byte[]> GenerarExcelHistorialAsync(
        int? idIpress = null,
        int? idMicrored = null,
        int? idRed = null);

    Task<byte[]> GenerarPdfControlAsync(int idControl);
}
