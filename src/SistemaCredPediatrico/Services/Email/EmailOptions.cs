namespace SistemaCredPediatrico.Services.Email;

public class EmailOptions
{
    public const string SectionName = "Email";

    public bool Habilitado { get; set; }
    public string SmtpHost { get; set; } = "smtp.gmail.com";
    public int SmtpPort { get; set; } = 587;
    public bool UseSsl { get; set; } = true;
    public string Usuario { get; set; } = "";
    public string Clave { get; set; } = "";
    public string Remitente { get; set; } = "noreply@ugkum-innova.pe";
    public string NombreRemitente { get; set; } = "CRED UGKUM INNOVA";
    /// <summary>URL base del sistema (ej. https://cred.ugkum.pe) para enlaces en correos.</summary>
    public string BaseUrl { get; set; } = "https://localhost:7001";
}
