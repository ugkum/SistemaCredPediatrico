using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.Domain.Saas;
using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Services.Interfaces;

public interface IRedLicenciaService
{
    Task<List<RedLicenciaVm>> ListarAsync(string? busqueda = null);
    Task<RedLicenciaVm?> ObtenerAsync(int idRed);
    Task<RedSuscripcion> GuardarAsync(int idRed, RedLicenciaGuardarRequest req);
    Task<RedSuscripcion> ExtenderMesesAsync(int idRed, int meses);
    Task<ProfesionalSuscripcion> ExtenderMesesProfesionalAsync(int idWorkspace, int meses);
    Task<RedSuscripcion> CambiarSuspensionAsync(int idRed, bool suspendido);
    Task<LicenciaAccesoVm> EvaluarAccesoAsync(ApplicationUser user, string? rol);
    Task<RedSuscripcion> AsegurarSuscripcionAsync(int idRed);
}
