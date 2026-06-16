namespace SistemaCredPediatrico.Models.ViewModels;

/// <summary>Alcance organizacional del usuario para filtrar IPRESS y mapeo HIS.</summary>
public class HisAlcance
{
    public string Rol { get; set; } = string.Empty;
    public int? IdRed { get; set; }
    public int? IdMicrored { get; set; }
    public int? IdIpress { get; set; }

    public bool EsSuperAdmin => Rol == "SuperAdmin";
    public bool EsInformatica => Rol == "Informatica";
    public bool PuedeCargarMaestros => EsSuperAdmin || EsInformatica;
    public bool PuedeImportar => EsSuperAdmin || EsInformatica;
}
