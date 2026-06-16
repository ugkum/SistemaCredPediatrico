using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Services.Interfaces;

public interface IOrganizacionService
{
    // Redes
    Task<List<Red>> ListarRedesAsync();
    Task<Red?> ObtenerRedAsync(int id);
    Task<bool> CrearRedAsync(Red red);
    Task<bool> ActualizarRedAsync(Red red);
    Task<bool> EliminarRedAsync(int id);

    // Microredes
    Task<List<Microred>> ListarMicroredesAsync(int idRed);
    Task<Microred?> ObtenerMicroredAsync(int id);
    Task<bool> CrearMicroredAsync(Microred microred);
    Task<bool> ActualizarMicroredAsync(Microred microred);
    Task<bool> EliminarMicroredAsync(int id);

    // IPRESS
    Task<List<Ipress>> ListarIpressAsync(int idMicrored);
    Task<Ipress?> ObtenerIpressAsync(int id);
    Task<bool> CrearIpressAsync(Ipress ipress);
    Task<bool> ActualizarIpressAsync(Ipress ipress);
    Task<bool> EliminarIpressAsync(int id);

    Task<PaginaRedesVm> ListarRedesPaginadoAsync(int? idRedAlcance, int pagina, int tamano, string? busqueda);
    Task<PaginaMicroredesVm> ListarMicroredesPaginadoAsync(int? idRedAlcance, int? idRed, int pagina, int tamano, string? busqueda);
    Task<PaginaIpressVm> ListarIpressPaginadoAsync(int? idRedAlcance, int? idMicrored, int pagina, int tamano, string? busqueda);
    Task<List<Red>> ListarRedesOpcionesAsync(int? idRedAlcance);
    Task<List<Microred>> ListarMicroredesOpcionesAsync(int? idRedAlcance, int? idRed);
}
