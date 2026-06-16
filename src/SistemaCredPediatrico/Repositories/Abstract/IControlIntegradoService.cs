using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Services.Interfaces;

public interface IControlIntegradoService
{
    // ── Programación inteligente ──────────────────────
    Task<List<ProgramacionControl>> GenerarProgramacionCompletaAsync(int idPaciente);
    List<ProgramacionControl> GenerarProgramacionEnMemoria(
        Paciente paciente, IReadOnlyList<ControlIntegrado> realizados);
    Task<ProgramacionControl?> ObtenerProximoControlAsync(int idPaciente);
    Task<List<CalendarioEventoVm>> ListarEventosCalendarioAsync(
        int? idIpress, int? idMicrored, int? idRed,
        DateTime inicio, DateTime fin);

    // ── CRUD ──────────────────────────────────────────
    Task<List<ControlIntegrado>> ListarPorPacienteAsync(int idPaciente);
    Task<ControlIntegrado?> ObtenerPorIdAsync(int id);
    Task<ControlIntegrado> PrepararControlAsync(int idPaciente, int numeroControl, string? grupoEdad = null);
    Task<bool> RegistrarAsync(ControlIntegrado control);
    Task<bool> EliminarAsync(int id);

    // ── Cálculos ──────────────────────────────────────
    ControlIntegrado CalcularIndicadores(ControlIntegrado control, Paciente paciente);

    // ── Reglas normativa ──────────────────────────────
    bool CorrespondeHemoglobina(int edadMeses, bool esPrematuro, int numControl);
    bool CorrespondeSuplementacion(int edadMeses, bool esPrematuro);
    bool CorrespondeVitaminaA(int edadMeses);
    bool CorrespondeTamizajeEDI(int edadMeses);
    string? ObtenerVacunas(int edadMeses);
}