namespace Cerveza.Domain.Common;

/// <summary>Campos de auditoría. Los llena la base de datos (default now() y trigger).</summary>
public abstract class EntidadAuditable
{
    public DateTimeOffset CreadoEn { get; protected set; }
    public DateTimeOffset ActualizadoEn { get; protected set; }
}

/// <summary>Entidad con llave bigint autoincremental.</summary>
public abstract class EntidadBase : EntidadAuditable
{
    public long Id { get; protected set; }
}
