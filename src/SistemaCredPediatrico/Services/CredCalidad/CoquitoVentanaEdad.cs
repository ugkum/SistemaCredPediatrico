namespace SistemaCredPediatrico.Services.CredCalidad;

/// <summary>
/// Ventanas de edad COQUITO para controles CRED (matriz seguimiento DIRESA).
/// Evita falsos EDAD cuando el niño está dentro del rango semestral/trimestral del control.
/// </summary>
public static class CoquitoVentanaEdad
{
    /// <summary>
    /// ¿La edad en meses cae en la ventana del control nominal (ej. 30M acepta 29–35M para 99382 LAB 2)?
    /// </summary>
    public static bool CoincideControlCred(int edadMeses, string codigoCred, string labControl, int edadMesesNominal)
    {
        foreach (var col in CoquitoControlCredCatalog.Columnas)
        {
            if (!CalidadCodigos.DxEq(col.CodigoCred, codigoCred))
                continue;
            if (col.Lab == null || !CalidadCodigos.DxEq(col.Lab, labControl))
                continue;
            if (!col.EdadMesesMin.HasValue || !col.EdadMesesMax.HasValue)
                continue;

            var centro = (col.EdadMesesMin.Value + col.EdadMesesMax.Value) / 2;
            if (centro != edadMesesNominal)
                continue;

            var min = col.EdadMesesMin.Value - 1;
            var max = col.EdadMesesMax.Value + 1;
            return edadMeses >= min && edadMeses <= max;
        }

        return edadMeses == edadMesesNominal;
    }

    public static bool EsEdadVisitaControl(CalidadFila f, string codigoCred, string labControl, int edadMesesNominal) =>
        CoincideControlCred(CoquitoEdadDiagnostico.EdadMeses(f), codigoCred, labControl, edadMesesNominal);

}
