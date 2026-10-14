using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Services.Email;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Services;

public class UsuarioService : IUsuarioService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly DatabaseContext _context;
    private readonly IEmailService _emailService;

    public UsuarioService(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        DatabaseContext context,
        IEmailService emailService)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _context = context;
        _emailService = emailService;
    }

    // Listar usuarios según nivel del que consulta
    public async Task<List<ApplicationUser>> ListarUsuariosAsync(
        string rolActual, string idUsuarioActual)
    {
        var creador = await _userManager.FindByIdAsync(idUsuarioActual);
        if (creador == null) return new();

        // SuperAdmin ve todos
        if (rolActual == "SuperAdmin")
            return await _userManager.Users
                .Include(u => u.Red)
                .Include(u => u.Microred)
                .Include(u => u.Ipress)
                .OrderBy(u => u.Apellido)
                .ToListAsync();

        // JefeRed ve solo su red
        if (rolActual == "JefeRed" && creador.IdRed.HasValue)
            return await _userManager.Users
                .Include(u => u.Microred)
                .Include(u => u.Ipress)
                .Where(u => u.IdRed == creador.IdRed)
                .OrderBy(u => u.Apellido)
                .ToListAsync();

        // JefeMicrored ve solo su microred
        if (rolActual == "JefeMicrored" && creador.IdMicrored.HasValue)
            return await _userManager.Users
                .Include(u => u.Ipress)
                .Where(u => u.IdMicrored == creador.IdMicrored)
                .OrderBy(u => u.Apellido)
                .ToListAsync();

        return new();
    }

    public async Task<PaginaUsuariosVm> ListarUsuariosPaginadoAsync(
        string rolActual, string idUsuarioActual,
        int pagina, int tamano, string? busqueda, string? filtroRol, bool? activo)
    {
        pagina = Math.Max(1, pagina);
        tamano = Math.Clamp(tamano, 5, 50);

        var creador = await _userManager.FindByIdAsync(idUsuarioActual);
        if (creador == null)
            return new PaginaUsuariosVm { Pagina = pagina, Tamano = tamano };

        IQueryable<ApplicationUser> query = _userManager.Users.AsNoTracking();

        if (rolActual == "JefeRed" && creador.IdRed.HasValue)
            query = query.Where(u => u.IdRed == creador.IdRed);
        else if (rolActual == "JefeMicrored" && creador.IdMicrored.HasValue)
            query = query.Where(u => u.IdMicrored == creador.IdMicrored);
        else if (rolActual != "SuperAdmin")
            return new PaginaUsuariosVm { Pagina = pagina, Tamano = tamano };

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            busqueda = busqueda.Trim();
            query = query.Where(u =>
                (u.Dni != null && u.Dni.Contains(busqueda)) ||
                (u.Nombre != null && u.Nombre.Contains(busqueda)) ||
                (u.Apellido != null && u.Apellido.Contains(busqueda)) ||
                (u.Email != null && u.Email.Contains(busqueda)));
        }

        if (activo.HasValue)
            query = query.Where(u => u.Activo == activo.Value);

        if (!string.IsNullOrWhiteSpace(filtroRol))
        {
            var idsRol = _context.UserRoles
                .Join(_context.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => new { ur.UserId, r.Name })
                .Where(x => x.Name == filtroRol)
                .Select(x => x.UserId);
            query = query.Where(u => idsRol.Contains(u.Id));
        }

        var total = await query.CountAsync();
        var activos = await query.CountAsync(u => u.Activo);
        var inactivos = total - activos;

        var pageUsers = await query
            .OrderBy(u => u.Apellido)
            .ThenBy(u => u.Nombre)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .Select(u => new
            {
                u.Id,
                u.Dni,
                u.Nombre,
                u.Apellido,
                u.Email,
                u.Activo,
                IpressNombre = u.Ipress != null ? u.Ipress.Nombre : null,
                MicroredNombre = u.Microred != null ? u.Microred.Nombre : null,
                RedNombre = u.Red != null ? u.Red.Nombre : null
            })
            .ToListAsync();

        var ids = pageUsers.Select(u => u.Id).ToList();
        var rolesMap = await (
            from ur in _context.UserRoles
            join r in _context.Roles on ur.RoleId equals r.Id
            where ids.Contains(ur.UserId)
            select new { ur.UserId, Rol = r.Name }
        ).ToDictionaryAsync(x => x.UserId, x => x.Rol ?? "Sin rol");

        var items = pageUsers.Select(u => new UsuarioFilaVm
        {
            Id = u.Id,
            Dni = u.Dni ?? "",
            Nombre = u.Nombre ?? "",
            Apellido = u.Apellido ?? "",
            Email = u.Email ?? "",
            Rol = rolesMap.GetValueOrDefault(u.Id, "Sin rol"),
            Asignacion = u.IpressNombre ?? u.MicroredNombre ?? u.RedNombre ?? "—",
            Activo = u.Activo
        }).ToList();

        return new PaginaUsuariosVm
        {
            Pagina = pagina,
            Tamano = tamano,
            Total = total,
            Activos = activos,
            Inactivos = inactivos,
            Items = items
        };
    }

    public async Task<ApplicationUser?> ObtenerAsync(string id) =>
        await _userManager.Users
            .Include(u => u.Red)
            .Include(u => u.Microred)
            .Include(u => u.Ipress)
            .FirstOrDefaultAsync(u => u.Id == id);

    public async Task<CrearUsuarioResult> CrearUsuarioAsync(
        CrearUsuarioViewModel vm, string rolCreador, string idCreador)
    {
        var email = vm.Email.Trim();
        if (!EmailValidator.EsValido(email))
        {
            return new CrearUsuarioResult
            {
                Ok = false,
                Error = "El correo electrónico no es válido."
            };
        }

        var rolesPermitidos = rolCreador switch
        {
            "SuperAdmin" => new[] { "Informatica", "JefeRed", "ConsultaUgel" },
            "JefeRed" => new[] { "JefeMicrored", "ConsultaUgel" },
            "JefeMicrored" => new[] { "Enfermero", "Tecnico" },
            _ => Array.Empty<string>()
        };
        if (!rolesPermitidos.Contains(vm.Rol))
            return new CrearUsuarioResult { Ok = false, Error = "No puede crear usuarios con ese rol." };

        var existeDni = await _userManager.Users.AnyAsync(u => u.Dni == vm.Dni);
        if (existeDni)
            return new CrearUsuarioResult { Ok = false, Error = "Ya existe un usuario con ese DNI." };

        var existeEmail = await _userManager.Users.AnyAsync(u => u.Email == email);
        if (existeEmail)
            return new CrearUsuarioResult { Ok = false, Error = "Ya existe un usuario con ese correo." };

        var creador = await _userManager.FindByIdAsync(idCreador);
        var password = CredPasswordGenerator.GenerarTemporal();

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            Dni = vm.Dni.Trim(),
            Nombre = vm.Nombre.ToUpper().Trim(),
            Apellido = vm.Apellido.ToUpper().Trim(),
            EmailConfirmed = true,
            Activo = true,
            FechaRegistro = DateTime.Now,
            IdRed = vm.IdRed ?? creador?.IdRed,
            IdMicrored = vm.IdMicrored ?? creador?.IdMicrored,
            IdIpress = vm.IdIpress,
        };

        var result = await _userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            return new CrearUsuarioResult
            {
                Ok = false,
                Error = string.Join(", ", result.Errors.Select(e => e.Description))
            };
        }

        await _userManager.AddToRoleAsync(user, vm.Rol);

        var envio = await _emailService.EnviarCredencialesAsync(
            email, user.NombreCompleto, password);

        if (envio.Success)
        {
            return new CrearUsuarioResult
            {
                Ok = true,
                CorreoEnviado = true
            };
        }

        var aviso = envio.InvalidAddress
            ? $"Usuario guardado, pero el correo «{email}» no es válido. No se envió la clave."
            : $"Usuario guardado, pero no se pudo enviar el correo: {envio.Message}";

        return new CrearUsuarioResult
        {
            Ok = true,
            CorreoEnviado = false,
            AvisoCorreo = aviso,
            PasswordTemporal = password
        };
    }

    public async Task<CrearUsuarioResult> RestablecerClaveAsync(
        string idTarget, string rolEditor, string idEditor)
    {
        if (!await PuedeGestionarAsync(idTarget, rolEditor, idEditor))
        {
            return new CrearUsuarioResult { Ok = false, Error = "Sin permiso para restablecer la clave." };
        }

        var user = await _userManager.FindByIdAsync(idTarget);
        if (user == null)
            return new CrearUsuarioResult { Ok = false, Error = "Usuario no encontrado." };

        var password = CredPasswordGenerator.GenerarTemporal();
        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var reset = await _userManager.ResetPasswordAsync(user, token, password);
        if (!reset.Succeeded)
        {
            return new CrearUsuarioResult
            {
                Ok = false,
                Error = string.Join(", ", reset.Errors.Select(e => e.Description))
            };
        }

        await _userManager.UpdateSecurityStampAsync(user);

        var email = user.Email ?? "";
        var envio = await _emailService.EnviarCredencialesAsync(
            email, user.NombreCompleto, password);

        if (envio.Success)
        {
            return new CrearUsuarioResult
            {
                Ok = true,
                CorreoEnviado = true,
                AvisoCorreo = $"Nueva clave enviada a {email}."
            };
        }

        var aviso = envio.InvalidAddress
            ? $"Clave restablecida, pero el correo «{email}» no es válido."
            : $"Clave restablecida, pero no se pudo enviar el correo: {envio.Message}";

        return new CrearUsuarioResult
        {
            Ok = true,
            CorreoEnviado = false,
            AvisoCorreo = aviso,
            PasswordTemporal = password
        };
    }

    public async Task<bool> ActivarDesactivarAsync(string id, bool activo)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return false;

        user.Activo = activo;
        if (activo)
        {
            user.LockoutEnd = null;
            user.AccessFailedCount = 0;
        }

        var result = await _userManager.UpdateAsync(user);
        return result.Succeeded;
    }

    public async Task<bool> PuedeGestionarAsync(string idTarget, string rolEditor, string idEditor)
    {
        var editor = await _userManager.FindByIdAsync(idEditor);
        var target = await _userManager.FindByIdAsync(idTarget);
        if (editor == null || target == null) return false;
        if (rolEditor == "SuperAdmin") return true;
        if (rolEditor == "JefeRed" && editor.IdRed.HasValue)
            return target.IdRed == editor.IdRed;
        if (rolEditor == "JefeMicrored" && editor.IdMicrored.HasValue)
            return target.IdMicrored == editor.IdMicrored;
        return false;
    }

    public async Task<EditarUsuarioVm?> ObtenerParaEdicionAsync(string idTarget, string rolEditor, string idEditor)
    {
        if (!await PuedeGestionarAsync(idTarget, rolEditor, idEditor)) return null;

        var u = await _userManager.Users
            .Include(x => x.Red)
            .Include(x => x.Microred)
            .Include(x => x.Ipress)
            .FirstOrDefaultAsync(x => x.Id == idTarget);
        if (u == null) return null;

        var roles = await _userManager.GetRolesAsync(u);

        return new EditarUsuarioVm
        {
            Id = u.Id,
            Dni = u.Dni,
            Nombre = u.Nombre,
            Apellido = u.Apellido,
            Email = u.Email ?? "",
            Rol = roles.FirstOrDefault() ?? "Sin rol",
            Activo = u.Activo,
            IdRed = u.IdRed,
            IdMicrored = u.IdMicrored,
            IdIpress = u.IdIpress,
            Asignacion = u.Ipress?.Nombre ?? u.Microred?.Nombre ?? u.Red?.Nombre ?? "—"
        };
    }

    public async Task<(bool ok, string error)> ActualizarUsuarioAsync(
        string idTarget, EditarUsuarioApiRequest req, string rolEditor, string idEditor)
    {
        if (!await PuedeGestionarAsync(idTarget, rolEditor, idEditor))
            return (false, "No tiene permiso para editar este usuario.");

        var user = await _userManager.FindByIdAsync(idTarget);
        if (user == null) return (false, "Usuario no encontrado.");

        if (string.IsNullOrWhiteSpace(req.Nombre) || string.IsNullOrWhiteSpace(req.Apellido))
            return (false, "Nombre y apellido son obligatorios.");
        if (string.IsNullOrWhiteSpace(req.Email))
            return (false, "El correo es obligatorio.");

        var emailEnUso = await _userManager.Users
            .AnyAsync(u => u.Email == req.Email.Trim() && u.Id != idTarget);
        if (emailEnUso)
            return (false, "Ya existe otro usuario con ese correo.");

        user.Nombre = req.Nombre.ToUpper().Trim();
        user.Apellido = req.Apellido.ToUpper().Trim();
        user.Email = req.Email.Trim();
        user.UserName = req.Email.Trim();

        if (rolEditor == "SuperAdmin")
        {
            if (req.Activo.HasValue)
            {
                user.Activo = req.Activo.Value;
                if (req.Activo.Value)
                {
                    user.LockoutEnd = null;
                    user.AccessFailedCount = 0;
                }
            }

            if (!string.IsNullOrWhiteSpace(req.Rol))
            {
                var rolNuevo = req.Rol.Trim();
                if (!await _roleManager.RoleExistsAsync(rolNuevo))
                    return (false, $"El rol «{rolNuevo}» no existe en el sistema.");

                if (rolNuevo == "SuperAdmin" && idTarget != idEditor)
                    return (false, "No puede asignar rol SuperAdmin desde aquí.");

                var (orgOk, orgErr) = await AplicarOrganizacionSuperAdminAsync(user, rolNuevo, req);
                if (!orgOk) return (false, orgErr);

                var actuales = await _userManager.GetRolesAsync(user);
                if (actuales.Count > 0)
                {
                    var quitar = await _userManager.RemoveFromRolesAsync(user, actuales);
                    if (!quitar.Succeeded)
                        return (false, string.Join(", ", quitar.Errors.Select(e => e.Description)));
                }

                var agregar = await _userManager.AddToRoleAsync(user, rolNuevo);
                if (!agregar.Succeeded)
                    return (false, string.Join(", ", agregar.Errors.Select(e => e.Description)));
            }
            else
            {
                var rolesActuales = await _userManager.GetRolesAsync(user);
                var rolActual = rolesActuales.FirstOrDefault() ?? "";
                if (!string.IsNullOrEmpty(rolActual))
                {
                    var (orgOk, orgErr) = await AplicarOrganizacionSuperAdminAsync(user, rolActual, req);
                    if (!orgOk) return (false, orgErr);
                }
                else if (req.IdRed.HasValue || req.IdMicrored.HasValue || req.IdIpress.HasValue)
                {
                    await SincronizarJerarquiaOrganizacionAsync(user, req.IdRed, req.IdMicrored, req.IdIpress);
                }
            }
        }
        else if (rolEditor == "JefeMicrored" && req.IdIpress.HasValue)
        {
            user.IdIpress = req.IdIpress;
        }
        else if (rolEditor == "JefeRed" && req.IdMicrored.HasValue)
        {
            user.IdMicrored = req.IdMicrored;
            user.IdIpress = null;
        }

        var result = await _userManager.UpdateAsync(user);
        return result.Succeeded
            ? (true, string.Empty)
            : (false, string.Join(", ", result.Errors.Select(e => e.Description)));
    }

    private async Task<(bool ok, string error)> AplicarOrganizacionSuperAdminAsync(
        ApplicationUser user, string rol, EditarUsuarioApiRequest req)
    {
        int? idRed = req.IdRed;
        int? idMicrored = req.IdMicrored;
        int? idIpress = req.IdIpress;

        if (req.IdIpress.HasValue)
            await SincronizarJerarquiaOrganizacionAsync(user, null, null, req.IdIpress);
        else if (req.IdMicrored.HasValue)
            await SincronizarJerarquiaOrganizacionAsync(user, null, req.IdMicrored, null);
        else if (req.IdRed.HasValue)
        {
            user.IdRed = req.IdRed;
            user.IdMicrored = null;
            user.IdIpress = null;
        }

        idRed = user.IdRed;
        idMicrored = user.IdMicrored;
        idIpress = user.IdIpress;

        return rol switch
        {
            "SuperAdmin" => LimpiarOrganizacion(user),
            "Informatica" or "JefeRed" or "ConsultaUgel" => idRed.HasValue
                ? AsignarSoloRed(user, idRed.Value)
                : (false, $"El rol {rol} requiere asignar una red."),
            "JefeMicrored" => idMicrored.HasValue
                ? AsignarRedMicrored(user, idRed, idMicrored.Value)
                : (false, "Jefe de microred requiere microred asignada."),
            "Enfermero" or "Tecnico" => idIpress.HasValue
                ? (true, string.Empty)
                : (false, "Enfermero/Técnico requiere IPRESS asignada."),
            _ => (true, string.Empty)
        };
    }

    private async Task SincronizarJerarquiaOrganizacionAsync(
        ApplicationUser user, int? idRed, int? idMicrored, int? idIpress)
    {
        if (idIpress.HasValue)
        {
            var ip = await _context.IpressList.AsNoTracking()
                .Include(i => i.Microred)
                .FirstOrDefaultAsync(i => i.IdIpress == idIpress.Value);
            if (ip != null)
            {
                user.IdIpress = ip.IdIpress;
                user.IdMicrored = ip.IdMicrored;
                user.IdRed = ip.Microred?.IdRed;
            }
            return;
        }

        if (idMicrored.HasValue)
        {
            var micro = await _context.Microredes.AsNoTracking()
                .FirstOrDefaultAsync(m => m.IdMicrored == idMicrored.Value);
            if (micro != null)
            {
                user.IdMicrored = micro.IdMicrored;
                user.IdRed = micro.IdRed;
                user.IdIpress = null;
            }
            return;
        }

        if (idRed.HasValue)
        {
            user.IdRed = idRed;
            user.IdMicrored = null;
            user.IdIpress = null;
        }
    }

    private static (bool ok, string error) LimpiarOrganizacion(ApplicationUser user)
    {
        user.IdRed = null;
        user.IdMicrored = null;
        user.IdIpress = null;
        return (true, string.Empty);
    }

    private static (bool ok, string error) AsignarSoloRed(ApplicationUser user, int idRed)
    {
        user.IdRed = idRed;
        user.IdMicrored = null;
        user.IdIpress = null;
        return (true, string.Empty);
    }

    private static (bool ok, string error) AsignarRedMicrored(ApplicationUser user, int? idRed, int idMicrored)
    {
        user.IdMicrored = idMicrored;
        if (idRed.HasValue) user.IdRed = idRed;
        user.IdIpress = null;
        return (true, string.Empty);
    }
}