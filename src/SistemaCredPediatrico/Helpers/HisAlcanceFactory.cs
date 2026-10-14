using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Helpers;

public static class HisAlcanceFactory
{
    public static HisAlcance DesdeUsuario(ApplicationUser user, string? rol)
    {
        if (rol == "SuperAdmin")
            return new HisAlcance { Rol = rol ?? "SuperAdmin" };

        if (rol == "Profesional")
        {
            return new HisAlcance
            {
                Rol = rol,
                IdWorkspace = user.IdWorkspace,
                IdRed = user.IdRed,
                IdMicrored = user.IdMicrored,
                IdIpress = user.IdIpress
            };
        }

        var alcance = new HisAlcance
        {
            Rol = rol ?? string.Empty,
            IdRed = user.IdRed,
            IdMicrored = user.IdMicrored,
            IdIpress = user.IdIpress
        };

        if (rol == "Informatica")
            return alcance;

        if (rol is "Enterprise" or "JefeRed" or "ConsultaUgel")
            return new HisAlcance { Rol = rol, IdRed = user.IdRed };

        if (rol == "JefeMicrored")
            return new HisAlcance { Rol = rol, IdRed = user.IdRed, IdMicrored = user.IdMicrored };

        return alcance;
    }
}
