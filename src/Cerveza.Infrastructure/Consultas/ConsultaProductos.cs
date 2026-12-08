using Cerveza.Application.Abstracciones;
using Cerveza.Application.Productos.ConsultarProductos;
using Cerveza.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Cerveza.Infrastructure.Consultas;

internal class ConsultaProductos : IConsultaProductos
{
    private readonly AppDbContext _db;
    public ConsultaProductos(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<ProductoConsulta>> ListarAsync(bool incluirInactivos, CancellationToken ct = default)
    {
        var productos = await _db.Productos.AsNoTracking()
            .Where(p => incluirInactivos || p.Activo)
            .OrderBy(p => p.Nombre)
            .Select(p => new
            {
                p.Id,
                p.Nombre,
                p.Marca,
                p.CostoPromedioPieza,
                p.Activo,
                Presentaciones = p.Presentaciones
                    .Where(x => incluirInactivos || x.Activo)
                    .OrderByDescending(x => x.Piezas)
                    .Select(x => new { x.Id, x.Nombre, x.Piezas, x.PrecioVenta, x.SeCompra, x.SeVende, x.Activo })
                    .ToList()
            })
            .ToListAsync(ct);

        var existencias = await _db.Existencias.AsNoTracking()
            .ToDictionaryAsync(e => e.ProductoId, e => e.Piezas, ct);

        return productos.Select(p =>
        {
            var piezas = existencias.GetValueOrDefault(p.Id);

            return new ProductoConsulta(
                p.Id,
                p.Nombre,
                p.Marca,
                p.CostoPromedioPieza,
                piezas,
                decimal.Round(piezas * p.CostoPromedioPieza, 2, MidpointRounding.AwayFromZero),
                p.Activo,
                p.Presentaciones
                    .Select(x => new PresentacionConsulta(
                        x.Id, x.Nombre, x.Piezas, x.PrecioVenta, x.SeCompra, x.SeVende, piezas / x.Piezas, x.Activo))
                    .ToList());
        }).ToList();
    }
}
