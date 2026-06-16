namespace SistemaCredPediatrico.Models.ViewModels;

public class CrearUsuarioResult
{
    public bool Ok { get; init; }
    public string Error { get; init; } = "";
    public bool CorreoEnviado { get; init; }
    public string? AvisoCorreo { get; init; }
    /// <summary>Solo cuando no se pudo enviar el correo — para que el creador comunique la clave manualmente.</summary>
    public string? PasswordTemporal { get; init; }
}
