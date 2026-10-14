namespace SistemaCredPediatrico.Helpers;

/// <summary>Columnas equivalentes a SP_ARCHIVO_PLANO / T_CONSOLIDADO_NUEVA_TRAMA_HISMINSA.</summary>
public static class ArchivoPlanoSpColumns
{
    public static readonly string[] Headers =
    {
        "Id_Cita",
        "AÑO",
        "Mes",
        "Dia",
        "Departamento",
        "Provincia",
        "Distrito",
        "MicroRed",
        "Establecimiento",
        "Tipo Doc.",
        "N° Documento",
        "Historia Clínica",
        "Apellidos y Nombres Paciente",
        "Género",
        "Etnia",
        "Fecha Nacimiento",
        "Tipo_Edad",
        "Edad_Reg",
        "Edad en Años",
        "Edad en Meses",
        "Edad en Días",
        "Grupo Etáreo",
        "Fecha Atencion",
        "Lote",
        "Hoja",
        "Registro",
        "Ficha_Familiar",
        "Descripcion_Ups",
        "Código Diagnóstico",
        "Descripcion_Item",
        "Id_Correlativo_Item",
        "Tipo Diagnóstico",
        "Lab",
        "Otra Condición",
        "Fecha Última Regla",
        "Semanas de Gestación",
        "Talla",
        "Peso",
        "Hgb.",
        "Perímetro Abdominal",
        "Perímetro Cefálico",
        "Condición en el Establecimiento",
        "Condición en el Servicio",
        "Fecha Registro",
        "Fecha Modificación",
        "Apellidos y Nombres Personal",
        "Profesión Personal",
        "Condición Personal",
        "Apellidos y Nombres Registrador"
    };

    /// <summary>Misma lógica CASE del SP ARCHIVO_PLANO.</summary>
    public static string GrupoEtareo(string tipoEdad, int edadReg)
    {
        var t = string.IsNullOrWhiteSpace(tipoEdad) ? "M" : tipoEdad.Trim().ToUpperInvariant();
        return t switch
        {
            "D" when edadReg is >= 1 and <= 29 => "01 A 29 DÍAS",
            "M" when edadReg is >= 1 and <= 11 => "01 A 11 MESES",
            "A" when edadReg is >= 1 and <= 4 => "01 A 04 AÑOS",
            "A" when edadReg is >= 5 and <= 11 => "05 A 11 AÑOS",
            "A" when edadReg is >= 12 and <= 17 => "12 A 17 AÑOS",
            "A" when edadReg is >= 18 and <= 29 => "18 A 29 AÑOS",
            "A" when edadReg is >= 30 and <= 59 => "30 A 59 AÑOS",
            "A" when edadReg > 59 => "60 AÑOS A MÁS",
            _ => ""
        };
    }
}
