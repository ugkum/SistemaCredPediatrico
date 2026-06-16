using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Helpers;

public static class HisAlcanceFactory
{
    public static HisAlcance DesdeUsuario(ApplicationUser user, string? rol)
    {
        var alcance = new HisAlcance
        {
            Rol = rol ?? string.Empty,
            IdRed = user.IdRed,
            IdMicrored = user.IdMicrored,
            IdIpress = user.IdIpress
        };

        if (alcance.EsSuperAdmin)
            return new HisAlcance { Rol = rol ?? "SuperAdmin" };

        if (rol == "Informatica")
            return new HisAlcance
            {
                Rol = rol,
                IdRed = user.IdRed,
                IdMicrored = user.IdMicrored,
                IdIpress = user.IdIpress
            };

        if (rol == "JefeRed")
            return new HisAlcance { Rol = rol, IdRed = user.IdRed };

        if (rol == "JefeMicrored")
            return new HisAlcance { Rol = rol, IdRed = user.IdRed, IdMicrored = user.IdMicrored };

        return alcance;
    }
}
