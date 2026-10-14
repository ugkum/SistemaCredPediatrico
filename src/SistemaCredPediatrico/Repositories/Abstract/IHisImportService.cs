using SistemaCredPediatrico.Models.Domain.His;
using SistemaCredPediatrico.Services;

namespace SistemaCredPediatrico.Respositories.Abstract;

public interface IHisImportService
{
    Task<HisImportacion> IniciarImportacionAsync(string? usuario, string? tipoCarga = null, int? idWorkspace = null);
    Task<HisImportacion?> ObtenerImportacionAsync(int id);
    Task<List<HisImportacion>> ListarImportacionesAsync(int? idWorkspace = null);
    Task CargarPacientesAsync(int idImportacion, Stream csv, bool limpiarCompleto = false);
    Task CargarPersonalAsync(int idImportacion, Stream csv, bool limpiarCompleto = false);
    Task CargarRegistradoresAsync(int idImportacion, Stream csv, bool limpiarCompleto = false);
    Task CargarNominalAsync(int idImportacion, Stream csv, bool limpiarStaging = true);
    Task<HisImportacion> ProcesarImportacionAsync(HisImportJobRequest request, bool stagingGlobal = false);
    Task EjecutarSincronizacionCredAsync(HisImportJobRequest request);
    Task<bool> IntentarSincronizacionAutomaticaAsync(CancellationToken cancellationToken = default);
    Task<bool> HayTrabajoImportacionActivoAsync();
    Task<(int Pacientes, int Personal, int Registradores, int Nominal, int NominalPendiente, int PacientesSistema)> ObtenerResumenStagingAsync(int? idWorkspace = null);
    Task<HisImportacion?> ObtenerCualquierCargaActivaAsync();
    Task<bool> CancelarImportacionAsync(int? idImportacion = null, string? tipoCarga = null);
    Task CargarDesdeRutasAsync(int idImportacion, string rutaPacientes, string rutaPersonal, string rutaRegistradores, string rutaNominal);
    Task EjecutarImportacionCompletaAsync(HisImportJobRequest request);
    Task EjecutarCargaMaestroAsync(HisImportJobRequest request, string tipoMaestro);
    Task EjecutarCargaNominalAsync(HisImportJobRequest request, bool procesarDespues);
    Task EjecutarColaNominalAsync(HisImportJobRequest request, IReadOnlyList<string> rutasNominal);
    Task<HisImportacion?> ObtenerCargaActivaPorTipoAsync(string tipoCarga);
    Task ActualizarEstadoAsync(HisImportacion importacion);
    Task ActualizarProgresoAsync(int idImportacion, string fase, int porcentaje, long filasProcesadas = 0, long filasTotales = 0);
}
