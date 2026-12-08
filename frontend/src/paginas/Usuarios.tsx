import { useState } from 'react';
import type { FormEvent } from 'react';
import { mensajeDe } from '../api/cliente';
import { cambiarEstadoUsuario, crearUsuario, listarUsuarios, restablecerContrasena } from '../api/servicios';
import type { Rol, UsuarioResumen } from '../api/tipos';
import { Aviso } from '../componentes/Aviso';
import { useSesion } from '../contexto/Sesion';
import { formatoFechaHora } from '../utils/formato';
import { useCargar } from '../utils/useCargar';

const NOMBRE_ROL: Record<Rol, string> = { Dueno: 'Dueño', Empleado: 'Empleado' };

export default function Usuarios() {
  const { usuario: yo } = useSesion();
  const { datos: usuarios, error, cargando, recargar } = useCargar(listarUsuarios);

  const [nombreUsuario, setNombreUsuario] = useState('');
  const [nombreCompleto, setNombreCompleto] = useState('');
  const [contrasena, setContrasena] = useState('');
  const [rol, setRol] = useState<Rol>('Empleado');
  const [errorForm, setErrorForm] = useState<string | null>(null);
  const [creando, setCreando] = useState(false);

  const [aviso, setAviso] = useState<{ tipo: 'exito' | 'error'; texto: string } | null>(null);
  const [restableciendo, setRestableciendo] = useState<number | null>(null);
  const [nuevaContrasena, setNuevaContrasena] = useState('');

  async function crear(e: FormEvent) {
    e.preventDefault();
    setErrorForm(null);
    setAviso(null);
    setCreando(true);
    try {
      const creado = await crearUsuario({ nombreUsuario, nombreCompleto, contrasena, rol });
      setNombreUsuario('');
      setNombreCompleto('');
      setContrasena('');
      setRol('Empleado');
      setAviso({ tipo: 'exito', texto: `Usuario "${creado.nombreUsuario}" creado.` });
      await recargar();
    } catch (err) {
      setErrorForm(mensajeDe(err));
    } finally {
      setCreando(false);
    }
  }

  async function cambiarEstado(id: number, activo: boolean) {
    setAviso(null);
    try {
      const actualizado = await cambiarEstadoUsuario(id, activo);
      setAviso({
        tipo: 'exito',
        texto: `Usuario "${actualizado.nombreUsuario}" ${activo ? 'activado' : 'desactivado; su sesión se cerró'}.`
      });
      await recargar();
    } catch (err) {
      setAviso({ tipo: 'error', texto: mensajeDe(err) });
    }
  }

  async function guardarContrasena(id: number, nombre: string) {
    setAviso(null);
    try {
      await restablecerContrasena(id, nuevaContrasena);
      setAviso({ tipo: 'exito', texto: `Contraseña de "${nombre}" actualizada; su sesión se cerró.` });
      setRestableciendo(null);
      setNuevaContrasena('');
    } catch (err) {
      setAviso({ tipo: 'error', texto: mensajeDe(err) });
    }
  }

  return (
    <section>
      <h2>Usuarios</h2>

      <form className="panel formulario" onSubmit={crear}>
        <h3>Nuevo usuario</h3>
        <div className="fila">
          <label className="campo">
            Usuario
            <input
              type="text"
              autoCapitalize="none"
              autoComplete="off"
              placeholder="beto"
              value={nombreUsuario}
              onChange={(e) => setNombreUsuario(e.target.value)}
            />
          </label>
          <label className="campo">
            Nombre completo
            <input type="text" autoComplete="off" value={nombreCompleto} onChange={(e) => setNombreCompleto(e.target.value)} />
          </label>
        </div>
        <div className="fila">
          <label className="campo">
            Contraseña inicial (mínimo 8 caracteres)
            <input type="password" autoComplete="new-password" value={contrasena} onChange={(e) => setContrasena(e.target.value)} />
          </label>
          <label className="campo">
            Rol
            <select value={rol} onChange={(e) => setRol(e.target.value as Rol)}>
              <option value="Empleado">Empleado (vende y ve existencias)</option>
              <option value="Dueno">Dueño (acceso total)</option>
            </select>
          </label>
        </div>

        {errorForm && <Aviso tipo="error">{errorForm}</Aviso>}

        <button
          type="submit"
          className="boton-secundario"
          disabled={creando || !nombreUsuario.trim() || !nombreCompleto.trim() || !contrasena}
        >
          {creando ? 'Creando…' : 'Crear usuario'}
        </button>
      </form>

      {aviso && <Aviso tipo={aviso.tipo}>{aviso.texto}</Aviso>}
      {error && <Aviso tipo="error">{error}</Aviso>}
      {cargando && !usuarios && <p className="cargando">Cargando usuarios…</p>}

      {usuarios && (
        <div className="tabla-contenedor panel">
          <table>
            <thead>
              <tr>
                <th>Usuario</th>
                <th>Nombre</th>
                <th>Rol</th>
                <th>Estado</th>
                <th>Último acceso</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {usuarios.map((u) => (
                <FilaUsuario
                  key={u.id}
                  esYo={u.id === yo?.id}
                  usuario={u}
                  restableciendo={restableciendo === u.id}
                  nuevaContrasena={nuevaContrasena}
                  alCambiarNuevaContrasena={setNuevaContrasena}
                  alAbrirRestablecer={() => {
                    setRestableciendo(u.id);
                    setNuevaContrasena('');
                  }}
                  alCancelarRestablecer={() => setRestableciendo(null)}
                  alGuardarContrasena={() => guardarContrasena(u.id, u.nombreUsuario)}
                  alCambiarEstado={() => cambiarEstado(u.id, !u.activo)}
                />
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  );
}

interface FilaProps {
  usuario: UsuarioResumen;
  esYo: boolean;
  restableciendo: boolean;
  nuevaContrasena: string;
  alCambiarNuevaContrasena: (valor: string) => void;
  alAbrirRestablecer: () => void;
  alCancelarRestablecer: () => void;
  alGuardarContrasena: () => void;
  alCambiarEstado: () => void;
}

function FilaUsuario(p: FilaProps) {
  const u = p.usuario;

  return (
    <>
      <tr>
        <td>
          <strong>{u.nombreUsuario}</strong>
          {p.esYo && <span className="etiqueta etiqueta-neutra">tú</span>}
        </td>
        <td>{u.nombreCompleto}</td>
        <td>{NOMBRE_ROL[u.rol]}</td>
        <td>{u.activo ? <span className="etiqueta etiqueta-ok">Activo</span> : <span className="etiqueta">Inactivo</span>}</td>
        <td>{formatoFechaHora(u.ultimoAccesoEn)}</td>
        <td className="acciones">
          <button type="button" className="boton-chico" onClick={p.alAbrirRestablecer}>
            Nueva contraseña
          </button>
          <button type="button" className="boton-chico" onClick={p.alCambiarEstado} disabled={p.esYo && u.activo}>
            {u.activo ? 'Desactivar' : 'Activar'}
          </button>
        </td>
      </tr>
      {p.restableciendo && (
        <tr>
          <td colSpan={6}>
            <div className="restablecer">
              <input
                type="password"
                autoComplete="new-password"
                placeholder={`Nueva contraseña para ${u.nombreUsuario}`}
                value={p.nuevaContrasena}
                onChange={(e) => p.alCambiarNuevaContrasena(e.target.value)}
              />
              <button type="button" className="boton-chico boton-chico-principal" onClick={p.alGuardarContrasena} disabled={!p.nuevaContrasena}>
                Guardar
              </button>
              <button type="button" className="boton-chico" onClick={p.alCancelarRestablecer}>
                Cancelar
              </button>
            </div>
          </td>
        </tr>
      )}
    </>
  );
}
