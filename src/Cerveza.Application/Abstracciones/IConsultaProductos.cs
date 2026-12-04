using Cerveza.Application.Productos.ConsultarProductos;

namespace Cerveza.Application.Abstracciones;

/// <summary>Lado de lectura: devuelve datos ya listos para mostrar, sin cargar entidades.</summary>
public interface IConsultaProductos
{
    Task<IReadOnlyList<ProductoConsulta>> ListarAsync(bool incluirInactivos, CancellationToken ct = default);
}
