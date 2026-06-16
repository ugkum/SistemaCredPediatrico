using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain.Fed;
using SistemaCredPediatrico.Models.Domain.His;

namespace SistemaCredPediatrico.Services.Fed;

internal static class FedIdentityHelper
{
    public static string ClaveIdentidad(string? apPat, string? apMat, string? nombres, DateTime? fnac)
    {
        if (fnac == null) return "";
        var ap = TextSanitizer.MayusculasInvariantes(apPat);
        var am = TextSanitizer.MayusculasInvariantes(apMat);
        var no = TextSanitizer.MayusculasInvariantes(nombres);
        if (string.IsNullOrEmpty(ap) && string.IsNullOrEmpty(am) && string.IsNullOrEmpty(no))
            return "";
        return $"{ap}|{am}|{no}|{fnac.Value:yyyyMMdd}";
    }

    public static string ClavePadron(FedPadronNino n) =>
        ClaveIdentidad(n.ApellidoPaterno, n.ApellidoMaterno, n.Nombres, n.FechaNacimiento);

    public static string ClaveHis(HisPacienteStaging p) =>
        ClaveIdentidad(p.ApellidoPaterno, p.ApellidoMaterno, p.Nombres, p.FechaNacimiento);

    public static bool DocumentoVacio(string? doc) =>
        string.IsNullOrWhiteSpace(doc) || doc.Trim() is "" or "0" or "-" or "—";

    public static bool HisTieneDni(HisPacienteStaging p) =>
        p.IdTipoDocumento == 1 && !DocumentoVacio(p.NumeroDocumento);

    public static bool PadronTieneDni(FedPadronNino n) =>
        n.TipoDocumentoResuelto == 1 && !DocumentoVacio(n.Dni ?? n.NumeroDocumento);

    public static string NombreHis(HisPacienteStaging p) =>
        TextSanitizer.Persona(p.ApellidoPaterno, p.ApellidoMaterno, p.Nombres);

    public static string NombrePadron(FedPadronNino n) =>
        TextSanitizer.Persona(n.ApellidoPaterno, n.ApellidoMaterno, n.Nombres);
}
