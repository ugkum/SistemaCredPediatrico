using SistemaCredPediatrico.Models.Domain.His;

namespace SistemaCredPediatrico.Respositories.Abstract;

public interface IHisMaestrosService
{
    string CarpetaCsv { get; }
    Task<HisMaestrosCarga> CargarTodosAsync(string? carpeta = null, string? usuario = null);
    Task<HisMaestrosCarga> IniciarCargaAsync(string? usuario = null);
    Task EjecutarCargaAsync(int idCarga, string? carpeta = null);
    Task<HisMaestrosCarga?> ObtenerCargaAsync(int id);
    Task<HisMaestrosCarga?> ObtenerCargaActivaAsync();
    Task<bool> EstanCargadosAsync();
    Task<HisMaestrosCarga?> ObtenerUltimaCargaAsync();
    Task<bool> CancelarCargaActivaAsync(string? motivo = null);
    Task<string> ObtenerDescripcionCatalogoAsync(string categoria, string codigo);
}
