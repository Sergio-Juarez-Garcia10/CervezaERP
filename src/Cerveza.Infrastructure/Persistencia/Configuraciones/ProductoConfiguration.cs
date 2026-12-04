using Cerveza.Domain.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cerveza.Infrastructure.Persistencia.Configuraciones;

public class ProductoConfiguration : IEntityTypeConfiguration<Producto>
{
    public void Configure(EntityTypeBuilder<Producto> builder)
    {
        builder.ToTable("productos");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Nombre).HasMaxLength(150).IsRequired();
        builder.Property(p => p.Marca).HasMaxLength(100);
        builder.Property(p => p.CostoPromedioPieza).HasPrecision(12, 4);

        builder.HasMany(p => p.Presentaciones)
            .WithOne(p => p.Producto)
            .HasForeignKey(p => p.ProductoId);
        builder.Navigation(p => p.Presentaciones).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.ConfigurarAuditoria();
    }
}

public class PresentacionConfiguration : IEntityTypeConfiguration<Presentacion>
{
    public void Configure(EntityTypeBuilder<Presentacion> builder)
    {
        builder.ToTable("presentaciones");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Nombre).HasMaxLength(50).IsRequired();
        builder.Property(p => p.PrecioVenta).HasPrecision(12, 2);

        builder.HasIndex(p => new { p.ProductoId, p.Nombre }).IsUnique();

        builder.ConfigurarAuditoria();
    }
}
