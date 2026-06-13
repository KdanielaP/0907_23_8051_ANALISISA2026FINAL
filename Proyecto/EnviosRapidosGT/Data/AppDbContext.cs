using Microsoft.EntityFrameworkCore;
using EnviosRapidosGT.Models;

namespace EnviosRapidosGT.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Envio> Envios => Set<Envio>();
    public DbSet<HistorialEstado> Historial => Set<HistorialEstado>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Envio
        modelBuilder.Entity<Envio>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.CodigoRastreo).IsUnique();
            e.Property(x => x.TarifaBase).HasColumnType("decimal(10,2)");
            e.Property(x => x.TarifaFinal).HasColumnType("decimal(10,2)");
            e.Property(x => x.Peso).HasColumnType("decimal(10,3)");
            e.Property(x => x.Estado).HasConversion<string>();
        });

        // HistorialEstado
        modelBuilder.Entity<HistorialEstado>(h =>
        {
            h.HasKey(x => x.Id);
            h.Property(x => x.EstadoAnterior).HasConversion<string>();
            h.Property(x => x.EstadoNuevo).HasConversion<string>();
            h.HasOne(x => x.Envio)
             .WithMany(x => x.Historial)
             .HasForeignKey(x => x.EnvioId);
        });
    }
}
