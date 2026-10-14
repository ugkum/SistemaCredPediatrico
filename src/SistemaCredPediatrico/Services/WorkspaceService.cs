using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.Domain.Saas;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Services;

public class WorkspaceService : IWorkspaceService
{
    private readonly DatabaseContext _context;

    public WorkspaceService(DatabaseContext context) => _context = context;

    public async Task<Workspace> CrearParaProfesionalAsync(
        ApplicationUser user, string? nombreWorkspace = null,
        int? idRed = null, int? idMicrored = null, int? idIpress = null)
    {
        var ws = new Workspace
        {
            Nombre = string.IsNullOrWhiteSpace(nombreWorkspace)
                ? $"Espacio de {user.Nombre} {user.Apellido}".Trim()
                : nombreWorkspace.Trim(),
            IdUsuarioOwner = user.Id,
            IdRed = idRed,
            IdMicrored = idMicrored,
            IdIpress = idIpress,
            FechaCreacion = DateTime.Now
        };

        _context.Workspaces.Add(ws);
        await _context.SaveChangesAsync();

        var sub = new ProfesionalSuscripcion
        {
            IdWorkspace = ws.IdWorkspace,
            Plan = "Profesional",
            Estado = "Prueba",
            EsGratis = true,
            FechaInicio = DateTime.Today,
            FechaFin = DateTime.Today.AddDays(30),
            MontoMensual = SaasPricing.MontoProfesionalMensual,
            Moneda = SaasPricing.Moneda,
            Notas = "Periodo de prueba — 30 días.",
            FechaActualizacion = DateTime.Now
        };
        _context.ProfesionalSuscripciones.Add(sub);
        await _context.SaveChangesAsync();

        return ws;
    }

    public async Task<ProfesionalSuscripcion> AsegurarSuscripcionAsync(int idWorkspace)
    {
        var sub = await _context.ProfesionalSuscripciones.FindAsync(idWorkspace);
        if (sub != null) return sub;

        sub = new ProfesionalSuscripcion
        {
            IdWorkspace = idWorkspace,
            Plan = "Profesional",
            Estado = "Prueba",
            EsGratis = true,
            FechaInicio = DateTime.Today,
            FechaFin = DateTime.Today.AddDays(30),
            MontoMensual = 49.90m,
            FechaActualizacion = DateTime.Now
        };
        _context.ProfesionalSuscripciones.Add(sub);
        await _context.SaveChangesAsync();
        return sub;
    }

    public async Task EliminarStagingWorkspaceAsync(int idWorkspace)
    {
        if (!await _context.HisImportaciones.AnyAsync(i => i.IdWorkspace == idWorkspace))
            return;

        _context.HisNominalStaging.RemoveRange(
            _context.HisNominalStaging.Where(n => n.IdWorkspace == idWorkspace));
        _context.HisPacientesStaging.RemoveRange(
            _context.HisPacientesStaging.Where(p => p.IdWorkspace == idWorkspace));
        _context.HisPersonalStaging.RemoveRange(
            _context.HisPersonalStaging.Where(p => p.IdWorkspace == idWorkspace));
        _context.HisRegistradoresStaging.RemoveRange(
            _context.HisRegistradoresStaging.Where(r => r.IdWorkspace == idWorkspace));
        _context.HisImportaciones.RemoveRange(
            _context.HisImportaciones.Where(i => i.IdWorkspace == idWorkspace));

        await _context.SaveChangesAsync();
    }
}
