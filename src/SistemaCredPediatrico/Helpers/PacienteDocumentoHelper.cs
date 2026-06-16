using System.Text.RegularExpressions;
using SistemaCredPediatrico.Models.Domain;

namespace SistemaCredPediatrico.Helpers;

public static class PacienteDocumentoHelper
{
    public static string? ValidarNumeroDocumento(int idTipoDocumento, string? numero)
    {
        if (idTipoDocumento == TipoDocumento.IdSinDocumento)
            return null;

        if (string.IsNullOrWhiteSpace(numero))
            return "El número de documento es obligatorio.";

        numero = numero.Trim().ToUpper();

        return idTipoDocumento switch
        {
            1 when !Regex.IsMatch(numero, @"^\d{8}$") =>
                "El DNI debe tener exactamente 8 dígitos numéricos.",
            2 when !Regex.IsMatch(numero, @"^[A-Z0-9]{9,12}$") =>
                "El CE debe tener entre 9 y 12 caracteres alfanuméricos.",
            3 when numero.Length < 5 || numero.Length > 20 =>
                "El pasaporte debe tener entre 5 y 20 caracteres.",
            4 when numero.Length < 5 || numero.Length > 20 =>
                "El documento extranjero debe tener entre 5 y 20 caracteres.",
            6 when !Regex.IsMatch(numero, @"^\d{8,12}$") =>
                "El CNV debe tener entre 8 y 12 dígitos numéricos.",
            _ => null
        };
    }
}
