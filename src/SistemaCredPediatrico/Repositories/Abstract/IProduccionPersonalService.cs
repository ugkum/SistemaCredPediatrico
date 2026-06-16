using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Respositories.Abstract;

public interface IProduccionPersonalService
{
    Task<int> SincronizarDesdeNominalAsync(int? idImportacion = null);

    Task<ProduccionPersonalViewModel> ObtenerDashboardAsync(
        DateTime desde,
        DateTime hasta,
        string granularidad,
        int? idIpress,
        int? idMicrored,
        int? idRed,
        string vistaRol,
        string tipo = "personal",
        string rol = "");
}
