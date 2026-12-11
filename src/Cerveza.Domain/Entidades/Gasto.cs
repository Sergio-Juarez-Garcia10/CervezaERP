using Cerveza.Domain.Common;
using Cerveza.Domain.Enums;
using Cerveza.Domain.Exceptions;

namespace Cerveza.Domain.Entidades;

/// <summary>
/// Dinero que salió del negocio: renta, luz, sueldos, fletes... Un gasto no se borra: si fue un error se anula
/// (queda registrado quién y por qué), y los gastos anulados no cuentan en ningún total.
/// </summary>
public class Gasto : EntidadBase
{
    public const decimal MontoMaximo = 10_000_000m;

    protected Gasto() // EF Core
    {
        Categoria = string.Empty;
        Descripcion = string.Empty;
    }

    private Gasto(
        DateTimeOffset fecha, string categoria, string descripcion, decimal monto,
        MetodoPago metodoPago, string? beneficiario, string? notas, long? usuarioId)
    {
        Fecha = fecha.ToUniversalTime();
        Categoria = categoria;
        Descripcion = descripcion;
        Monto = monto;
        MetodoPago = metodoPago;
        Beneficiario = beneficiario;
        Notas = notas;
        UsuarioId = usuarioId;
    }

    public DateTimeOffset Fecha { get; private set; }
    public string Categoria { get; private set; }
    public string Descripcion { get; private set; }
    public decimal Monto { get; private set; }
    public MetodoPago MetodoPago { get; private set; }

    /// <summary>A quién se le pagó (CFE, el dueño del local, un proveedor...).</summary>
    public string? Beneficiario { get; private set; }

    public string? Notas { get; private set; }
    public long? UsuarioId { get; private set; }

    public bool Anulado { get; private set; }
    public DateTimeOffset? AnuladoEn { get; private set; }
    public long? AnuladoPorUsuarioId { get; private set; }
    public string? MotivoAnulacion { get; private set; }

    public static Gasto Crear(
        DateTimeOffset fecha,
        string categoria,
        string descripcion,
        decimal monto,
        MetodoPago metodoPago,
        string? beneficiario,
        string? notas,
        long? usuarioId)
    {
        var categoriaNormalizada = (categoria ?? string.Empty).Trim().ToUpperInvariant();
        if (!CategoriasGasto.EsValida(categoriaNormalizada))
            throw new ReglaDeNegocioException("La categoría del gasto no es válida.");

        if (string.IsNullOrWhiteSpace(descripcion))
            throw new ReglaDeNegocioException("Escribe en qué se gastó (descripción).");
        if (descripcion.Trim().Length > 200)
            throw new ReglaDeNegocioException("La descripción no puede pasar de 200 caracteres.");

        if (monto <= 0)
            throw new ReglaDeNegocioException("El monto debe ser mayor a cero.");
        if (monto > MontoMaximo)
            throw new ReglaDeNegocioException("El monto es demasiado alto; revisa que no haya un error de captura.");

        if (!Enum.IsDefined(metodoPago))
            throw new ReglaDeNegocioException("El método de pago no es válido.");

        var beneficiarioLimpio = string.IsNullOrWhiteSpace(beneficiario) ? null : beneficiario.Trim();
        if (beneficiarioLimpio is { Length: > 100 })
            throw new ReglaDeNegocioException("El nombre de a quién se pagó no puede pasar de 100 caracteres.");

        var notasLimpias = string.IsNullOrWhiteSpace(notas) ? null : notas.Trim();
        if (notasLimpias is { Length: > 500 })
            throw new ReglaDeNegocioException("Las notas no pueden pasar de 500 caracteres.");

        return new Gasto(
            fecha, categoriaNormalizada, descripcion.Trim(), decimal.Round(monto, 2, MidpointRounding.AwayFromZero),
            metodoPago, beneficiarioLimpio, notasLimpias, usuarioId);
    }

    public void Anular(string motivo, long? usuarioId, DateTimeOffset ahora)
    {
        if (Anulado)
            throw new ReglaDeNegocioException("Este gasto ya estaba anulado.");
        if (string.IsNullOrWhiteSpace(motivo))
            throw new ReglaDeNegocioException("Explica por qué se anula el gasto.");
        if (motivo.Trim().Length > 200)
            throw new ReglaDeNegocioException("El motivo no puede pasar de 200 caracteres.");

        Anulado = true;
        MotivoAnulacion = motivo.Trim();
        AnuladoPorUsuarioId = usuarioId;
        AnuladoEn = ahora.ToUniversalTime();
    }
}
