using Microsoft.EntityFrameworkCore;

namespace PruebaASP.Models;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Usuario> Usuarios { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Opcional: configurar nombres de tablas o índices únicos
        modelBuilder.Entity<Usuario>().ToTable("Usuarios");
        
        // Crear un índice único para el DNI Hasheado
        modelBuilder.Entity<Usuario>()
            .HasIndex(u => u.DniHashed)
            .IsUnique();
    }
}
