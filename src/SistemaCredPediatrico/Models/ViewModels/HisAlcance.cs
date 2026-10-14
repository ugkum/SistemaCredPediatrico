namespace SistemaCredPediatrico.Models.ViewModels;

/// <summary>Alcance organizacional del usuario para filtrar IPRESS y mapeo HIS.</summary>
public class HisAlcance
{
    public string Rol { get; set; } = string.Empty;
    public int? IdRed { get; set; }
    public int? IdMicrored { get; set; }
    public int? IdIpress { get; set; }

    /// <summary>Workspace aislado (rol Profesional).</summary>
    public int? IdWorkspace { get; set; }

    public bool EsSuperAdmin => Rol == "SuperAdmin";
    public bool EsInformatica => Rol == "Informatica";
    public bool EsProfesional => Rol == "Profesional";
    public bool EsEnterprise => Rol is "Enterprise" or "JefeRed" or "JefeMicrored" or "Enfermero" or "Tecnico" or "Informatica" or "ConsultaUgel";
    public bool UsaWorkspace => EsProfesional && IdWorkspace.HasValue;

    public bool PuedeCargarMaestros => EsSuperAdmin || EsInformatica;
    /// <summary>Profesional importa nominal en su workspace; Informática en modo enterprise.</summary>
    public bool PuedeImportar => EsSuperAdmin || EsInformatica || EsProfesional;
}
