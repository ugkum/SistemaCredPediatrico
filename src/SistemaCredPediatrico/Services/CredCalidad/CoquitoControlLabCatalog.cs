namespace SistemaCredPediatrico.Services.CredCalidad;

/// <summary>
/// Valor LAB en 99382 / 99211 según COQUITO CRED pediátrico (SYMAD).
/// Grupo 1 año: 4 controles trimestrales — 12M (LAB 1), 15M (2), 18M (3), 21M (4).
/// </summary>
public static class CoquitoControlLabCatalog
{
    public static int? LabEsperado(int mesesEdad) => mesesEdad switch
    {
        // 1 año — 4 controles (coquito: 1AÑO, 1AÑO-3M, 1AÑO-6M, 1AÑO-9M)
        12 => 1,
        >= 13 and <= 15 => 2,
        >= 16 and <= 18 => 3,
        >= 19 and <= 23 => 4,
        // 2–4 años — 2 controles semestrales por año (LAB 1 y 2)
        >= 24 and <= 29 => 1,
        >= 30 and <= 35 => 2,
        >= 36 and <= 41 => 1,
        >= 42 and <= 47 => 2,
        >= 48 and <= 53 => 1,
        >= 54 and <= 59 => 2,
        _ => null
    };

    public static string? TextoEsperado(int mesesEdad)
    {
        var lab = LabEsperado(mesesEdad);
        if (lab == null) return null;

        var ventana = mesesEdad switch
        {
            12 => "1 año (12M) — 1.er control",
            >= 13 and <= 15 => "1 año 3 meses — 2.º control",
            >= 16 and <= 18 => "1 año 6 meses — 3.er control",
            >= 19 and <= 23 => "1 año 9 meses — 4.º control",
            >= 24 and <= 35 => "2 años — control semestral",
            >= 36 and <= 47 => "3 años — control semestral",
            >= 48 and <= 59 => "4 años — control semestral",
            _ => "1–4 años"
        };

        return $"LAB = {lab} ({ventana}, COQUITO)";
    }

    public static bool LabCoincide(string? labRegistrado, int mesesEdad)
    {
        var esperado = LabEsperado(mesesEdad);
        if (esperado == null) return true;
        return int.TryParse(labRegistrado?.Trim(), out var lab) && lab == esperado.Value;
    }
}
