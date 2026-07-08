using System;
using System.ComponentModel.DataAnnotations;

namespace PruebaASP.Models;

public class Usuario
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string DniHashed { get; set; } = string.Empty; // Hash del DNI para búsquedas seguras en Login

    [Required]
    [MaxLength(20)]
    public string DniOriginal { get; set; } = string.Empty; // DNI en texto plano para mostrar en el perfil

    [Required]
    [MaxLength(10)]
    public string TipoDocumento { get; set; } = "DNI"; // "DNI" o "CE"

    [Required]
    [MaxLength(100)]
    public string Nombres { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string PrimerApellido { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string SegundoApellido { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string PasswordHash { get; set; } = string.Empty; // Hash de la contraseña

    [Required]
    [MaxLength(20)]
    public string Rol { get; set; } = "Operador"; // "Admin" o "Operador"

    [Required]
    [MaxLength(20)]
    public string Estado { get; set; } = "Pendiente"; // "Pendiente", "Activa", "Inactiva"

    [MaxLength(100)]
    public string? TokenActivacion { get; set; } // Token único para la URL de activación

    public int IntentosFallidos { get; set; } = 0; // Contador de bloqueos (hasta 5)

    public DateTime? FechaBloqueo { get; set; } // Fecha y hora en que se bloqueó temporalmente la cuenta

    // Campos del perfil del Operador (Figma)
    [MaxLength(50)]
    public string? FechaNacimiento { get; set; } // Formato texto (dd / MM / yyyy)

    [MaxLength(100)]
    public string? Nacionalidad { get; set; } = "Peruana";

    [MaxLength(50)]
    public string? Sexo { get; set; } = "Femenino";

    [MaxLength(150)]
    public string? CorreoPrincipal { get; set; } = "test@minsa.gob.pe";

    [MaxLength(150)]
    public string? CorreoSecundario { get; set; }

    [MaxLength(50)]
    public string? TelefonoMovil { get; set; } = "+51 999 999 999";

    [MaxLength(50)]
    public string? TelefonoSecundario { get; set; }

    [MaxLength(20)]
    public string? TipoTelefonoSecundario { get; set; } = "Móvil"; // "Móvil" o "Fijo"

    [MaxLength(50)]
    public string? TipoContratacion { get; set; } = "CAS";

    [MaxLength(50)]
    public string? FechaContratacion { get; set; } = "09 / 03 / 2015";

    [MaxLength(100)]
    public string? Cargo { get; set; } = "Administrador de Recursos";

    [MaxLength(150)]
    public string? Entidad { get; set; } = "011 Ministerio de Salud";
}