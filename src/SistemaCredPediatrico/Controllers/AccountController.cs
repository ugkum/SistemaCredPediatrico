using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Services.Interfaces;
using SistemaCredPediatrico.Services.Security;

namespace SistemaCredPediatrico.Controllers;

public class AccountController : Controller
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IRedLicenciaService _licencias;
    private readonly GoogleAuthOptions _googleAuth;

    public AccountController(
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager,
        IRedLicenciaService licencias,
        IOptions<GoogleAuthOptions> googleAuth)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _licencias = licencias;
        _googleAuth = googleAuth.Value;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null, string? error = null)
    {
        if (error == "google_timeout")
        {
            TempData["AuthError"] =
                "La conexión con Google tardó demasiado (red lenta o firewall). Pruebe otra red Wi‑Fi/datos o use correo y contraseña.";
        }
        else if (error == "google")
        {
            TempData["AuthError"] = "No se pudo completar el inicio con Google. Intente de nuevo.";
        }

        ConfigurarVistaAuth(returnUrl);
        return View();
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Registro()
    {
        ConfigurarVistaAuth();
        return View();
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult RegistroProfesional()
    {
        ConfigurarVistaAuth(returnUrl: "/Account/RegistroProfesional");
        return View();
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult RegistroEnterprise()
    {
        ConfigurarVistaAuth(returnUrl: "/Account/RegistroEnterprise");
        return View();
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ConfigurarVistaAuth(returnUrl);

        if (!ModelState.IsValid) return View(model);

        var result = await _signInManager.PasswordSignInAsync(
            model.Email, model.Password,
            model.RecordarMe, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            var redirect = await CompletarInicioSesionAsync(model.Email, returnUrl);
            if (redirect != null) return redirect;
        }

        if (result.IsLockedOut)
        {
            ModelState.AddModelError("",
                "Cuenta bloqueada por múltiples intentos. Intente en 5 minutos.");
            return View(model);
        }

        ModelState.AddModelError("",
            "Correo o contraseña incorrectos.");
        return View(model);
    }

    /// <summary>Inicio de sesión con Google (Gmail).</summary>
    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth")]
    public IActionResult ExternalLogin(string provider, string? returnUrl = null)
    {
        if (!_googleAuth.EstaConfigurado)
        {
            TempData["AuthError"] = "Inicio con Google no está configurado en el servidor.";
            return RedirectToAction(nameof(Login));
        }

        var redirectUrl = Url.Action(nameof(ExternalLoginCallback), "Account", new { returnUrl });
        var properties = _signInManager.ConfigureExternalAuthenticationProperties(provider, redirectUrl);
        return Challenge(properties, provider);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> ExternalLoginCallback(string? returnUrl = null, string? remoteError = null)
    {
        ViewBag.GoogleLoginEnabled = _googleAuth.EstaConfigurado;

        if (!string.IsNullOrEmpty(remoteError))
        {
            TempData["AuthError"] = "No se pudo completar el inicio con Google. Intente de nuevo.";
            return RedirectToAction(nameof(Login));
        }

        var info = await _signInManager.GetExternalLoginInfoAsync();
        if (info == null)
        {
            TempData["AuthError"] = "Sesión de Google expirada. Vuelva a intentar.";
            return RedirectToAction(nameof(Login));
        }

        var signInResult = await _signInManager.ExternalLoginSignInAsync(
            info.LoginProvider, info.ProviderKey, isPersistent: false, bypassTwoFactor: true);

        if (signInResult.Succeeded)
        {
            var emailExistente = info.Principal.FindFirstValue(ClaimTypes.Email);
            if (!string.IsNullOrWhiteSpace(emailExistente))
            {
                var redirect = await CompletarInicioSesionAsync(emailExistente, returnUrl, desdeExterno: true);
                if (redirect != null) return redirect;
            }

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);
            return RedirectToAction("Index", "Home");
        }

        if (signInResult.IsLockedOut)
        {
            TempData["AuthError"] = "Cuenta bloqueada. Intente en 5 minutos.";
            return RedirectToAction(nameof(Login));
        }

        var email = info.Principal.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrWhiteSpace(email))
        {
            TempData["AuthError"] = "Google no compartió su correo. Use correo y contraseña o otro Gmail.";
            return RedirectToAction(nameof(Login));
        }

        var user = await _userManager.FindByEmailAsync(email);
        if (user != null)
        {
            if (!user.Activo)
            {
                TempData["AuthError"] = "Su cuenta está desactivada. Contacte al administrador de su red.";
                return RedirectToAction(nameof(Login));
            }

            var addLogin = await _userManager.AddLoginAsync(user, info);
            if (!addLogin.Succeeded)
            {
                TempData["AuthError"] = "No se pudo vincular Google a su cuenta. Use correo y contraseña.";
                return RedirectToAction(nameof(Login));
            }

            await _signInManager.SignInAsync(user, isPersistent: false);
            var redirectVinculado = await CompletarInicioSesionAsync(email, returnUrl, desdeExterno: true);
            if (redirectVinculado != null) return redirectVinculado;

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);
            return RedirectToAction("Index", "Home");
        }

        TempData["GoogleEmail"] = email;
        TempData["GoogleNombre"] = info.Principal.FindFirstValue(ClaimTypes.GivenName)
            ?? info.Principal.FindFirstValue(ClaimTypes.Name);
        TempData["AuthInfo"] = "Complete su registro con el correo de Google.";

        if (!string.IsNullOrEmpty(returnUrl) &&
            (returnUrl.Contains("RegistroProfesional", StringComparison.OrdinalIgnoreCase) ||
             returnUrl.Contains("RegistroEnterprise", StringComparison.OrdinalIgnoreCase)))
            return Redirect(returnUrl);

        TempData["AuthInfo"] = "No hay cuenta con ese Gmail. Elija un plan para registrarse.";
        return RedirectToAction(nameof(Registro));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Login");
    }

    [AllowAnonymous]
    public IActionResult AccesoDenegado() => View();

    [Authorize]
    public IActionResult ServicioSuspendido() => View();

    [Authorize]
    [HttpGet]
    public IActionResult CambiarClave() => View();

    /// <summary>Validaciones post-login: activo + licencia SaaS.</summary>
    private async Task<IActionResult?> CompletarInicioSesionAsync(
        string email, string? returnUrl, bool desdeExterno = false)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user != null && !user.Activo)
        {
            await _signInManager.SignOutAsync();
            var msg = "Su cuenta está desactivada. Contacte al administrador de su red.";
            if (desdeExterno)
            {
                TempData["AuthError"] = msg;
                return RedirectToAction(nameof(Login));
            }

            ModelState.AddModelError("", msg);
            return View("Login", new LoginViewModel { Email = email });
        }

        if (user != null)
        {
            var roles = await _userManager.GetRolesAsync(user);
            var rol = roles.FirstOrDefault();
            var licencia = await _licencias.EvaluarAccesoAsync(user, rol);
            if (!licencia.PuedeAcceder)
            {
                if (licencia.RequiereRenovacion)
                {
                    if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                        return Redirect(returnUrl);
                    return RedirectToAction("Index", "RenovarLicencia");
                }

                await _signInManager.SignOutAsync();
                var msgLic = licencia.MensajeBloqueo ?? "Licencia de red no vigente.";
                if (desdeExterno)
                {
                    TempData["AuthError"] = msgLic;
                    return RedirectToAction(nameof(Login));
                }

                ModelState.AddModelError("", msgLic);
                return View("Login", new LoginViewModel { Email = email });
            }
        }

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Index", "Home");
    }

    private void ConfigurarVistaAuth(string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl ?? "";
        ViewBag.GoogleLoginEnabled = _googleAuth.EstaConfigurado;
        ViewBag.GoogleEmail = TempData.Peek("GoogleEmail")?.ToString() ?? "";
        ViewBag.GoogleNombre = TempData.Peek("GoogleNombre")?.ToString() ?? "";
        ViewBag.AuthInfo = TempData.Peek("AuthInfo")?.ToString() ?? "";
    }
}
