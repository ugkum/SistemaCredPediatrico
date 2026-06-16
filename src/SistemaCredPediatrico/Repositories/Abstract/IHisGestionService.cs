using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Respositories.Abstract;

public interface IHisGestionService
{
    Task<HisGestionViewModel> ObtenerPanelAsync();
    Task<int> LimpiarStagingPacientesAsync();
    Task<int> LimpiarStagingPersonalAsync();
    Task<int> LimpiarStagingRegistradoresAsync();
    Task<(int Pacientes, int Personal, int Registradores)> LimpiarTodosMaestrosStagingAsync();
    Task<int> LimpiarNominalMesAsync(int anio, int mes);
    Task<int> LimpiarPacientesImportadosAsync();
    Task<int> LimpiarStagingNominalCompletoAsync();
}
