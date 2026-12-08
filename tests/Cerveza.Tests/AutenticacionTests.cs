using Cerveza.Application.Autenticacion;
using Cerveza.Domain.Entidades;
using Cerveza.Domain.Enums;
using Cerveza.Domain.Exceptions;
using Cerveza.Domain.Seguridad;

namespace Cerveza.Tests;

public class UsuarioTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 7, 15, 0, 0, TimeSpan.Zero);

    private static Usuario NuevoUsuario() => new("Ana.Lopez ", "Ana López", "hash:secreta123", RolUsuario.Empleado);

    [Fact]
    public void El_nombre_de_usuario_se_normaliza_a_minusculas_sin_espacios()
    {
        Assert.Equal("ana.lopez", NuevoUsuario().NombreUsuario);
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("con espacio")]
    [InlineData("acentó")]
    [InlineData("")]
    public void Rechaza_nombres_de_usuario_invalidos(string nombre)
    {
        Assert.Throws<ReglaDeNegocioException>(() => new Usuario(nombre, "Alguien", "hash", RolUsuario.Empleado));
    }

    [Fact]
    public void Cinco_intentos_fallidos_bloquean_la_cuenta_15_minutos()
    {
        var usuario = NuevoUsuario();

        for (var i = 0; i < Usuario.MaxIntentosFallidos - 1; i++)
            usuario.RegistrarIntentoFallido(Ahora);
        Assert.False(usuario.EstaBloqueado(Ahora));

        usuario.RegistrarIntentoFallido(Ahora);

        Assert.True(usuario.EstaBloqueado(Ahora));
        Assert.True(usuario.EstaBloqueado(Ahora.AddMinutes(14)));
        Assert.False(usuario.EstaBloqueado(Ahora.AddMinutes(16)));
    }

    [Fact]
    public void Un_acceso_exitoso_reinicia_los_intentos()
    {
        var usuario = NuevoUsuario();
        usuario.RegistrarIntentoFallido(Ahora);
        usuario.RegistrarIntentoFallido(Ahora);

        usuario.RegistrarAccesoExitoso(Ahora);

        Assert.Equal(0, usuario.IntentosFallidos);
        Assert.Equal(Ahora, usuario.UltimoAccesoEn);
    }

    [Fact]
    public void Cambiar_la_contrasena_cambia_el_sello_y_desbloquea()
    {
        var usuario = NuevoUsuario();
        var selloAnterior = usuario.SelloSeguridad;
        for (var i = 0; i < Usuario.MaxIntentosFallidos; i++)
            usuario.RegistrarIntentoFallido(Ahora);

        usuario.CambiarHashContrasena("hash:otra-contrasena");

        Assert.NotEqual(selloAnterior, usuario.SelloSeguridad);
        Assert.False(usuario.EstaBloqueado(Ahora));
    }

    [Fact]
    public void Desactivar_cambia_el_sello_para_cerrar_sesiones()
    {
        var usuario = NuevoUsuario();
        var selloAnterior = usuario.SelloSeguridad;

        usuario.Desactivar();

        Assert.False(usuario.Activo);
        Assert.NotEqual(selloAnterior, usuario.SelloSeguridad);
    }
}

public class PoliticaContrasenaTests
{
    [Theory]
    [InlineData("corta1")]
    [InlineData("12345678")]
    [InlineData("PASSWORD")]
    [InlineData("")]
    public void Rechaza_contrasenas_debiles(string contrasena)
    {
        Assert.Throws<ReglaDeNegocioException>(() => PoliticaContrasena.Validar(contrasena, "ana"));
    }

    [Fact]
    public void Rechaza_una_contrasena_igual_al_usuario()
    {
        Assert.Throws<ReglaDeNegocioException>(() => PoliticaContrasena.Validar("ana.lopez", "ana.lopez"));
    }

    [Fact]
    public void Acepta_una_frase_larga_sin_numeros()
    {
        PoliticaContrasena.Validar("mi cerveza favorita", "ana");
    }
}

public class IniciarSesionHandlerTests
{
    private readonly FakeUsuarioRepository _usuarios = new();
    private readonly FakeHasheador _hasheador = new();
    private readonly FakeBitacoraRepository _bitacora = new();
    private readonly RelojPrueba _reloj = new();
    private readonly IniciarSesionHandler _handler;

    public IniciarSesionHandlerTests()
    {
        _handler = new IniciarSesionHandler(_usuarios, _hasheador, _bitacora, new FakeUnitOfWork(), _reloj);
    }

    private Usuario Sembrar(string nombre = "ana", string contrasena = "secreta123", RolUsuario rol = RolUsuario.Empleado)
        => _usuarios.Sembrar(new Usuario(nombre, "Ana López", _hasheador.Hash(contrasena), rol));

    private static IniciarSesionComando Login(string usuario, string contrasena)
        => new(usuario, contrasena, "127.0.0.1");

    [Fact]
    public async Task Con_credenciales_correctas_devuelve_la_sesion_y_registra_el_acceso()
    {
        var ana = Sembrar(rol: RolUsuario.Dueno);

        var sesion = await _handler.EjecutarAsync(Login(" ANA ", "secreta123"));

        Assert.Equal(ana.Id, sesion.Id);
        Assert.Equal(RolUsuario.Dueno, sesion.Rol);
        Assert.Equal(ana.SelloSeguridad, sesion.SelloSeguridad);
        Assert.Equal(_reloj.Ahora, ana.UltimoAccesoEn);
        Assert.Equal(AccionesBitacora.InicioSesion, Assert.Single(_bitacora.Registros).Accion);
    }

    [Fact]
    public async Task Con_contrasena_incorrecta_falla_cuenta_el_intento_y_deja_bitacora()
    {
        var ana = Sembrar();

        await Assert.ThrowsAsync<CredencialesInvalidasException>(() =>
            _handler.EjecutarAsync(Login("ana", "equivocada")));

        Assert.Equal(1, ana.IntentosFallidos);
        var registro = Assert.Single(_bitacora.Registros);
        Assert.Equal(AccionesBitacora.InicioSesionFallido, registro.Accion);
        Assert.Equal(ana.Id, registro.UsuarioId);
    }

    [Fact]
    public async Task Con_un_usuario_inexistente_falla_igual_y_hace_la_verificacion_falsa()
    {
        await Assert.ThrowsAsync<CredencialesInvalidasException>(() =>
            _handler.EjecutarAsync(Login("nadie", "secreta123")));

        Assert.Equal(1, _hasheador.VerificacionesSinUsuario);
        Assert.Null(Assert.Single(_bitacora.Registros).UsuarioId);
    }

    [Fact]
    public async Task Tras_cinco_fallos_bloquea_aunque_despues_llegue_la_contrasena_correcta()
    {
        var ana = Sembrar();

        for (var i = 0; i < Usuario.MaxIntentosFallidos; i++)
            await Assert.ThrowsAsync<CredencialesInvalidasException>(() =>
                _handler.EjecutarAsync(Login("ana", "equivocada")));

        Assert.True(ana.EstaBloqueado(_reloj.Ahora));
        await Assert.ThrowsAsync<CredencialesInvalidasException>(() =>
            _handler.EjecutarAsync(Login("ana", "secreta123")));
    }

    [Fact]
    public async Task Pasado_el_bloqueo_se_puede_entrar_de_nuevo()
    {
        Sembrar();
        for (var i = 0; i < Usuario.MaxIntentosFallidos; i++)
            await Assert.ThrowsAsync<CredencialesInvalidasException>(() =>
                _handler.EjecutarAsync(Login("ana", "equivocada")));

        _reloj.Ahora = _reloj.Ahora.AddMinutes(16);

        var sesion = await _handler.EjecutarAsync(Login("ana", "secreta123"));
        Assert.Equal("ana", sesion.NombreUsuario);
    }

    [Fact]
    public async Task Una_cuenta_desactivada_no_puede_entrar()
    {
        var ana = Sembrar();
        ana.Desactivar();

        await Assert.ThrowsAsync<CredencialesInvalidasException>(() =>
            _handler.EjecutarAsync(Login("ana", "secreta123")));
    }
}

public class CambiarContrasenaHandlerTests
{
    private readonly FakeUsuarioRepository _usuarios = new();
    private readonly FakeHasheador _hasheador = new();
    private readonly FakeBitacoraRepository _bitacora = new();
    private readonly FakeUsuarioActual _actual = new();
    private readonly CambiarContrasenaHandler _handler;
    private readonly Usuario _ana;

    public CambiarContrasenaHandlerTests()
    {
        _ana = _usuarios.Sembrar(new Usuario("ana", "Ana López", _hasheador.Hash("secreta123"), RolUsuario.Empleado));
        _actual.Id = _ana.Id;
        _handler = new CambiarContrasenaHandler(_actual, _usuarios, _hasheador, _bitacora, new FakeUnitOfWork());
    }

    [Fact]
    public async Task Cambia_la_contrasena_y_renueva_el_sello()
    {
        var selloAnterior = _ana.SelloSeguridad;

        var sesion = await _handler.EjecutarAsync(new CambiarContrasenaComando("secreta123", "otra-clave-larga"));

        Assert.Equal("hash:otra-clave-larga", _ana.HashContrasena);
        Assert.NotEqual(selloAnterior, sesion.SelloSeguridad);
        Assert.Equal(AccionesBitacora.ContrasenaCambiada, Assert.Single(_bitacora.Registros).Accion);
    }

    [Fact]
    public async Task Exige_la_contrasena_actual_correcta()
    {
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            _handler.EjecutarAsync(new CambiarContrasenaComando("incorrecta", "otra-clave-larga")));

        Assert.Equal("hash:secreta123", _ana.HashContrasena);
    }

    [Fact]
    public async Task Rechaza_una_contrasena_nueva_debil_o_igual_a_la_actual()
    {
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            _handler.EjecutarAsync(new CambiarContrasenaComando("secreta123", "corta")));
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            _handler.EjecutarAsync(new CambiarContrasenaComando("secreta123", "secreta123")));
    }

    [Fact]
    public async Task Sin_sesion_lanza_credenciales_invalidas()
    {
        _actual.Id = null;

        await Assert.ThrowsAsync<CredencialesInvalidasException>(() =>
            _handler.EjecutarAsync(new CambiarContrasenaComando("secreta123", "otra-clave-larga")));
    }
}
