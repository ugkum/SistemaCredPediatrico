using SistemaCredPediatrico.Models.Domain;

namespace SistemaCredPediatrico.Respositories.Abstract;
public interface IPacienteService
{
    Task<PaginacionResultado<Paciente>> ListarPaginadoAsync(
        int pagina,
        int tamano,
        string? buscar = null,
        int? idIpress = null,
        int? idMicrored = null,
        int? idRed = null,
        string? grupoEdad = null,
        int? filtroAnio = null,
        int? filtroMes = null,
        int? filtroDia = null);

    Task<Dictionary<string, int>> ContarPorGruposEdadAsync(
        string? buscar = null,
        int? idIpress = null,
        int? idMicrored = null,
        int? idRed = null,
        int? filtroAnio = null,
        int? filtroMes = null,
        int? filtroDia = null);
    Task<Paciente?> ObtenerPorIdAsync(int id);
    Task<Paciente?> ObtenerPorDniAsync(string dni);
    Task<bool> CrearAsync(Paciente paciente);
    Task<bool> ActualizarAsync(Paciente paciente);
    Task<bool> EliminarAsync(int id);
    Task<bool> ExisteDniAsync(string dni, int? excludeId = null);
    Task<string> GenerarCodigoTemporalAsync();
}