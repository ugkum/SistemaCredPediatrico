using System.ComponentModel.DataAnnotations;

namespace SistemaCredPediatrico.Models.Domain.Fed;

public class FedPadronNino
{
    [Key]
    public int IdPadron { get; set; }
    public int IdImportacion { get; set; }
    public int NumeroFila { get; set; }

    public string? TipoDocumentoRaw { get; set; }
    public int? TipoDocumentoResuelto { get; set; }
    public string? NumeroDocumento { get; set; }
    public string? CodigoPadron { get; set; }
    public string? Cnv { get; set; }
    public string? Cui { get; set; }
    public string? Dni { get; set; }

    public string? ApellidoPaterno { get; set; }
    public string? ApellidoMaterno { get; set; }
    public string? Nombres { get; set; }
    public string? Sexo { get; set; }
    public DateTime? FechaNacimiento { get; set; }
    public string? EdadTexto { get; set; }

    public string? Ubigeo { get; set; }
    public string? Departamento { get; set; }
    public string? Provincia { get; set; }
    public string? Distrito { get; set; }
    public string? CodigoEess { get; set; }
    public string? NombreEess { get; set; }

    public int? TipoSeguro { get; set; }
    public int? EstadoRegistro { get; set; }
    public bool EsDenominadorFed { get; set; }

    public FedPadronImportacion Importacion { get; set; } = null!;
}
