using Cerveza.Domain.Common;
using Cerveza.Domain.Exceptions;

namespace Cerveza.Domain.Entidades;

/// <summary>Stock actual de un producto, siempre en piezas.</summary>
public class Existencia : EntidadAuditable
{
    protected Existencia() { } // EF Core

    public Existencia(long productoId)
    {
        ProductoId = productoId;
    }

    public long ProductoId { get; private set; }
    public int Piezas { get; private set; }

    public bool HayDisponible(int piezas) => Piezas >= piezas;

    public void Entrar(int piezas)
    {
        if (piezas <= 0)
            throw new ReglaDeNegocioException("Las piezas que entran deben ser mayores a cero.");
        Piezas = checked(Piezas + piezas);
    }

    public void Salir(int piezas)
    {
        if (piezas <= 0)
            throw new ReglaDeNegocioException("Las piezas que salen deben ser mayores a cero.");
        if (!HayDisponible(piezas))
            throw new ReglaDeNegocioException($"Inventario insuficiente: hay {Piezas} piezas y se piden {piezas}.");
        Piezas -= piezas;
    }
}
