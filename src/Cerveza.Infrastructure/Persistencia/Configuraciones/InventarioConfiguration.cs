using Cerveza.Domain.Entidades;
using Cerveza.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cerveza.Infrastructure.Persistencia.Configuraciones;

public class ExistenciaConfiguration : IEntityTypeConfiguration<Existencia>
{
    public void Configure(EntityTypeBuilder<Existencia> builder)
    {
        builder.ToTable("existencias");
        builder.HasKey(e => e.ProductoId);
        builder.Property(e => e.ProductoId).ValueGeneratedNever();

        builder.HasOne<Producto>()
            .WithOne()
            .HasForeignKey<Existencia>(e => e.ProductoId);

        builder.ConfigurarAuditoria();
    }
}

public class MovimientoInventarioConfiguration : IEntityTypeConfiguration<MovimientoInventario>
{
    public void Configure(EntityTypeBuilder<MovimientoInventario> builder)
    {
        builder.ToTable("movimientos_inventario");
        builder.HasKey(m => m.Id);

        // En la BD se guarda como COMPRA, VENTA, AJUSTE, MERMA
        builder.Property(m => m.Tipo)
            .HasMaxLength(10)
            .HasConversion(
                v => v.ToString().ToUpperInvariant(),
                v => Enum.Parse<TipoMovimiento>(v, true));

        builder.Property(m => m.CostoPorPieza).HasPrecision(12, 4);
        builder.Property(m => m.Notas).HasMaxLength(500);
        builder.Property(m => m.Motivo).HasMaxLength(20);

        builder.HasOne<Producto>()
            .WithMany()
            .HasForeignKey(m => m.ProductoId);

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(m => m.UsuarioId);

        builder.HasIndex(m => new { m.ProductoId, m.Fecha });
        builder.ConfigurarAuditoria();
    }
}
