namespace SistemaCredPediatrico.Services.CredCalidad;

/// <summary>
/// Organización tipo SYMAD (Red Chota y otras DIRESA): módulos y bandas de edad COQUITO.
/// Referencia: hojas CRED, Vacunas, SupFe, Anemia, RN, Seguimiento, COD.
/// </summary>
public static class CoquitoModulosSymad
{
    public record Modulo(string Clave, string Etiqueta, string Descripcion);

    public static readonly Modulo[] Modulos =
    [
        new("rn", "RN", "Recién nacido — controles 0m, BCG/HVB, tamizajes"),
        new("cred_m1", "CRED <1 año", "99381 en 1,2,3,4,6,7,9M; visitas suplementación 5,8,10,11M"),
        new("cred_1_4", "CRED 1-4 años", "99382: 4 controles 1a (12,15,18,21M LAB 1-4); semestral 2-4a"),
        new("cred_5_11", "CRED 5-11 años", "Controles 99383"),
        new("vacunas", "Vacunas", "Esquema por edad — pestañas COQUITO"),
        new("supfe", "SupFe", "Suplementación hierro SF/PO 4-11m y TA"),
        new("anemia", "Anemia", "Tamizaje Hb y tratamiento D509"),
        new("cnv", "CNV", "Certificado nacido vivo — versión INTEGRAL"),
        new("errores", "Errores", "Observaciones de calidad en registro")
    ];

    public record BandaEdad(string Clave, string Etiqueta, int MesMin, int MesMax);

    /// <summary>Bandas alineadas a pestañas SYMAD / COD (0m … 11m, 1a, 1a_3m …).</summary>
    public static readonly BandaEdad[] BandasCredVacunas =
    [
        new("0m", "0 meses", 0, 0),
        new("1m", "1 mes", 1, 1),
        new("2m", "2 meses", 2, 2),
        new("3m", "3 meses", 3, 3),
        new("4m", "4 meses", 4, 4),
        new("5m", "5 meses", 5, 5),
        new("6m", "6 meses", 6, 6),
        new("7m", "7 meses", 7, 7),
        new("8m", "8 meses", 8, 8),
        new("9m", "9 meses", 9, 9),
        new("10m", "10 meses", 10, 10),
        new("11m", "11 meses", 11, 11),
        new("12m", "1 año", 12, 12),
        new("15m", "1a 3m", 13, 15),
        new("18m", "1a 6m", 16, 18),
        new("21m", "1a 9m", 19, 21),
        new("24m", "2 años", 22, 24),
        new("36m", "3 años", 25, 36),
        new("48m", "4 años", 37, 48),
        new("60m", "5 años", 49, 60),
        new("132m", "5-11 años", 61, 132)
    ];

    public static BandaEdad? BandaPorMeses(int meses) =>
        BandasCredVacunas.FirstOrDefault(b => meses >= b.MesMin && meses <= b.MesMax);
}
