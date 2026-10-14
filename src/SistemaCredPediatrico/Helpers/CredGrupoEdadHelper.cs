namespace SistemaCredPediatrico.Helpers;

/// <summary>Grupos CRED pediátricos 0–5 años (coquito MINSA).</summary>
public static class CredGrupoEdadHelper
{
    public record GrupoTab(string Clave, string Etiqueta, string Icono);

    public static readonly GrupoTab[] TabsPediatricos =
    {
        new("rn", "Recién Nacido", "fa-baby"),
        new("m1", "Menor 1 año", "fa-child"),
        new("1", "1 año", "fa-birthday-cake"),
        new("2", "2 años", "fa-running"),
        new("3", "3 años", "fa-puzzle-piece"),
        new("4", "4 años", "fa-school"),
        new("5", "5 años", "fa-graduation-cap")
    };

    public static string ObtenerClaveGrupo(DateTime fechaNacimiento, DateTime? referencia = null)
    {
        var refDate = (referencia ?? DateTime.Today).Date;
        var dias = (int)(refDate - fechaNacimiento.Date).TotalDays;
        if (dias < 0) dias = 0;

        if (dias < 30) return "rn";
        if (dias < 365) return "m1";
        if (dias < 730) return "1";
        if (dias < 1095) return "2";
        if (dias < 1460) return "3";
        if (dias < 1825) return "4";
        if (dias < 2190) return "5";
        return "5";
    }

    public static string ObtenerEtiquetaGrupo(string clave) =>
        TabsPediatricos.FirstOrDefault(t => t.Clave == clave)?.Etiqueta ?? clave;

    public static string? MapearNombreGrupoATab(string? grupoEdad)
    {
        if (string.IsNullOrWhiteSpace(grupoEdad)) return null;
        if (grupoEdad.StartsWith("Suplemento", StringComparison.OrdinalIgnoreCase))
            return null;
        return grupoEdad.Trim() switch
        {
            "Recién Nacido" => "rn",
            "Menor 1 año" => "m1",
            "1 año" => "1",
            "2 años" => "2",
            "3 años" => "3",
            "4 años" => "4",
            "5 años" => "5",
            _ => null
        };
    }

    public static string? MapearEdadDiasATab(int edadDias)
    {
        if (edadDias < 30) return "rn";
        if (edadDias < 365) return "m1";
        if (edadDias < 730) return "1";
        if (edadDias < 1095) return "2";
        if (edadDias < 1460) return "3";
        if (edadDias < 1825) return "4";
        if (edadDias < 2190) return "5";
        return "5";
    }

    public static int CalcularEdadMeses(DateTime fechaNacimiento, DateTime? referencia = null)
    {
        var refDate = (referencia ?? DateTime.Today).Date;
        var dias = (int)(refDate - fechaNacimiento.Date).TotalDays;
        return Math.Max(0, dias / 30);
    }

    public static (int Anios, int Meses, int Dias) EdadDesglosada(DateTime fechaNacimiento, DateTime? referencia = null)
    {
        var refDate = (referencia ?? DateTime.Today).Date;
        var totalDias = Math.Max(0, (int)(refDate - fechaNacimiento.Date).TotalDays);
        var anios = totalDias / 365;
        var resto = totalDias % 365;
        var meses = resto / 30;
        var dias = resto % 30;
        return (anios, meses, dias);
    }
}
