using Cerveza.Domain.Entidades;
using Cerveza.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cerveza.Infrastructure.Persistencia.Configuraciones;

public class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("usuarios");
        builder.HasKey(u => u.Id);

        builder.Property(u => u.NombreUsuario).HasMaxLength(30).IsRequired();
        builder.Property(u => u.NombreCompleto).HasMaxLength(100).IsRequired();
        builder.Property(u => u.HashContrasena).HasMaxLength(500).IsRequired();
        builder.Property(u => u.SelloSeguridad).HasMaxLength(36).IsRequired();

        // En la BD se guarda como DUENO, EMPLEADO
        builder.Property(u => u.Rol)
            .HasMaxLength(10)
            .HasConversion(
                v => v.ToString().ToUpperInvariant(),
                v => Enum.Parse<RolUsuario>(v, true));

        builder.HasIndex(u => u.NombreUsuario).IsUnique();
        builder.ConfigurarAuditoria();
    }
}

public class RegistroBitacoraConfiguration : IEntityTypeConfiguration<RegistroBitacora>
{
    public void Configure(EntityTypeBuilder<RegistroBitacora> builder)
    {
        builder.ToTable("bitacora");
        builder.HasKey(b => b.Id);

        builder.Property(b => b.Accion).HasMaxLength(50).IsRequired();
        builder.Property(b => b.Detalle).HasMaxLength(500);

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(b => b.UsuarioId);

        builder.HasIndex(b => b.CreadoEn);
        builder.ConfigurarAuditoria();
    }
}
