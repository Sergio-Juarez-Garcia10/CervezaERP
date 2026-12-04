using Cerveza.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cerveza.Infrastructure.Persistencia.Configuraciones;

internal static class AuditoriaExtensions
{
    /// <summary>
    /// creado_en y actualizado_en los maneja PostgreSQL (default now() + trigger),
    /// EF Core solo los lee.
    /// </summary>
    public static void ConfigurarAuditoria<T>(this EntityTypeBuilder<T> builder) where T : EntidadAuditable
    {
        builder.Property(e => e.CreadoEn)
            .HasDefaultValueSql("now()")
            .ValueGeneratedOnAdd();

        builder.Property(e => e.ActualizadoEn)
            .HasDefaultValueSql("now()")
            .ValueGeneratedOnAddOrUpdate();
    }
}
