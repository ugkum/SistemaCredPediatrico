using SistemaCredPediatrico.Models.Domain;

namespace SistemaCredPediatrico.Helpers;

public readonly record struct CalendarioAlcance(int? IdIpress, int? IdMicrored, int? IdRed)
{
    public static CalendarioAlcance DesdeUsuario(ApplicationUser user, string? rol, int? filtroMicro, int? filtroIpress)
    {
        return rol switch
        {
            "JefeRed" => new CalendarioAlcance(filtroIpress, filtroMicro, user.IdRed),
            "JefeMicrored" => new CalendarioAlcance(filtroIpress, user.IdMicrored, user.IdRed),
            "SuperAdmin" => new CalendarioAlcance(filtroIpress, filtroMicro, null),
            _ => new CalendarioAlcance(user.IdIpress, user.IdMicrored, user.IdRed)
        };
    }
}
