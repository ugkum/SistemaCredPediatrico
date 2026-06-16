using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Respositories.Abstract;

public interface ICredCalidadDatosService
{
    Task<CalidadDatosContextoVm> ObtenerContextoAsync(HisAlcance alcance, int? filtroMicrored, int? filtroIpress);
    Task<CalidadAnalisisVm> AnalizarAsync(
        HisAlcance alcance, int anio, int mes, string? categoria, string? busqueda,
        int pagina, int tamano, int? filtroMicrored, int? filtroIpress);
    Task<CalidadResumenVm> ObtenerResumenAsync(HisAlcance alcance, int anio, int mes, int? filtroMicrored, int? filtroIpress);
    Task<CalidadObservacionesPaginaVm> ListarObservacionesAsync(
        HisAlcance alcance, int anio, int mes, string? categoria, string? busqueda,
        int pagina, int tamano, int? filtroMicrored, int? filtroIpress);

    Task<byte[]> GenerarExcelAsync(
        HisAlcance alcance, int anio, int mes, string? categoria, string? busqueda,
        int? filtroMicrored, int? filtroIpress);

    /// <summary>Observaciones COQUITO agrupadas por IdCita (usa caché del análisis mensual).</summary>
    Task<Dictionary<long, List<RegistroCoquitoObservacionVm>>> ObservacionesPorCitasAsync(
        int? idRed, int? idMicrored, int? idIpress, int anio, int mes, IEnumerable<long> idCitas);
}
