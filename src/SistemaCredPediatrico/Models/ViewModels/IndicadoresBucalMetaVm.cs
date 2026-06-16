namespace SistemaCredPediatrico.Models.ViewModels;

public class IndicadoresBucalMetaVm
{
    public int Id { get; set; }
    public int Anio { get; set; }
    public string IdIndicador { get; set; } = "";
    public string IdMeta { get; set; } = "";
    public string ClaveGrafico { get; set; } = "";
    public string ClaveCategoria { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public int ValorMeta { get; set; }
    public string? IndicadorTitulo { get; set; }
}

public class IndicadoresBucalMetaImportResultVm
{
    public int Anio { get; set; }
    public int Insertadas { get; set; }
    public int Actualizadas { get; set; }
    public int Omitidas { get; set; }
    public List<string> Advertencias { get; set; } = [];
}

public class IndicadoresBucalMetaGuardarVm
{
    public int Anio { get; set; }
    public List<IndicadoresBucalMetaItemGuardarVm> Items { get; set; } = [];
}

public class IndicadoresBucalMetaItemGuardarVm
{
    public string IdMeta { get; set; } = "";
    public int ValorMeta { get; set; }
}
