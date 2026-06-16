using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Services.Email;

namespace SistemaCredPediatrico.Controllers.Api;

[ApiController]
[Route("api/cuenta")]
[Produces("application/json")]
public class CuentaApiController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEmailService _emailService;
    private readonly IVerificationCodeService _codigos;
    private readonly IWebHostEnvironment _env;
    private readonly EmailOptions _emailOptions;

    public CuentaApiController(
        UserManager<ApplicationUser> userManager,
        IEmailService emailService,
        IVerificationCodeService codigos,
        IWebHostEnvironment env,
        IOptions<EmailOptions> emailOptions)
    {
        _userManager = userManager;
        _emailService = emailService;
        _codigos = codigos;
        _env = env;
        _emailOptions = emailOptions.Value;
    }

    /// <summary>Envía código al correo del usuario autenticado.</summary>
    [Authorize]
    [HttpPost("solicitar-codigo")]
    public async Task<IActionResult> SolicitarCodigo()
    {
        try
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Unauthorized(new { error = "Sesión expirada. Vuelva a iniciar sesión." });

            if (string.IsNullOrWhiteSpace(user.Email))
                return BadRequest(new { error = "Su cuenta no tiene correo registrado." });

            var codigo = _codigos.Generar(user.Id, "cambio-clave");
            var envio = await _emailService.EnviarCodigoVerificacionAsync(
                user.Email, user.NombreCompleto, codigo, "cambiar su contraseña");

            if (!envio.Success)
            {
                if (_env.IsDevelopment() && !_emailOptions.Habilitado)
                {
                    return Ok(new
                    {
                        ok = true,
                        mensaje = $"Correo desactivado (desarrollo). Use este código: {codigo}",
                        codigoDesarrollo = codigo
                    });
                }

                return BadRequest(new
                {
                    error = envio.Message ?? "No se pudo enviar el código.",
                    ayuda = !_emailOptions.Habilitado
                        ? "Active Email:Habilitado en appsettings.json y configure SMTP."
                        : null
                });
            }

            return Ok(new
            {
                ok = true,
                mensaje = $"Código enviado a {OcultarEmail(user.Email)}. Válido 15 minutos."
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = $"Error al enviar código: {ex.Message}" });
        }
    }

    [Authorize]
    [HttpPost("cambiar-clave")]
    public async Task<IActionResult> CambiarClave([FromBody] CambiarClaveRequest req)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        if (string.IsNullOrWhiteSpace(req.Codigo))
            return BadRequest(new { error = "Ingrese el código recibido por correo." });
        if (string.IsNullOrWhiteSpace(req.NuevaClave) || req.NuevaClave.Length < 10)
            return BadRequest(new { error = "La nueva contraseña debe tener al menos 10 caracteres." });
        if (req.NuevaClave != req.ConfirmarClave)
            return BadRequest(new { error = "Las contraseñas no coinciden." });

        if (!_codigos.Validar(user.Id, "cambio-clave", req.Codigo))
            return BadRequest(new { error = "Código incorrecto o expirado." });

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var result = await _userManager.ResetPasswordAsync(user, token, req.NuevaClave);
        if (!result.Succeeded)
            return BadRequest(new { error = string.Join(" ", result.Errors.Select(e => e.Description)) });

        _codigos.Eliminar(user.Id, "cambio-clave");
        await _userManager.UpdateSecurityStampAsync(user);

        return Ok(new { ok = true, mensaje = "Contraseña actualizada correctamente.", redirectUrl = "/Home/Index" });
    }

    private static string OcultarEmail(string email)
    {
        var at = email.IndexOf('@');
        if (at <= 1) return email;
        return email[0] + "***" + email[(at - 1)..];
    }

    public class CambiarClaveRequest
    {
        public string Codigo { get; set; } = "";
        public string NuevaClave { get; set; } = "";
        public string ConfirmarClave { get; set; } = "";
    }
}
