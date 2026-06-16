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
    private readonly DatabaseContext _context;
    private readonly IEmailService _emailService;

    public UsuarioService(
        UserManager<ApplicationUser> userManager,
        DatabaseContext context,
        IEmailService emailService)
    {
        _userManager = userManager;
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
            "SuperAdmin" => new[] { "Informatica", "JefeRed" },
            "JefeRed" => new[] { "JefeMicrored" },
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

        if (rolEditor == "JefeMicrored" && req.IdIpress.HasValue)
            user.IdIpress = req.IdIpress;
        else if (rolEditor == "JefeRed" && req.IdMicrored.HasValue)
            user.IdMicrored = req.IdMicrored;

        var result = await _userManager.UpdateAsync(user);
        return result.Succeeded
            ? (true, string.Empty)
            : (false, string.Join(", ", result.Errors.Select(e => e.Description)));
    }
}