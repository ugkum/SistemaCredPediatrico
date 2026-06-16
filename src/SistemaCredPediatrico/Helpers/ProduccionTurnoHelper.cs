namespace SistemaCredPediatrico.Helpers;

/// <summary>Turnos de digitación según hora de Fecha_Registro HIS.</summary>
public static class ProduccionTurnoHelper
{
    public record TurnoInfo(string Clave, string Etiqueta, string Descripcion);

    public static readonly TurnoInfo[] Turnos =
    {
        new("madrugada", "Madrugada", "00:00 – 07:59"),
        new("manana", "Turno mañana", "08:00 – 13:00"),
        new("colacion", "Sin almuerzo", "13:01 – 15:00"),
        new("tarde", "Turno tarde", "15:01 – 18:00"),
        new("noche", "Fuera de horario", "18:01 – 23:59")
    };

    public static string Clasificar(DateTime? fechaRegistro)
    {
        if (fechaRegistro == null) return "sin_hora";
        var h = fechaRegistro.Value.TimeOfDay;
        if (h >= TimeSpan.FromHours(8) && h <= TimeSpan.FromHours(13)) return "manana";
        if (h > TimeSpan.FromHours(13) && h <= TimeSpan.FromHours(15)) return "colacion";
        if (h > TimeSpan.FromHours(15) && h <= TimeSpan.FromHours(18)) return "tarde";
        if (h > TimeSpan.FromHours(18)) return "noche";
        if (h < TimeSpan.FromHours(8)) return "madrugada";
        return "sin_hora";
    }

    public static string Etiqueta(string clave) =>
        Turnos.FirstOrDefault(t => t.Clave == clave)?.Etiqueta
        ?? (clave == "sin_hora" ? "Sin hora registro" : clave);
}
