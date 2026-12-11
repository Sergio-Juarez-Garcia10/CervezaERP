using Cerveza.Domain.Entidades;
using Cerveza.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cerveza.Infrastructure.Persistencia.Configuraciones;

public class GastoConfiguration : IEntityTypeConfiguration<Gasto>
{
    public void Configure(EntityTypeBuilder<Gasto> builder)
    {
        builder.ToTable("gastos");
        builder.HasKey(g => g.Id);

        builder.Property(g => g.Categoria).HasMaxLength(30).IsRequired();
        builder.Property(g => g.Descripcion).HasMaxLength(200).IsRequired();
        builder.Property(g => g.Monto).HasPrecision(12, 2);
        builder.Property(g => g.Beneficiario).HasMaxLength(100);
        builder.Property(g => g.Notas).HasMaxLength(500);
        builder.Property(g => g.MotivoAnulacion).HasMaxLength(200);

        // En la BD se guarda como EFECTIVO, TRANSFERENCIA, TARJETA
        builder.Property(g => g.MetodoPago)
            .HasMaxLength(20)
            .HasConversion(
                v => v.ToString().ToUpperInvariant(),
                v => Enum.Parse<MetodoPago>(v, true));

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(g => g.UsuarioId);

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(g => g.AnuladoPorUsuarioId);

        builder.HasIndex(g => g.Fecha);
        builder.HasIndex(g => g.Categoria);
        builder.ConfigurarAuditoria();
    }
}
