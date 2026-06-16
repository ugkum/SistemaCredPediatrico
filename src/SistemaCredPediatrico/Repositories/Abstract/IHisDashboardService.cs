using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Respositories.Abstract;

public interface IHisDashboardService
{
    Task<HisDashboardViewModel> ObtenerDashboardAsync(int? idIpress, int? idMicrored, int? idRed);
}
