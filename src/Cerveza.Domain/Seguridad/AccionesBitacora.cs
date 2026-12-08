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
}
