using Cerveza.Application.Usuarios;
using Cerveza.Domain.Entidades;
using Cerveza.Domain.Enums;
using Cerveza.Domain.Exceptions;
using Cerveza.Domain.Seguridad;

namespace Cerveza.Tests;

public class GestionUsuariosTests
{
    private readonly FakeUsuarioRepository _usuarios = new();
    private readonly FakeHasheador _hasheador = new();
    private readonly FakeBitacoraRepository _bitacora = new();
    private readonly FakeUnitOfWork _unidad = new();
    private readonly FakeUsuarioActual _actual = new();
    private readonly Usuario _dueno;

    public GestionUsuariosTests()
    {
        _dueno = _usuarios.Sembrar(new Usuario("sergio", "Sergio", _hasheador.Hash("clave-del-dueno"), RolUsuario.Dueno));
        _actual.Id = _dueno.Id;
        _actual.EsDueno = true;
    }

    private CrearUsuarioHandler Crear() => new(_actual, _usuarios, _hasheador, _bitacora, _unidad);
    private CambiarEstadoUsuarioHandler CambiarEstado() => new(_actual, _usuarios, _bitacora, _unidad);
    private RestablecerContrasenaHandler Restablecer() => new(_actual, _usuarios, _hasheador, _bitacora, _unidad);

    [Fact]
    public async Task Crea_un_empleado_con_la_contrasena_hasheada_y_deja_bitacora()
    {
        var resumen = await Crear().EjecutarAsync(
            new CrearUsuarioComando(" Beto ", "Beto Ramírez", "clave-de-beto", RolUsuario.Empleado));

        Assert.Equal("beto", resumen.NombreUsuario);
        Assert.Equal(RolUsuario.Empleado, resumen.Rol);

        var guardado = _usuarios.Usuarios.Single(u => u.NombreUsuario == "beto");
        Assert.NotEqual("clave-de-beto", guardado.HashContrasena);

        var registro = Assert.Single(_bitacora.Registros);
        Assert.Equal(AccionesBitacora.UsuarioCreado, registro.Accion);
        Assert.Equal(_dueno.Id, registro.UsuarioId);
    }

    [Fact]
    public async Task No_permite_un_nombre_de_usuario_repetido()
    {
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            Crear().EjecutarAsync(new CrearUsuarioComando("SERGIO", "Otro Sergio", "clave-larga-1", RolUsuario.Empleado)));
    }

    [Fact]
    public async Task No_permite_contrasenas_debiles()
    {
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            Crear().EjecutarAsync(new CrearUsuarioComando("beto", "Beto", "1234", RolUsuario.Empleado)));
    }

    [Fact]
    public async Task No_puedes_desactivar_tu_propia_cuenta()
    {
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            CambiarEstado().EjecutarAsync(new CambiarEstadoUsuarioComando(_dueno.Id, false)));

        Assert.True(_dueno.Activo);
    }

    [Fact]
    public async Task Debe_quedar_al_menos_un_dueno_activo()
    {
        var segundoDueno = _usuarios.Sembrar(new Usuario("lupe", "Lupe", _hasheador.Hash("clave-de-lupe"), RolUsuario.Dueno));
        _actual.Id = segundoDueno.Id;

        // Con dos dueños activos, uno puede desactivar al otro...
        await CambiarEstado().EjecutarAsync(new CambiarEstadoUsuarioComando(_dueno.Id, false));
        Assert.False(_dueno.Activo);

        // ...pero el último que queda no se puede desactivar (ni a sí mismo ni desde otra cuenta).
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            CambiarEstado().EjecutarAsync(new CambiarEstadoUsuarioComando(segundoDueno.Id, false)));
    }

    [Fact]
    public async Task Desactivar_a_un_empleado_cierra_sus_sesiones_y_se_puede_reactivar()
    {
        var beto = _usuarios.Sembrar(new Usuario("beto", "Beto", _hasheador.Hash("clave-de-beto"), RolUsuario.Empleado));
        var selloAnterior = beto.SelloSeguridad;

        await CambiarEstado().EjecutarAsync(new CambiarEstadoUsuarioComando(beto.Id, false));
        Assert.False(beto.Activo);
        Assert.NotEqual(selloAnterior, beto.SelloSeguridad);

        await CambiarEstado().EjecutarAsync(new CambiarEstadoUsuarioComando(beto.Id, true));
        Assert.True(beto.Activo);

        Assert.Equal(
            new[] { AccionesBitacora.UsuarioDesactivado, AccionesBitacora.UsuarioActivado },
            _bitacora.Registros.Select(r => r.Accion).ToArray());
    }

    [Fact]
    public async Task Cambiar_el_estado_de_un_usuario_inexistente_lanza_no_encontrado()
    {
        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() =>
            CambiarEstado().EjecutarAsync(new CambiarEstadoUsuarioComando(999, false)));
    }

    [Fact]
    public async Task Restablecer_la_contrasena_la_cambia_desbloquea_y_cierra_sesiones()
    {
        var beto = _usuarios.Sembrar(new Usuario("beto", "Beto", _hasheador.Hash("clave-de-beto"), RolUsuario.Empleado));
        for (var i = 0; i < Usuario.MaxIntentosFallidos; i++)
            beto.RegistrarIntentoFallido(DateTimeOffset.UtcNow);
        var selloAnterior = beto.SelloSeguridad;

        await Restablecer().EjecutarAsync(new RestablecerContrasenaComando(beto.Id, "nueva-clave-larga"));

        Assert.Equal("hash:nueva-clave-larga", beto.HashContrasena);
        Assert.False(beto.EstaBloqueado(DateTimeOffset.UtcNow));
        Assert.NotEqual(selloAnterior, beto.SelloSeguridad);
        Assert.Equal(AccionesBitacora.ContrasenaRestablecida, Assert.Single(_bitacora.Registros).Accion);
    }

    [Fact]
    public async Task Restablecer_exige_una_contrasena_valida()
    {
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            Restablecer().EjecutarAsync(new RestablecerContrasenaComando(_dueno.Id, "123")));
    }
}

public class CrearDuenoInicialHandlerTests
{
    private readonly FakeUsuarioRepository _usuarios = new();
    private readonly FakeHasheador _hasheador = new();
    private readonly FakeBitacoraRepository _bitacora = new();

    private CrearDuenoInicialHandler Handler() => new(_usuarios, _hasheador, _bitacora, new FakeUnitOfWork());

    [Fact]
    public async Task Crea_al_dueno_cuando_no_hay_usuarios()
    {
        var creado = await Handler().EjecutarAsync("sergio", "Sergio Juárez", "una-clave-larga");

        Assert.True(creado);
        var usuario = Assert.Single(_usuarios.Usuarios);
        Assert.Equal(RolUsuario.Dueno, usuario.Rol);
        Assert.Equal(AccionesBitacora.UsuarioInicialCreado, Assert.Single(_bitacora.Registros).Accion);
    }

    [Fact]
    public async Task No_hace_nada_si_ya_existen_usuarios()
    {
        _usuarios.Sembrar(new Usuario("ana", "Ana", "hash", RolUsuario.Empleado));

        var creado = await Handler().EjecutarAsync("sergio", "Sergio", "una-clave-larga");

        Assert.False(creado);
        Assert.Single(_usuarios.Usuarios);
    }

    [Fact]
    public async Task Rechaza_una_contrasena_debil()
    {
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            Handler().EjecutarAsync("sergio", "Sergio", "123"));
    }
}
