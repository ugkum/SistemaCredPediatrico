using System.Globalization;
using System.Text;

namespace SistemaCredPediatrico.Helpers;

/// <summary>Limpieza de texto legible (nombres, direcciones) sin perder tildes, ñ ni guiones.</summary>
public static class TextSanitizer
{
    /// <summary>Carácter de reemplazo Unicode cuando falló la decodificación.</summary>
    public const char ReplacementChar = '\uFFFD';

    private static readonly Encoding Latin1 = Encoding.GetEncoding("ISO-8859-1");

    /// <summary>Nombre de persona: apellidos + nombres.</summary>
    public static string Persona(string? apellidoPaterno, string? apellidoMaterno, string? nombres) =>
        Limpiar($"{apellidoPaterno} {apellidoMaterno} {nombres}".Trim());

    /// <summary>Etiqueta de establecimiento, microred, red, etc.</summary>
    public static string Entidad(string? value) => Limpiar(value);

    public static string Limpiar(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;

        var s = RepararMojibake(value.Trim()).Normalize(NormalizationForm.FormC);

        var sb = new StringBuilder(s.Length);
        foreach (var c in s)
        {
            if (c == ReplacementChar) continue;
            if (char.IsControl(c) && c != '\t') continue;
            sb.Append(c);
        }

        return sb.ToString().Trim();
    }

    public static string MayusculasInvariantes(string? value) =>
        string.IsNullOrWhiteSpace(value) ? string.Empty : Limpiar(value).ToUpperInvariant();

    /// <summary>
    /// Repara texto UTF-8 leído como Latin-1 (ej. NIÃ'O → NIÑO, JosÃ© → José).
    /// </summary>
    public static string RepararMojibake(string? value)
    {
        if (string.IsNullOrEmpty(value) || !PareceMojibake(value))
            return value ?? string.Empty;

        try
        {
            var bytes = Latin1.GetBytes(value);
            var reparado = Encoding.UTF8.GetString(bytes);
            if (!string.IsNullOrEmpty(reparado)
                && !reparado.Contains(ReplacementChar)
                && !ContieneMasMojibake(reparado, value))
                return reparado;
        }
        catch (EncoderFallbackException)
        {
            // Mantener original si no se puede reparar.
        }

        return value;
    }

    public static bool PareceMojibake(string? value) =>
        !string.IsNullOrEmpty(value)
        && (value.Contains('Ã')
            || value.Contains('Â')
            || value.Contains("â€")
            || value.Contains('\uFFFD'));

    private static bool ContieneMasMojibake(string reparado, string original) =>
        reparado.Count(c => c == 'Ã') > original.Count(c => c == 'Ã');
}
