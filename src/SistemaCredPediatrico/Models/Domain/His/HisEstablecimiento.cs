using System.ComponentModel.DataAnnotations;
using SistemaCredPediatrico.Models.Domain;

namespace SistemaCredPediatrico.Models.Domain.His;

public class HisEstablecimiento
{
    [Key]
    public int IdEstablecimientoHis { get; set; }

    [StringLength(20)]
    public string? CodigoRenipress { get; set; }

    [StringLength(300)]
    public string? Nombre { get; set; }

    [StringLength(6)]
    public string? Ubigeo { get; set; }

    [StringLength(50)]
    public string? Disa { get; set; }

    [StringLength(100)]
    public string? Red { get; set; }

    [StringLength(100)]
    public string? MicroRed { get; set; }

    [StringLength(20)]
    public string? CodigoUnico { get; set; }

    [StringLength(50)]
    public string? Departamento { get; set; }

    [StringLength(50)]
    public string? Provincia { get; set; }

    [StringLength(50)]
    public string? Distrito { get; set; }

    [StringLength(80)]
    public string? Categoria { get; set; }

    public int? IdIpress { get; set; }
    public virtual Ipress? Ipress { get; set; }
}
