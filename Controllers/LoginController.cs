using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using PruebaASP.Helpers;
using PruebaASP.Models;

namespace PruebaASP.Controllers;

public class LoginController : Controller
{
    private readonly ApplicationDbContext _context;

    public LoginController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Carga la pantalla inicial del Login
    [HttpGet]
    public IActionResult Index(bool sessionExpired = false)
    {
        // Si ya está autenticado, redirigir según su rol
        if (User.Identity != null && User.Identity.IsAuthenticated)
        {
            if (User.IsInRole("Admin"))
            {
                return RedirectToAction("CrearUsuario", "Admin");
            }
            return RedirectToAction("Index", "Home");
        }

        // Si la sesión expiró, pasamos un mensaje para mostrar el Toast emergente
        if (sessionExpired)
        {
            ViewBag.SessionExpired = true;
        }

        return View();
    }

    // Recibe los datos del formulario de Login (DNI/CE + Clave + TipoDocumento)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Autenticar(string documento, string password, string tipoDocumento)
    {
        if (string.IsNullOrEmpty(documento) || string.IsNullOrEmpty(password))
        {
            TempData["Error"] = "Todos los campos son obligatorios.";
            return RedirectToAction("Index");
        }

        // Hasheamos el DNI/CE para buscarlo en la BD de forma segura
        string hashedDni = HashHelper.ComputeSha256Hash(documento);

        var usuario = _context.Usuarios.FirstOrDefault(u => u.DniHashed == hashedDni && u.TipoDocumento == tipoDocumento);

        if (usuario == null)
        {
            TempData["Error"] = "Usuario o contraseña incorrectos.";
            return RedirectToAction("Index");
        }

        // Verificar si la cuenta está bloqueada temporalmente
        if (usuario.Estado == "Inactiva" && usuario.FechaBloqueo != null)
        {
            var tiempoTranscurrido = DateTime.UtcNow - usuario.FechaBloqueo.Value;
            if (tiempoTranscurrido.TotalMinutes < 15)
            {
                // Todavía está en el periodo de 15 minutos
                return RedirectToAction("Bloqueado");
            }
            else
            {
                // Ya pasó el tiempo de bloqueo, desbloquear automáticamente
                usuario.Estado = "Activa";
                usuario.IntentosFallidos = 0;
                usuario.FechaBloqueo = null;
                _context.SaveChanges();
            }
        }

        // Verificamos la contraseña contra el hash PBKDF2 almacenado
        if (!HashHelper.VerifyPassword(password, usuario.PasswordHash))
        {
            // Contraseña incorrecta, incrementamos contador
            usuario.IntentosFallidos++;

            if (usuario.IntentosFallidos >= 5)
            {
                usuario.Estado = "Inactiva";
                usuario.FechaBloqueo = DateTime.UtcNow;
                _context.SaveChanges();
                return RedirectToAction("Bloqueado");
            }

            _context.SaveChanges();
            TempData["Error"] = $"Usuario o contraseña incorrectos. Intento {usuario.IntentosFallidos} de 5.";
            return RedirectToAction("Index");
        }

        // Si la clave es correcta pero el estado es Pendiente, no puede ingresar directamente
        if (usuario.Estado == "Pendiente")
        {
            TempData["Error"] = "Tu cuenta está pendiente de activación. Por favor, usa tu enlace de activación.";
            return RedirectToAction("Index");
        }

        // Si está inactiva manualmente por el Admin (sin fecha de bloqueo)
        if (usuario.Estado == "Inactiva" && usuario.FechaBloqueo == null)
        {
            TempData["Error"] = "Tu cuenta se encuentra deshabilitada. Contacta al soporte técnico.";
            return RedirectToAction("Index");
        }

        // Logueo exitoso: Reiniciamos los intentos fallidos
        usuario.IntentosFallidos = 0;
        usuario.FechaBloqueo = null;
        _context.SaveChanges();

        // Creamos la sesión del usuario (Claims / Cookie de sesión activa)
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new Claim(ClaimTypes.Name, usuario.Nombres),
            new Claim(ClaimTypes.Role, usuario.Rol),
            new Claim("DniOriginal", usuario.DniOriginal),
            new Claim("TipoDocumento", usuario.TipoDocumento),
            new Claim("NombreCompleto", $"{usuario.Nombres} {usuario.PrimerApellido} {usuario.SegundoApellido}")
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

        // Redirección según Rol
        if (usuario.Rol == "Admin")
        {
            return RedirectToAction("CrearUsuario", "Admin");
        }

        return RedirectToAction("Index", "Home");
    }

    // Pantalla de Activación (Pantalla 1 del Figma: ¡Bienvenida, July!)
    [HttpGet]
    public IActionResult Activacion(string token)
    {
        if (string.IsNullOrEmpty(token))
        {
            return NotFound("Token de activación no proporcionado.");
        }

        var usuario = _context.Usuarios.FirstOrDefault(u => u.TokenActivacion == token);
        if (usuario == null)
        {
            return NotFound("El enlace de activación es inválido o ya expiró.");
        }

        // Pasamos el usuario a la vista para personalizar el nombre
        return View(usuario);
    }

    // Procesa el botón de activación "Iniciar sesión" cambiando el estado a Activa
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ConfirmarActivacion(string token)
    {
        var usuario = _context.Usuarios.FirstOrDefault(u => u.TokenActivacion == token);
        if (usuario != null)
        {
            usuario.Estado = "Activa";
            usuario.TokenActivacion = null; // Removemos el token para que no se vuelva a usar
            _context.SaveChanges();
        }

        return RedirectToAction("Index");
    }

    // Pantalla de Bloqueo (Pantalla 6 del Figma: Cuenta bloqueada temporalmente)
    [HttpGet]
    public IActionResult Bloqueado()
    {
        return View();
    }

    // Cierra sesión
    [HttpGet]
    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index");
    }
}