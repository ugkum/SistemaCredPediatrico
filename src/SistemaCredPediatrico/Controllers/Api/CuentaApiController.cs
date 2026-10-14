using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.Domain.Saas;
using SistemaCredPediatrico.Respositories.Abstract;
using SistemaCredPediatrico.Services.Email;
using SistemaCredPediatrico.Services.Interfaces;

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
    private readonly IWorkspaceService _workspaceService;
    private readonly IOrganizacionService _organizacion;
    private readonly DatabaseContext _context;

    public CuentaApiController(
        UserManager<ApplicationUser> userManager,
        IEmailService emailService,
        IVerificationCodeService codigos,
        IWebHostEnvironment env,
        IOptions<EmailOptions> emailOptions,
        IWorkspaceService workspaceService,
        IOrganizacionService organizacion,
        DatabaseContext context)
    {
        _userManager = userManager;
        _emailService = emailService;
        _codigos = codigos;
        _env = env;
        _emailOptions = emailOptions.Value;
        _workspaceService = workspaceService;
        _organizacion = organizacion;
        _context = context;
    }

    /// <summary>Registro self-service — plan Profesional con workspace aislado.</summary>
    [AllowAnonymous]
    [HttpPost("registro-profesional")]
    public async Task<IActionResult> RegistroProfesional([FromBody] RegistroProfesionalRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Email) || string.IsNullOrWhiteSpace(req.Clave))
            return BadRequest(new { error = "Correo y contraseña son obligatorios." });
        if (req.Clave.Length < 10)
            return BadRequest(new { error = "La contraseña debe tener al menos 10 caracteres." });
        if (string.IsNullOrWhiteSpace(req.Nombre) || string.IsNullOrWhiteSpace(req.Apellido))
            return BadRequest(new { error = "Nombre y apellido son obligatorios." });
        if (string.IsNullOrWhiteSpace(req.Dni) || req.Dni.Length < 8)
            return BadRequest(new { error = "DNI inválido." });

        var email = req.Email.Trim().ToLowerInvariant();
        if (await _userManager.FindByEmailAsync(email) != null)
            return BadRequest(new { error = "Ya existe una cuenta con ese correo." });

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            Nombre = req.Nombre.Trim(),
            Apellido = req.Apellido.Trim(),
            Dni = req.Dni.Trim(),
            IdRed = req.IdRed,
            IdMicrored = req.IdMicrored,
            IdIpress = req.IdIpress,
            Activo = true,
            FechaRegistro = DateTime.Now
        };

        var create = await _userManager.CreateAsync(user, req.Clave);
        if (!create.Succeeded)
            return BadRequest(new { error = string.Join(" ", create.Errors.Select(e => e.Description)) });

        await _userManager.AddToRoleAsync(user, "Profesional");

        var ws = await _workspaceService.CrearParaProfesionalAsync(
            user, req.NombreWorkspace, req.IdRed, req.IdMicrored, req.IdIpress);

        user.IdWorkspace = ws.IdWorkspace;
        await _userManager.UpdateAsync(user);

        return Ok(new
        {
            ok = true,
            mensaje = "Cuenta Profesional creada. Inicie sesión para cargar su nominal.",
            idWorkspace = ws.IdWorkspace,
            redirectUrl = "/Account/Login"
        });
    }

    /// <summary>Registro self-service — plan Enterprise (red + administrador).</summary>
    [AllowAnonymous]
    [HttpPost("registro-enterprise")]
    public async Task<IActionResult> RegistroEnterprise([FromBody] RegistroEnterpriseRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Email) || string.IsNullOrWhiteSpace(req.Clave))
            return BadRequest(new { error = "Correo y contraseña son obligatorios." });
        if (req.Clave.Length < 10)
            return BadRequest(new { error = "La contraseña debe tener al menos 10 caracteres." });
        if (string.IsNullOrWhiteSpace(req.Nombre) || string.IsNullOrWhiteSpace(req.Apellido))
            return BadRequest(new { error = "Nombre y apellido son obligatorios." });
        if (string.IsNullOrWhiteSpace(req.Dni) || req.Dni.Length < 8)
            return BadRequest(new { error = "DNI inválido." });
        if (string.IsNullOrWhiteSpace(req.NombreRed) || string.IsNullOrWhiteSpace(req.Diresa) || string.IsNullOrWhiteSpace(req.Region))
            return BadRequest(new { error = "Nombre de red, DIRESA y región son obligatorios." });

        var email = req.Email.Trim().ToLowerInvariant();
        if (await _userManager.FindByEmailAsync(email) != null)
            return BadRequest(new { error = "Ya existe una cuenta con ese correo." });

        var red = new Red
        {
            Nombre = req.NombreRed.Trim(),
            Diresa = req.Diresa.Trim(),
            Region = req.Region.Trim(),
            Provincia = string.IsNullOrWhiteSpace(req.Provincia) ? req.Region.Trim() : req.Provincia.Trim(),
            Distrito = string.IsNullOrWhiteSpace(req.Distrito) ? "—" : req.Distrito.Trim(),
            Pais = "Perú",
            Activo = true,
            FechaRegistro = DateTime.Now
        };

        if (!await _organizacion.CrearRedAsync(red))
            return BadRequest(new { error = "No se pudo crear la organización. Intente con otro nombre." });

        _context.RedSuscripciones.Add(new RedSuscripcion
        {
            IdRed = red.IdRed,
            Plan = "Enterprise",
            Estado = "Prueba",
            EsGratis = true,
            FechaInicio = DateTime.Today,
            FechaFin = DateTime.Today.AddDays(30),
            MontoMensual = 0,
            Moneda = "PEN",
            Notas = "Self-service — 30 días de prueba Enterprise.",
            FechaActualizacion = DateTime.Now
        });
        await _context.SaveChangesAsync();

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            Nombre = req.Nombre.Trim(),
            Apellido = req.Apellido.Trim(),
            Dni = req.Dni.Trim(),
            IdRed = red.IdRed,
            Activo = true,
            FechaRegistro = DateTime.Now
        };

        var create = await _userManager.CreateAsync(user, req.Clave);
        if (!create.Succeeded)
        {
            var sub = await _context.RedSuscripciones.FindAsync(red.IdRed);
            if (sub != null) _context.RedSuscripciones.Remove(sub);
            var redEnt = await _context.Redes.FindAsync(red.IdRed);
            if (redEnt != null) _context.Redes.Remove(redEnt);
            await _context.SaveChangesAsync();
            return BadRequest(new { error = string.Join(" ", create.Errors.Select(e => e.Description)) });
        }

        await _userManager.AddToRoleAsync(user, "Enterprise");

        return Ok(new
        {
            ok = true,
            mensaje = "Organización Enterprise creada. Configure microredes e importe nominal.",
            idRed = red.IdRed,
            redirectUrl = "/Account/Login"
        });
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

    public class RegistroProfesionalRequest
    {
        public string Email { get; set; } = "";
        public string Clave { get; set; } = "";
        public string Nombre { get; set; } = "";
        public string Apellido { get; set; } = "";
        public string Dni { get; set; } = "";
        public string? NombreWorkspace { get; set; }
        public int? IdRed { get; set; }
        public int? IdMicrored { get; set; }
        public int? IdIpress { get; set; }
    }

    public class RegistroEnterpriseRequest
    {
        public string Email { get; set; } = "";
        public string Clave { get; set; } = "";
        public string Nombre { get; set; } = "";
        public string Apellido { get; set; } = "";
        public string Dni { get; set; } = "";
        public string NombreRed { get; set; } = "";
        public string Diresa { get; set; } = "";
        public string Region { get; set; } = "";
        public string? Provincia { get; set; }
        public string? Distrito { get; set; }
    }
}
