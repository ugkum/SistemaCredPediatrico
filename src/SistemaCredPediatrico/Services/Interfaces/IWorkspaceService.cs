using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.Domain.Saas;

namespace SistemaCredPediatrico.Services.Interfaces;

public interface IWorkspaceService
{
    Task<Workspace> CrearParaProfesionalAsync(
        ApplicationUser user, string? nombreWorkspace = null,
        int? idRed = null, int? idMicrored = null, int? idIpress = null);

    Task<ProfesionalSuscripcion> AsegurarSuscripcionAsync(int idWorkspace);

    Task EliminarStagingWorkspaceAsync(int idWorkspace);
}
