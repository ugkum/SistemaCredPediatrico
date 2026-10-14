namespace SistemaCredPediatrico.Services.CredCalidad;

using SistemaCredPediatrico.Helpers;

/// <summary>Texto de edad al estilo COQUITO — prioriza campos HIS (Tipo_Edad + desglose).</summary>
public static class CoquitoEdadFormato
{
    public static string TextoAtencion(CalidadFila f)
    {
        var tipo = NormalizarTipo(f.TipoEdad);

        if (tipo == "D")
        {
            if (f.EdadAnio > 0 || f.EdadMes > 0)
                return $"{f.EdadReg} día(s) ({FormatearDesglose(f.EdadAnio, f.EdadMes, f.EdadDia)})";
            return f.EdadReg == 1 ? "1 día" : $"{f.EdadReg} días";
        }

        if (tipo == "A")
        {
            if (f.EdadMes > 0 || f.EdadDia > 0)
            {
                var meses = f.EdadAnio * 12 + f.EdadMes;
                return TextoDesdeMeses(meses, incluirCodigoMeses: true);
            }

            return f.EdadReg == 1 ? "1 año" : $"{f.EdadReg} años";
        }

        var mesesM = MesesDesdeHis(f);
        if (mesesM >= 12)
            return TextoDesdeMeses(mesesM, incluirCodigoMeses: true);

        return mesesM switch
        {
            0 => "0 meses",
            1 => "1 mes",
            _ => $"{mesesM} meses"
        };
    }

    public static string TextoDesdeMeses(int meses, bool incluirCodigoMeses = true)
    {
        if (meses < 12)
        {
            var corto = meses switch
            {
                0 => "0 meses",
                1 => "1 mes",
                _ => $"{meses} meses"
            };
            return incluirCodigoMeses ? $"{corto} ({meses}M)" : corto;
        }

        var largo = FormatearAniosMeses(meses, incluirCodigoMeses: false);
        return incluirCodigoMeses ? $"{largo} ({meses}M)" : largo;
    }

    public static string EtiquetaVisitaCred(int edadMesesNominal) =>
        edadMesesNominal switch
        {
            12 => "1 año (12M)",
            15 => "1 año 3 meses (15M)",
            16 => "1 año 4 meses (16M)",
            17 => "1 año 5 meses (17M)",
            18 => "1 año 6 meses (18M)",
            19 => "1 año 7 meses (19M)",
            20 => "1 año 8 meses (20M)",
            21 => "1 año 9 meses (21M)",
            24 => "2 años (24M)",
            25 => "2 años 1 mes (25M)",
            26 => "2 años 2 meses (26M)",
            27 => "2 años 3 meses (27M)",
            28 => "2 años 4 meses (28M)",
            29 => "2 años 5 meses (29M)",
            30 => "2 años 6 meses (30M)",
            36 => "3 años (36M)",
            42 => "3 años 6 meses (42M)",
            48 => "4 años (48M)",
            54 => "4 años 6 meses (54M)",
            60 => "5 años (60M)",
            _ when edadMesesNominal < 12 => $"{edadMesesNominal} mes(es)",
            _ => TextoDesdeMeses(edadMesesNominal, incluirCodigoMeses: true)
        };

    internal static int MesesDesdeHis(CalidadFila f) =>
        CoquitoEdadDiagnostico.EdadMeses(f);

    private static string FormatearAniosMeses(int meses, bool incluirCodigoMeses)
    {
        var anios = meses / 12;
        var resto = meses % 12;
        string texto;
        if (resto == 0)
            texto = anios == 1 ? "1 año" : $"{anios} años";
        else if (anios == 1)
            texto = resto == 1 ? "1 año 1 mes" : $"1 año {resto} meses";
        else
            texto = resto == 1 ? $"{anios} años 1 mes" : $"{anios} años {resto} meses";

        return incluirCodigoMeses ? $"{texto} ({meses}M)" : texto;
    }

    private static string FormatearDesglose(int anio, int mes, int dia)
    {
        var partes = new List<string>();
        if (anio > 0) partes.Add(anio == 1 ? "1a" : $"{anio}a");
        if (mes > 0) partes.Add($"{mes}m");
        if (dia > 0) partes.Add($"{dia}d");
        return partes.Count > 0 ? string.Join(" ", partes) : "0d";
    }

    private static string NormalizarTipo(string? tipo) =>
        (tipo ?? "M").Trim().ToUpperInvariant();
}
