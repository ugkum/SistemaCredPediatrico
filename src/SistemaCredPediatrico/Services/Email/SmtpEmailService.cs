using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;
using SistemaCredPediatrico.Helpers;

namespace SistemaCredPediatrico.Services.Email;

public class SmtpEmailService : IEmailService
{
    private readonly EmailOptions _options;
    private readonly ILogger<SmtpEmailService> _logger;

    public SmtpEmailService(IOptions<EmailOptions> options, ILogger<SmtpEmailService> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public Task<EmailResult> EnviarCredencialesAsync(string destinatario, string nombreCompleto, string passwordTemporal)
    {
        var loginUrl = $"{_options.BaseUrl.TrimEnd('/')}/Account/Login";
        var html = $@"
<h2>Bienvenido a {AppBranding.NombreSistema}</h2>
<p>Hola <strong>{WebUtility.HtmlEncode(nombreCompleto)}</strong>,</p>
<p>Se creó su cuenta. Use estos datos para ingresar:</p>
<ul>
  <li><strong>Correo:</strong> {WebUtility.HtmlEncode(destinatario)}</li>
  <li><strong>Contraseña temporal:</strong> {WebUtility.HtmlEncode(passwordTemporal)}</li>
</ul>
<p><a href=""{loginUrl}"">Iniciar sesión</a></p>
<p>Por seguridad, cambie su contraseña después del primer acceso (menú usuario → Cambiar contraseña).</p>
<p style=""color:#666;font-size:12px"">{AppBranding.Empresa} · No responda a este correo automático.</p>";

        return EnviarAsync(destinatario, $"Acceso a {AppBranding.NombreSistema}", html);
    }

    public Task<EmailResult> EnviarCodigoVerificacionAsync(
        string destinatario, string nombreCompleto, string codigo, string proposito)
    {
        var html = $@"
<h2>Código de verificación</h2>
<p>Hola <strong>{WebUtility.HtmlEncode(nombreCompleto)}</strong>,</p>
<p>Su código para <strong>{WebUtility.HtmlEncode(proposito)}</strong> es:</p>
<p style=""font-size:28px;font-weight:bold;letter-spacing:4px"">{WebUtility.HtmlEncode(codigo)}</p>
<p>Válido por 15 minutos. Si no solicitó esto, ignore el mensaje.</p>
<p style=""color:#666;font-size:12px"">{AppBranding.Empresa}</p>";

        return EnviarAsync(destinatario, $"{AppBranding.NombreSistema} — código de verificación", html);
    }

    private async Task<EmailResult> EnviarAsync(string destinatario, string subject, string htmlBody)
    {
        if (!EmailValidator.EsValido(destinatario))
            return EmailResult.Invalid("El correo electrónico no tiene un formato válido.");

        if (!_options.Habilitado)
        {
            _logger.LogWarning("Correo no enviado (Email:Habilitado=false) → {Destinatario}: {Asunto}", destinatario, subject);
            return EmailResult.Fail("Servicio de correo desactivado en el servidor.");
        }

        if (string.IsNullOrWhiteSpace(_options.SmtpHost) || string.IsNullOrWhiteSpace(_options.Remitente))
            return EmailResult.Fail("SMTP no configurado (SmtpHost / Remitente).");

        try
        {
            using var message = new MailMessage
            {
                From = new MailAddress(_options.Remitente, _options.NombreRemitente),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };
            message.To.Add(EmailValidator.Normalizar(destinatario));

            using var client = new SmtpClient(_options.SmtpHost, _options.SmtpPort)
            {
                EnableSsl = _options.UseSsl,
                DeliveryMethod = SmtpDeliveryMethod.Network
            };

            if (!string.IsNullOrWhiteSpace(_options.Usuario))
                client.Credentials = new NetworkCredential(_options.Usuario, _options.Clave);

            await client.SendMailAsync(message);
            _logger.LogInformation("Correo enviado a {Destinatario}", destinatario);
            return EmailResult.Ok();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al enviar correo a {Destinatario}", destinatario);
            return EmailResult.Fail($"No se pudo enviar el correo: {ex.Message}");
        }
    }
}
