using System;
using System.Linq;
using PruebaASP.Models;

namespace PruebaASP.Helpers;

public static class DbSeeder
{
    public static void Initialize(ApplicationDbContext context)
    {
        // Crea la base de datos y las tablas si no existen automáticamente
        context.Database.EnsureCreated();

        // Si ya hay usuarios, no sembramos nada más
        if (context.Usuarios.Any())
        {
            return;
        }

        // 1. Sembrar el Administrador (DNI 11111111 / Clave: admin123)
        var admin = new Usuario
        {
            DniOriginal = "11111111",
            DniHashed = HashHelper.ComputeSha256Hash("11111111"),
            TipoDocumento = "DNI",
            Nombres = "Administrador",
            PrimerApellido = "Sistema",
            SegundoApellido = "AHVA",
            PasswordHash = HashHelper.HashPassword("admin123"),
            Rol = "Admin",
            Estado = "Activa"
        };

        // 2. Sembrar el Operador (July Camila Mendoza Quispe - DNI 07079879 / Clave: july123)
        var operador = new Usuario
        {
            DniOriginal = "07079879",
            DniHashed = HashHelper.ComputeSha256Hash("07079879"),
            TipoDocumento = "DNI",
            Nombres = "July Camila",
            PrimerApellido = "Mendoza",
            SegundoApellido = "Quispe",
            PasswordHash = HashHelper.HashPassword("july123"),
            Rol = "Operador",
            Estado = "Pendiente", // Comienza en Pendiente para demostrar la Pantalla 1 de Activación
            TokenActivacion = "july-token-123", // Token fijo para pruebas sencillas
            
            // Datos del perfil (según el Figma)
            FechaNacimiento = "15 / 04 / 1944",
            Nacionalidad = "Peruana",
            Sexo = "Femenino",
            CorreoPrincipal = "test@minsa.gob.pe",
            TelefonoMovil = "+51 999 999 999",
            TipoContratacion = "CAS",
            FechaContratacion = "09 / 03 / 2015",
            Cargo = "Administrador de Recursos",
            Entidad = "011 Ministerio de Salud"
        };

        context.Usuarios.Add(admin);
        context.Usuarios.Add(operador);
        context.SaveChanges();
    }
}
