using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Services.Culqi;

namespace SistemaCredPediatrico.Services.Interfaces;

public interface IRedPagoService
{
    Task<PagoOpcionesVm> ObtenerOpcionesAsync(ApplicationUser user, string? rol);
    Task<RedPagoVm> RegistrarManualAsync(ApplicationUser user, RegistrarPagoManualRequest req);
    Task<List<RedPagoVm>> ListarPendientesAsync();
    Task<List<RedPagoVm>> ListarPorRedAsync(int idRed);
    Task<List<RedPagoVm>> ListarPorWorkspaceAsync(int idWorkspace);
    Task<RedPagoVm> AprobarAsync(int idPago, string? notas = null);
    Task<RedPagoVm> RechazarAsync(int idPago, string? motivo = null);
    Task ProcesarCulqiChargeAsync(string chargeId, int idRed, decimal monto, int meses, string? email);
    Task<CulqiIniciarPagoVm> IniciarCulqiAsync(ApplicationUser user, int meses, bool usarOrden);
    Task<RedPagoVm> ConfirmarCargoCulqiAsync(ApplicationUser user, CulqiCargoRequest req);
    Task<RedPagoVm> ConfirmarOrdenCulqiAsync(ApplicationUser user, CulqiOrdenConfirmarRequest req);
}
