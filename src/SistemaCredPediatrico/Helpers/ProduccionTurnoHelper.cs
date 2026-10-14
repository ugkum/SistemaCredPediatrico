namespace SistemaCredPediatrico.Helpers;

/// <summary>
/// Turnos de digitación informática según hora de Fecha_Registro HIS.
/// Mañana 08:00–13:00 · Tarde 15:00–18:00 · Resto = fuera de turno / extra.
/// </summary>
public static class ProduccionTurnoHelper
{
    public record TurnoInfo(string Clave, string Etiqueta, string Descripcion);

    private static readonly TimeSpan H08 = new(8, 0, 0);
    private static readonly TimeSpan H13 = new(13, 0, 0);
    private static readonly TimeSpan H15 = new(15, 0, 0);
    private static readonly TimeSpan H18 = new(18, 0, 0);

    /// <summary>Detalle alineado a Power BI (5 franjas).</summary>
    public static readonly TurnoInfo[] Turnos =
    {
        new("madrugada", "Madrugada", "00:00 – 07:59"),
        new("manana", "Mañana", "08:00 – 13:00"),
        new("fuera_horario", "Fuera de horario", "13:01 – 14:59"),
        new("tarde", "Tarde", "15:00 – 18:00"),
        new("noche", "Noche", "18:01 – 23:59")
    };

    /// <summary>Resumen informático: mañana, tarde y extra (todo lo demás).</summary>
    public static readonly TurnoInfo[] TurnosSimple =
    {
        new("manana", "Mañana", "08:00 – 13:00"),
        new("tarde", "Tarde", "15:00 – 18:00"),
        new("extra", "Extra", "Fuera de turno (madrugada, noche y 13:01–14:59)")
    };

    public static string Clasificar(DateTime? fechaRegistro)
    {
        if (fechaRegistro == null) return "sin_hora";
        var h = fechaRegistro.Value.TimeOfDay;

        if (h >= H08 && h <= H13) return "manana";
        if (h > H13 && h < H15) return "fuera_horario";
        if (h >= H15 && h <= H18) return "tarde";
        if (h > H18) return "noche";
        if (h < H08) return "madrugada";
        return "sin_hora";
    }

    public static string ClasificarSimple(DateTime? fechaRegistro)
    {
        var det = Clasificar(fechaRegistro);
        return det switch
        {
            "manana" => "manana",
            "tarde" => "tarde",
            "sin_hora" => "sin_hora",
            _ => "extra"
        };
    }

    public static string Etiqueta(string clave) =>
        Turnos.FirstOrDefault(t => t.Clave == clave)?.Etiqueta
        ?? TurnosSimple.FirstOrDefault(t => t.Clave == clave)?.Etiqueta
        ?? (clave == "sin_hora" ? "Sin hora registro" : clave);

    public static readonly string[] DiasSemanaEs =
    {
        "domingo", "lunes", "martes", "miércoles", "jueves", "viernes", "sábado"
    };

    public static string DiaSemanaLabel(DayOfWeek dow) => DiasSemanaEs[(int)dow];
}
