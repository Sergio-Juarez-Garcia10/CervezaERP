using Cerveza.Domain.Entidades;
using Cerveza.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cerveza.Infrastructure.Persistencia.Configuraciones;

public class VentaConfiguration : IEntityTypeConfiguration<Venta>
{
    public void Configure(EntityTypeBuilder<Venta> builder)
    {
        builder.ToTable("ventas");
        builder.HasKey(v => v.Id);

        builder.Property(v => v.Total).HasPrecision(12, 2);
        builder.Property(v => v.Notas).HasMaxLength(500);

        // En la BD se guarda como EFECTIVO, TRANSFERENCIA, TARJETA
        builder.Property(v => v.MetodoPago)
            .HasMaxLength(20)
            .HasConversion(
                v => v.ToString().ToUpperInvariant(),
                v => Enum.Parse<MetodoPago>(v, true));

        builder.HasMany(v => v.Detalles)
            .WithOne()
            .HasForeignKey(d => d.VentaId);
        builder.Navigation(v => v.Detalles).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(v => v.UsuarioId);

        builder.Ignore(v => v.Utilidad);
        builder.HasIndex(v => v.Fecha);
        builder.ConfigurarAuditoria();
    }
}

public class VentaDetalleConfiguration : IEntityTypeConfiguration<VentaDetalle>
{
    public void Configure(EntityTypeBuilder<VentaDetalle> builder)
    {
        builder.ToTable("venta_detalles");
        builder.HasKey(d => d.Id);

        builder.Property(d => d.PrecioUnitario).HasPrecision(12, 2);
        builder.Property(d => d.CostoPorPieza).HasPrecision(12, 4);

        builder.HasOne(d => d.Presentacion)
            .WithMany()
            .HasForeignKey(d => d.PresentacionId);

        builder.Ignore(d => d.Subtotal);
        builder.Ignore(d => d.Costo);
        builder.Ignore(d => d.Utilidad);
        builder.ConfigurarAuditoria();
    }
}
