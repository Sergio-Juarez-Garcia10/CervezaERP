namespace Cerveza.Domain.Seguridad;

/// <summary>Nombres de las acciones que se registran en la bitácora.</summary>
public static class AccionesBitacora
{
    public const string InicioSesion = "INICIO_SESION";
    public const string InicioSesionFallido = "INICIO_SESION_FALLIDO";
    public const string ContrasenaCambiada = "CONTRASENA_CAMBIADA";
    public const string ContrasenaRestablecida = "CONTRASENA_RESTABLECIDA";
    public const string UsuarioCreado = "USUARIO_CREADO";
    public const string UsuarioActivado = "USUARIO_ACTIVADO";
    public const string UsuarioDesactivado = "USUARIO_DESACTIVADO";
    public const string UsuarioInicialCreado = "USUARIO_INICIAL_CREADO";

    // Inventario y caja
    public const string MermaRegistrada = "MERMA_REGISTRADA";
    public const string AjusteInventario = "AJUSTE_INVENTARIO";
    public const string CorteCaja = "CORTE_CAJA";
    public const string GastoRegistrado = "GASTO_REGISTRADO";
    public const string GastoAnulado = "GASTO_ANULADO";

    // Catálogo
    public const string ProductoCreado = "PRODUCTO_CREADO";
    public const string ProductoActualizado = "PRODUCTO_ACTUALIZADO";
    public const string ProductoActivado = "PRODUCTO_ACTIVADO";
    public const string ProductoDesactivado = "PRODUCTO_DESACTIVADO";
    public const string PresentacionCreada = "PRESENTACION_CREADA";
    public const string PresentacionActualizada = "PRESENTACION_ACTUALIZADA";
    public const string PresentacionActivada = "PRESENTACION_ACTIVADA";
    public const string PresentacionDesactivada = "PRESENTACION_DESACTIVADA";
}
