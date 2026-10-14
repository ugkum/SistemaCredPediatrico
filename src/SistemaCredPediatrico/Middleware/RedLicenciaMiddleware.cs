using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Middleware;

/// <summary>Bloquea acceso si la licencia SaaS de la red del usuario está vencida o suspendida.</summary>
public class RedLicenciaMiddleware
{
    private static readonly PathString[] RutasLibres =
    {
        new("/Account/Login"),
        new("/Account/Logout"),
        new("/Account/Registro"),
        new("/Account/RegistroProfesional"),
        new("/Account/RegistroEnterprise"),
        new("/Account/ExternalLogin"),
        new("/Account/ExternalLoginCallback"),
        new("/signin-google"),
        new("/api/cuenta/registro-profesional"),
        new("/api/cuenta/registro-enterprise"),
        new("/Account/AccesoDenegado"),
        new("/Account/ServicioSuspendido"),
        new("/RenovarLicencia"),
        new("/api/saas/licencia/mi-red")
    };

    private readonly RequestDelegate _next;

    public RedLicenciaMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(
        HttpContext context,
        UserManager<ApplicationUser> userManager,
        IRedLicenciaService licencias)
    {
        if (context.User.Identity?.IsAuthenticated != true ||
            EsRutaLibre(context.Request.Path))
        {
            await _next(context);
            return;
        }

        if (context.User.IsInRole("SuperAdmin"))
        {
            await _next(context);
            return;
        }

        var user = await userManager.GetUserAsync(context.User);
        if (user == null || !user.Activo)
        {
            await _next(context);
            return;
        }

        var rol = context.User.FindFirstValue(ClaimTypes.Role);
        var acceso = await licencias.EvaluarAccesoAsync(user, rol);

        if (acceso.PuedeAcceder)
        {
            context.Items["LicenciaAcceso"] = acceso;
            await _next(context);
            return;
        }

        if (context.Request.Path.StartsWithSegments("/api/saas/pagos"))
        {
            if (acceso.RequiereRenovacion || rol == "SuperAdmin")
            {
                await _next(context);
                return;
            }
        }

        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status402PaymentRequired;
            await context.Response.WriteAsJsonAsync(new
            {
                error = acceso.MensajeBloqueo ?? "Licencia no vigente.",
                requiereRenovacion = acceso.RequiereRenovacion
            });
            return;
        }

        if (acceso.RequiereRenovacion)
        {
            context.Response.Redirect("/RenovarLicencia");
            return;
        }

        context.Response.Redirect("/Account/ServicioSuspendido");
    }

    private static bool EsRutaLibre(PathString path)
    {
        foreach (var libre in RutasLibres)
        {
            if (path.StartsWithSegments(libre)) return true;
        }

        return path.StartsWithSegments("/css") ||
               path.StartsWithSegments("/js") ||
               path.StartsWithSegments("/AdminLTE") ||
               path.StartsWithSegments("/admin-console") ||
               path.StartsWithSegments("/lib");
    }
}
