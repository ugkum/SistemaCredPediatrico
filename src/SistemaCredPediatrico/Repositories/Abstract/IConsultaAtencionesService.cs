using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Respositories.Abstract;

public interface IConsultaAtencionesService
{
    Task<ConsultaAtencionesContextoVm> ObtenerContextoAsync(HisAlcance alcance, int? filtroMicrored, int? filtroIpress);

    Task<ConsultaAtencionesResultadoVm> BuscarAsync(
        HisAlcance alcance,
        string? dni,
        string? apellido,
        int? filtroMicrored,
        int? filtroIpress);
}
