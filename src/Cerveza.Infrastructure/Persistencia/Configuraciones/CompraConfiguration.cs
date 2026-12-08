using Cerveza.Domain.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cerveza.Infrastructure.Persistencia.Configuraciones;

public class CompraConfiguration : IEntityTypeConfiguration<Compra>
{
    public void Configure(EntityTypeBuilder<Compra> builder)
    {
        builder.ToTable("compras");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Total).HasPrecision(12, 2);
        builder.Property(c => c.Notas).HasMaxLength(500);

        builder.HasMany(c => c.Detalles)
            .WithOne()
            .HasForeignKey(d => d.CompraId);
        builder.Navigation(c => c.Detalles).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(c => c.UsuarioId);

        builder.HasIndex(c => c.Fecha);
        builder.ConfigurarAuditoria();
    }
}

public class CompraDetalleConfiguration : IEntityTypeConfiguration<CompraDetalle>
{
    public void Configure(EntityTypeBuilder<CompraDetalle> builder)
    {
        builder.ToTable("compra_detalles");
        builder.HasKey(d => d.Id);

        builder.Property(d => d.CostoUnitario).HasPrecision(12, 2);
        builder.Property(d => d.CostoPorPieza).HasPrecision(12, 4);

        builder.HasOne(d => d.Presentacion)
            .WithMany()
            .HasForeignKey(d => d.PresentacionId);

        builder.Ignore(d => d.Subtotal);
        builder.ConfigurarAuditoria();
    }
}
