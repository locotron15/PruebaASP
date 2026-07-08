using System;
using System.Diagnostics;
using System.Linq;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PruebaASP.Helpers;
using PruebaASP.Models;

namespace PruebaASP.Controllers;

[Authorize(Roles = "Operador")] // Solo accesible por usuarios con rol de Operador (ej. July Camila)
[ServiceFilter(typeof(RequireActiveAccountFilter))] // Corta la sesión si el Admin desactivó la cuenta
public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Carga la pantalla de Perfil de Usuario con los datos dinámicos de la BD
    [HttpGet]
    public IActionResult Index()
    {
        var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out int userId))
        {
            return RedirectToAction("Logout", "Login");
        }

        var usuario = _context.Usuarios.Find(userId);
        if (usuario == null)
        {
            return RedirectToAction("Logout", "Login");
        }

        return View(usuario);
    }

    // Endpoint AJAX para actualizar Correo y Teléfono en vivo desde la interfaz de perfil
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ActualizarDatos(string correo, string telefono)
    {
        var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out int userId))
        {
            return Json(new { success = false, message = "Sesión no válida." });
        }

        var usuario = _context.Usuarios.Find(userId);
        if (usuario == null)
        {
            return Json(new { success = false, message = "Usuario no encontrado." });
        }

        // Actualizamos los campos editables
        usuario.CorreoPrincipal = correo;
        usuario.TelefonoMovil = telefono;
        _context.SaveChanges();

        return Json(new { success = true, message = "Datos actualizados correctamente en SQL Server." });
    }

    // Endpoint AJAX para actualizar Correo y Teléfono secundarios (opcionales) desde el perfil
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ActualizarDatosSecundarios(string correoSecundario, string telefonoSecundario, string tipoTelefonoSecundario)
    {
        var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out int userId))
        {
            return Json(new { success = false, message = "Sesión no válida." });
        }

        var usuario = _context.Usuarios.Find(userId);
        if (usuario == null)
        {
            return Json(new { success = false, message = "Usuario no encontrado." });
        }

        usuario.CorreoSecundario = correoSecundario;
        usuario.TelefonoSecundario = telefonoSecundario;
        usuario.TipoTelefonoSecundario = tipoTelefonoSecundario;
        _context.SaveChanges();

        return Json(new { success = true, message = "Datos actualizados correctamente en SQL Server." });
    }

    // Endpoint AJAX genérico para editar el resto de campos de "Información básica" del perfil
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ActualizarCampoBasico(string campo, string valor)
    {
        var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out int userId))
        {
            return Json(new { success = false, message = "Sesión no válida." });
        }

        var usuario = _context.Usuarios.Find(userId);
        if (usuario == null)
        {
            return Json(new { success = false, message = "Usuario no encontrado." });
        }

        valor = (valor ?? string.Empty).Trim();

        switch (campo)
        {
            case "nombres":
                if (string.IsNullOrEmpty(valor)) return Json(new { success = false, message = "El nombre no puede estar vacío." });
                usuario.Nombres = valor;
                break;

            case "primerApellido":
                if (string.IsNullOrEmpty(valor)) return Json(new { success = false, message = "El primer apellido no puede estar vacío." });
                usuario.PrimerApellido = valor;
                break;

            case "segundoApellido":
                usuario.SegundoApellido = valor;
                break;

            case "tipoDocumento":
                if (valor != "DNI" && valor != "CE") return Json(new { success = false, message = "Tipo de documento inválido." });
                usuario.TipoDocumento = valor;
                break;

            case "documento":
                if (string.IsNullOrEmpty(valor)) return Json(new { success = false, message = "El número de documento no puede estar vacío." });
                string nuevoHash = HashHelper.ComputeSha256Hash(valor);
                bool yaExiste = _context.Usuarios.Any(u => u.Id != usuario.Id && u.DniHashed == nuevoHash && u.TipoDocumento == usuario.TipoDocumento);
                if (yaExiste) return Json(new { success = false, message = "Ya existe otro usuario registrado con ese número de documento." });
                usuario.DniOriginal = valor;
                usuario.DniHashed = nuevoHash;
                break;

            case "fechaNacimiento":
                usuario.FechaNacimiento = valor;
                break;

            case "nacionalidad":
                usuario.Nacionalidad = valor;
                break;

            case "sexo":
                if (valor != "Masculino" && valor != "Femenino") return Json(new { success = false, message = "Valor de sexo inválido." });
                usuario.Sexo = valor;
                break;

            case "tipoContratacion":
                usuario.TipoContratacion = valor;
                break;

            case "fechaContratacion":
                usuario.FechaContratacion = valor;
                break;

            default:
                return Json(new { success = false, message = "Campo no reconocido." });
        }

        _context.SaveChanges();

        return Json(new { success = true, message = "Datos actualizados correctamente en SQL Server.", valor });
    }

    // Endpoint AJAX para que el usuario cambie su propia contraseña desde el perfil
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult CambiarPassword(string passwordActual, string passwordNueva, string confirmarPassword)
    {
        var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out int userId))
        {
            return Json(new { success = false, message = "Sesión no válida." });
        }

        var usuario = _context.Usuarios.Find(userId);
        if (usuario == null)
        {
            return Json(new { success = false, message = "Usuario no encontrado." });
        }

        if (string.IsNullOrEmpty(passwordActual) || string.IsNullOrEmpty(passwordNueva) || string.IsNullOrEmpty(confirmarPassword))
        {
            return Json(new { success = false, message = "Todos los campos son obligatorios." });
        }

        if (!HashHelper.VerifyPassword(passwordActual, usuario.PasswordHash))
        {
            return Json(new { success = false, message = "La contraseña actual es incorrecta." });
        }

        if (passwordNueva.Length < 6)
        {
            return Json(new { success = false, message = "La nueva contraseña debe tener al menos 6 caracteres." });
        }

        if (passwordNueva != confirmarPassword)
        {
            return Json(new { success = false, message = "La nueva contraseña y su confirmación no coinciden." });
        }

        if (HashHelper.VerifyPassword(passwordNueva, usuario.PasswordHash))
        {
            return Json(new { success = false, message = "La nueva contraseña debe ser distinta a la actual." });
        }

        usuario.PasswordHash = HashHelper.HashPassword(passwordNueva);
        _context.SaveChanges();

        return Json(new { success = true, message = "Contraseña actualizada correctamente." });
    }

    [AllowAnonymous] // Permite ver la página de error sin estar autenticado
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
