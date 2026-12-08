using Cerveza.Application.Abstracciones;
using Cerveza.Domain.Entidades;
using Cerveza.Domain.Enums;
using Cerveza.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Cerveza.Infrastructure.Repositorios;

internal class UsuarioRepository : IUsuarioRepository
{
    private readonly AppDbContext _db;
    public UsuarioRepository(AppDbContext db) => _db = db;

    public Task<Usuario?> ObtenerPorIdAsync(long id, CancellationToken ct = default)
        => _db.Usuarios.FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<Usuario?> ObtenerPorNombreUsuarioAsync(string nombreUsuario, CancellationToken ct = default)
        => _db.Usuarios.FirstOrDefaultAsync(u => u.NombreUsuario == nombreUsuario, ct);

    public async Task<IReadOnlyList<Usuario>> ListarAsync(CancellationToken ct = default)
        => await _db.Usuarios.AsNoTracking().OrderBy(u => u.NombreUsuario).ToListAsync(ct);

    public Task<bool> ExisteAlgunoAsync(CancellationToken ct = default)
        => _db.Usuarios.AnyAsync(ct);

    public Task<int> ContarDuenosActivosAsync(CancellationToken ct = default)
        => _db.Usuarios.CountAsync(u => u.Rol == RolUsuario.Dueno && u.Activo, ct);

    public async Task AgregarAsync(Usuario usuario, CancellationToken ct = default)
        => await _db.Usuarios.AddAsync(usuario, ct);
}

internal class BitacoraRepository : IBitacoraRepository
{
    private readonly AppDbContext _db;
    public BitacoraRepository(AppDbContext db) => _db = db;

    public async Task AgregarAsync(RegistroBitacora registro, CancellationToken ct = default)
        => await _db.Bitacora.AddAsync(registro, ct);
}
