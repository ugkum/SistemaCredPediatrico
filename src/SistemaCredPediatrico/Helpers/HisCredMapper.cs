namespace SistemaCredPediatrico.Helpers;

public static class HisCredMapper
{
    private static readonly HashSet<string> CodigosCred = new(StringComparer.OrdinalIgnoreCase)
    {
        "99381", "99381.01", "99382", "99383"
    };

    private static readonly string[] PrefijosVacuna = { "905", "906", "907" };

    public static bool EsCodigoCred(string codigo) =>
        CodigosCred.Contains(codigo.Trim());

    public static bool EsVacuna(string codigo)
    {
        codigo = codigo.Trim();
        return PrefijosVacuna.Any(p => codigo.StartsWith(p, StringComparison.Ordinal));
    }

    public static bool EsSuplementoHierro(string codigo) =>
        CoquitoSuplementacionCatalog.EsCodigoSuplementacion(codigo) &&
        !codigo.Trim().StartsWith("99199.19", StringComparison.OrdinalIgnoreCase);

    public static bool EsSuplementoPolimaltosado(string codigo) =>
        codigo.Trim().StartsWith("99199.19", StringComparison.OrdinalIgnoreCase);

    public static bool EsSuplementoPreventivo(string codigo) =>
        CoquitoSuplementacionCatalog.EsCodigoSuplementacion(codigo) &&
        !EsSuplementoTratamiento(codigo);

    public static bool EsSuplementoTratamiento(string codigo) =>
        codigo.StartsWith("99199.26", StringComparison.OrdinalIgnoreCase);

    public static bool EsVitaminaA(string codigo) =>
        codigo.StartsWith("99199.27", StringComparison.OrdinalIgnoreCase);

    public static bool EsHemoglobina(string codigo) =>
        codigo.StartsWith("85018", StringComparison.OrdinalIgnoreCase);

    public static int CalcularEdadMeses(int anio, int mes, int dia) =>
        anio * 12 + mes;

    public static int CalcularEdadDias(int anio, int mes, int dia, string tipoEdad, int edadReg)
    {
        if (tipoEdad == "D") return edadReg;
        if (tipoEdad == "M") return edadReg * 30 + dia;
        return (anio * 12 + mes) * 30 + dia;
    }

    public static bool EsPediatrico(int edadMeses, string? condicionGestante) =>
        edadMeses <= 132 && condicionGestante != "GESTANTE";

    public static (string GrupoEdad, int NumeroControl) MapearCred(
        string codigoItem, string? valorLab, int edadMeses, int edadDias, int diaActual)
    {
        var valor = int.TryParse(valorLab, out var v) ? v : 1;
        codigoItem = codigoItem.Trim().ToUpperInvariant();

        if (codigoItem == "99381.01")
        {
            var num = valor is >= 1 and <= 3 ? valor : diaActual switch
            {
                <= 5 => 1,
                <= 14 => 2,
                _ => 3
            };
            return ("Recién Nacido", num);
        }

        if (codigoItem == "99381")
            return ("Menor 1 año", valor is >= 1 and <= 7 ? valor : 1);

        if (codigoItem == "99382")
        {
            if (edadMeses < 24)
                return ("1 año", valor is >= 1 and <= 4 ? valor : 1);
            if (edadMeses < 36) return ("2 años", valor >= 2 ? 2 : 1);
            if (edadMeses < 48) return ("3 años", valor >= 2 ? 2 : 1);
            return ("4 años", valor >= 2 ? 2 : 1);
        }

        if (codigoItem == "99383")
        {
            var anios = edadMeses / 12;
            anios = Math.Clamp(anios, 5, 11);
            return ($"{anios} años", 1);
        }

        return (ObtenerGrupoPorEdad(edadMeses), 1);
    }

    public static string ObtenerGrupoPorEdad(int edadMeses) => edadMeses switch
    {
        < 30 => "Recién Nacido",
        < 365 => "Menor 1 año",
        < 730 => "1 año",
        < 1095 => "2 años",
        < 1460 => "3 años",
        < 1825 => "4 años",
        < 2190 => "5 años",
        < 2555 => "6 años",
        < 2920 => "7 años",
        < 3285 => "8 años",
        < 3650 => "9 años",
        < 4015 => "10 años",
        _ => "11 años"
    };

    public static string FormatearVacunas(IEnumerable<(string Codigo, string? ValorLab, int? Dosis)> vacunas) =>
        CoquitoVacunaCatalog.FormatearEntregas(vacunas);

    public static (bool Entregada, string? Dosis) MapearVitaminaA(string? valorLab)
    {
        var lab = HisValorLabHelper.NormalizarVitaminaA(valorLab);
        return lab switch
        {
            "VA1" => (true, "VA1"),
            "VA2" => (true, "VA2"),
            _ => (false, null)
        };
    }
}
