namespace SistemaCredPediatrico.Services.Email;

public interface IEmailService
{
    Task<EmailResult> EnviarCredencialesAsync(string destinatario, string nombreCompleto, string passwordTemporal);
    Task<EmailResult> EnviarCodigoVerificacionAsync(string destinatario, string nombreCompleto, string codigo, string proposito);
}
