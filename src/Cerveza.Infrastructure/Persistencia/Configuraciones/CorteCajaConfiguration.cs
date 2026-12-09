using Cerveza.Domain.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cerveza.Infrastructure.Persistencia.Configuraciones;

public class CorteCajaConfiguration : IEntityTypeConfiguration<CorteCaja>
{
    public void Configure(EntityTypeBuilder<CorteCaja> builder)
    {
        builder.ToTable("cortes_caja");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.FondoInicial).HasPrecision(12, 2);
        builder.Property(c => c.VentasEfectivo).HasPrecision(12, 2);
        builder.Property(c => c.VentasTransferencia).HasPrecision(12, 2);
        builder.Property(c => c.VentasTarjeta).HasPrecision(12, 2);
        builder.Property(c => c.Retiros).HasPrecision(12, 2);
        builder.Property(c => c.EfectivoEsperado).HasPrecision(12, 2);
        builder.Property(c => c.EfectivoContado).HasPrecision(12, 2);
        builder.Property(c => c.Diferencia).HasPrecision(12, 2);
        builder.Property(c => c.FondoSiguiente).HasPrecision(12, 2);
        builder.Property(c => c.Notas).HasMaxLength(500);

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(c => c.UsuarioId);

        // Dos cortes no pueden empezar en el mismo punto: evita traslapes aunque se cierren al mismo tiempo.
        builder.HasIndex(c => c.Desde).IsUnique();
        builder.HasIndex(c => c.Hasta);

        builder.Ignore(c => c.TotalVendido);
        builder.ConfigurarAuditoria();
    }
}
