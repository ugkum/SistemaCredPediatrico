using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Services.Interfaces;

public interface IEstadisticaService
{
    Task<DashboardSuperAdminViewModel> ObtenerDashboardSuperAdminAsync();
    Task<DashboardJefeRedViewModel> ObtenerDashboardJefeRedAsync(
        int idRed, int? filtroMicro = null, int? filtroIpress = null);
    Task<DashboardJefeMicroredViewModel> ObtenerDashboardJefeMicroredAsync(
        int idMicrored, int? filtroIpress = null);
    Task<DashboardEnfermeroViewModel> ObtenerDashboardEnfermeroAsync(int idIpress);
    Task<CredDashboardApiVm> ObtenerDashboardApiAsync(
        ApplicationUser user, string rol, int? filtroMicro, int? filtroIpress);
}