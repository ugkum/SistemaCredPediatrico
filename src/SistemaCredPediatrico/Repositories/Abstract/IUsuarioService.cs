using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Services.Interfaces;

public interface IUsuarioService
{
    Task<List<ApplicationUser>> ListarUsuariosAsync(string rolActual, string idUsuarioActual);
    Task<PaginaUsuariosVm> ListarUsuariosPaginadoAsync(
        string rolActual, string idUsuarioActual,
        int pagina, int tamano, string? busqueda, string? filtroRol, bool? activo);
    Task<ApplicationUser?> ObtenerAsync(string id);
    Task<CrearUsuarioResult> CrearUsuarioAsync(CrearUsuarioViewModel vm, string rolCreador, string idCreador);
    Task<CrearUsuarioResult> RestablecerClaveAsync(string idTarget, string rolEditor, string idEditor);
    Task<bool> ActivarDesactivarAsync(string id, bool activo);
    Task<EditarUsuarioVm?> ObtenerParaEdicionAsync(string idTarget, string rolEditor, string idEditor);
    Task<(bool ok, string error)> ActualizarUsuarioAsync(
        string idTarget, EditarUsuarioApiRequest req, string rolEditor, string idEditor);
    Task<bool> PuedeGestionarAsync(string idTarget, string rolEditor, string idEditor);
}
