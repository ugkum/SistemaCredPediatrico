using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Respositories.Abstract;

public interface IControlCredSeguimientoService
{
    ControlCredSeguimientoContextoVm ObtenerContexto(HisAlcance alcance, string? rol);
    Task<ControlCredSeguimientoPaginaVm> ListarAsync(
        HisAlcance alcance,
        string? busqueda,
        DateTime? fnacDesde,
        DateTime? fnacHasta,
        int pagina,
        int tamano,
        int? filtroMicrored,
        int? filtroIpress,
        bool sinPaginacion = false);

    Task<byte[]> GenerarExcelAsync(
        HisAlcance alcance,
        string? busqueda,
        DateTime? fnacDesde,
        DateTime? fnacHasta,
        int? filtroMicrored,
        int? filtroIpress,
        string? alcanceTexto);
}
