namespace SistemaCredPediatrico.Models.ViewModels;

public class IndicadoresBucalDashboardVm
{
    public string Titulo { get; set; } = "Indicadores Salud Bucal";
    public string Subtitulo { get; set; } = "";
    public string Rol { get; set; } = "";
    public int Anio { get; set; }
    public int? Mes { get; set; }
    public string Agrupar { get; set; } = "mes";
    public bool TieneMetasConfiguradas { get; set; }
    public List<IndicadoresBucalGraficoVm> Graficos { get; set; } = [];
    public IndicadoresMaternoFiltrosVm Filtros { get; set; } = new();
}

public class IndicadoresBucalGraficoVm
{
    public string Id { get; set; } = "";
    public string Titulo { get; set; } = "";
    /// <summary>1ra2da = barras 1RA/2DA + % avance; metaEjec = Meta/Ejecutado + %</summary>
    public string Modo { get; set; } = "1ra2da";
    public List<IndicadoresBucalCategoriaVm> Categorias { get; set; } = [];
}

public class IndicadoresBucalCategoriaVm
{
    public string Etiqueta { get; set; } = "";
    public string Clave { get; set; } = "";
    public int Primera { get; set; }
    public int Segunda { get; set; }
    public decimal Pct { get; set; }
    /// <summary>Meta planificada del Excel (cuando existe).</summary>
    public int? MetaPlanificada { get; set; }
    public decimal? PctMeta { get; set; }
}
