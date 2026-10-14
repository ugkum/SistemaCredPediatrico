using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Controllers.Api;

[ApiController]
[Route("api/gestion/organizacion")]
[Authorize(Roles = "SuperAdmin,JefeRed")]
public class GestionOrganizacionApiController : ControllerBase
{
    private readonly IOrganizacionService _orgService;
    private readonly UserManager<ApplicationUser> _userManager;

    public GestionOrganizacionApiController(
        IOrganizacionService orgService,
        UserManager<ApplicationUser> userManager)
    {
        _orgService = orgService;
        _userManager = userManager;
    }

    [HttpGet("contexto")]
    public async Task<IActionResult> Contexto()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var roles = await _userManager.GetRolesAsync(user);
        var rol = roles.FirstOrDefault() ?? "";
        var idRedAlcance = rol == "JefeRed" ? user.IdRed : null;

        var redes = await _orgService.ListarRedesOpcionesAsync(idRedAlcance);

        return Ok(new
        {
            rol,
            esSuperAdmin = rol == "SuperAdmin",
            idRedAlcance,
            redes = redes.Select(r => new { id = r.IdRed, nombre = r.Nombre }),
            urls = new
            {
                crearRed = "/Organizacion/CrearRed",
                crearMicrored = "/Organizacion/CrearMicrored",
                crearIpress = "/Organizacion/CrearIpress"
            }
        });
    }

    [HttpGet("redes")]
    public async Task<IActionResult> Redes(int pagina = 1, int tamano = 12, string? q = null)
    {
        var alcance = await ObtenerAlcanceRedAsync();
        return Ok(await _orgService.ListarRedesPaginadoAsync(alcance, pagina, tamano, q));
    }

    [HttpGet("microredes")]
    public async Task<IActionResult> Microredes(
        int pagina = 1, int tamano = 15, int? idRed = null, string? q = null)
    {
        var alcance = await ObtenerAlcanceRedAsync();
        return Ok(await _orgService.ListarMicroredesPaginadoAsync(alcance, idRed, pagina, tamano, q));
    }

    [HttpGet("ipress")]
    public async Task<IActionResult> Ipress(
        int pagina = 1, int tamano = 15, int? idMicrored = null, string? q = null)
    {
        var alcance = await ObtenerAlcanceRedAsync();
        return Ok(await _orgService.ListarIpressPaginadoAsync(alcance, idMicrored, pagina, tamano, q));
    }

    [HttpGet("microredes-opciones")]
    public async Task<IActionResult> MicroredesOpciones(int? idRed = null)
    {
        var alcance = await ObtenerAlcanceRedAsync();
        var lista = await _orgService.ListarMicroredesOpcionesAsync(alcance, idRed);
        return Ok(lista.Select(m => new { id = m.IdMicrored, nombre = m.Nombre, idRed = m.IdRed }));
    }

    [HttpGet("ipress-opciones")]
    public async Task<IActionResult> IpressOpciones(int? idMicrored = null)
    {
        if (!idMicrored.HasValue) return Ok(Array.Empty<object>());
        var lista = await _orgService.ListarIpressAsync(idMicrored.Value);
        return Ok(lista.Select(i => new { id = i.IdIpress, nombre = i.Nombre, idMicrored = i.IdMicrored }));
    }

    [HttpPost("redes/{id}/eliminar")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> EliminarRed(int id)
    {
        var ok = await _orgService.EliminarRedAsync(id);
        return ok ? Ok(new { ok = true }) : BadRequest(new { error = "No se pudo eliminar." });
    }

    [HttpPost("microredes/{id}/eliminar")]
    public async Task<IActionResult> EliminarMicrored(int id)
    {
        var ok = await _orgService.EliminarMicroredAsync(id);
        return ok ? Ok(new { ok = true }) : BadRequest(new { error = "No se pudo eliminar." });
    }

    [HttpPost("ipress/{id}/eliminar")]
    public async Task<IActionResult> EliminarIpress(int id)
    {
        var ok = await _orgService.EliminarIpressAsync(id);
        return ok ? Ok(new { ok = true }) : BadRequest(new { error = "No se pudo eliminar." });
    }

    /// <summary>IdRed restringido para JefeRed; null = SuperAdmin (sin límite).</summary>
    private async Task<int?> ObtenerAlcanceRedAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return null;

        var roles = await _userManager.GetRolesAsync(user);
        var rol = roles.FirstOrDefault();
        return rol == "JefeRed" ? user.IdRed : null;
    }
}
