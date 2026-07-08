using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PruebaASP.Helpers;
using PruebaASP.Models;

namespace PruebaASP.Controllers;

[Authorize(Roles = "Admin")] // Restringe el acceso únicamente a usuarios administradores
public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;

    public AdminController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Muestra el formulario para crear un nuevo usuario Operador
    [HttpGet]
    public IActionResult CrearUsuario()
    {
        return View();
    }

    // Procesa el registro del usuario y genera el token de activación
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult CrearUsuario(
        string tipoDocumento,
        string documento,
        string password,
        string nombres,
        string primerApellido,
        string segundoApellido,
        string cargo,
        string entidad)
    {
        if (string.IsNullOrEmpty(documento) || string.IsNullOrEmpty(password) || string.IsNullOrEmpty(nombres) || string.IsNullOrEmpty(primerApellido))
        {
            ViewBag.Error = "Los campos DNI/CE, Contraseña, Nombres y Primer Apellido son requeridos.";
            return View();
        }

        string hashedDni = HashHelper.ComputeSha256Hash(documento);

        // Verificar si el usuario ya existe
        bool existe = _context.Usuarios.Any(u => u.DniHashed == hashedDni && u.TipoDocumento == tipoDocumento);
        if (existe)
        {
            ViewBag.Error = $"Ya existe un usuario registrado con este {tipoDocumento}.";
            return View();
        }

        // Generar un token único aleatorio
        string token = Guid.NewGuid().ToString("N");

        // Crear la entidad de usuario
        var nuevoUsuario = new Usuario
        {
            DniOriginal = documento,
            DniHashed = hashedDni,
            TipoDocumento = tipoDocumento,
            Nombres = nombres,
            PrimerApellido = primerApellido,
            SegundoApellido = segundoApellido,
            PasswordHash = HashHelper.HashPassword(password),
            Rol = "Operador",
            Estado = "Pendiente", // Inicialmente en Pendiente hasta que use el Token
            TokenActivacion = token,
            Cargo = string.IsNullOrEmpty(cargo) ? "Operador de Recursos" : cargo,
            Entidad = string.IsNullOrEmpty(entidad) ? "CEPLAN" : entidad,
            
            // Valores por defecto para otros campos
            Nacionalidad = "Peruana",
            Sexo = "Femenino",
            CorreoPrincipal = "operador@ceplan.gob.pe",
            TelefonoMovil = "+51 999 999 999",
            TipoContratacion = "CAS",
            FechaContratacion = DateTime.Today.ToString("dd / MM / yyyy")
        };

        _context.Usuarios.Add(nuevoUsuario);
        _context.SaveChanges();

        // Generamos la URL absoluta de activación dinámicamente según el puerto local actual
        string activationUrl = $"{Request.Scheme}://{Request.Host}/Login/Activacion?token={token}";
        
        ViewBag.Success = "Usuario creado exitosamente.";
        ViewBag.ActivationUrl = activationUrl;
        ViewBag.CreatedName = $"{nombres} {primerApellido}";

        return View();
    }

    // Muestra el listado de todos los usuarios registrados con su rol y estado
    [HttpGet]
    public IActionResult ListaUsuarios()
    {
        List<Usuario> usuarios = _context.Usuarios
            .OrderBy(u => u.Nombres)
            .ThenBy(u => u.PrimerApellido)
            .ToList();

        return View(usuarios);
    }

    // Endpoint AJAX para activar/desactivar el acceso de un usuario desde la lista
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult CambiarEstado(int usuarioId, string nuevoEstado)
    {
        if (nuevoEstado != "Activa" && nuevoEstado != "Inactiva")
        {
            return Json(new { success = false, message = "Estado inválido." });
        }

        var usuario = _context.Usuarios.Find(usuarioId);
        if (usuario == null)
        {
            return Json(new { success = false, message = "Usuario no encontrado." });
        }

        if (usuario.Rol == "Admin")
        {
            return Json(new { success = false, message = "No se puede cambiar el estado de una cuenta de Administrador." });
        }

        usuario.Estado = nuevoEstado;

        if (nuevoEstado == "Activa")
        {
            // Si se reactiva manualmente, limpiamos bloqueos e intentos fallidos previos
            usuario.IntentosFallidos = 0;
            usuario.FechaBloqueo = null;
        }

        _context.SaveChanges();

        string etiqueta = nuevoEstado == "Activa" ? "Activo" : "Inactivo";
        return Json(new { success = true, message = $"Estado actualizado a {etiqueta}.", estado = nuevoEstado });
    }
}
