using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Respositories.Abstract;

public interface ICredSeguimientoModuloService
{
    Task<SeguimientoModuloContextoVm> ObtenerContextoAsync(
        HisAlcance alcance, string modulo, string? tabGrupo,
        int? filtroMicrored, int? filtroIpress);

    Task<SeguimientoModuloPaginaVm> ListarAsync(
        HisAlcance alcance, string modulo, int anio, int mes, int? filtroDia,
        string? tabGrupo, string? busqueda, int pagina, int tamano,
        int? filtroMicrored, int? filtroIpress, bool sinPaginacion = false);

    Task<byte[]> GenerarExcelAsync(
        HisAlcance alcance, string modulo, int anio, int mes, int? filtroDia,
        string? tabGrupo, string? busqueda,
        int? filtroMicrored, int? filtroIpress);
}
