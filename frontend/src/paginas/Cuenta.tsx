import { useState } from 'react';
import type { FormEvent } from 'react';
import { mensajeDe } from '../api/cliente';
import { cambiarContrasena } from '../api/servicios';
import { Aviso } from '../componentes/Aviso';
import { useSesion } from '../contexto/Sesion';

export default function Cuenta() {
  const { usuario } = useSesion();
  const [actual, setActual] = useState('');
  const [nueva, setNueva] = useState('');
  const [confirmacion, setConfirmacion] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [listo, setListo] = useState(false);
  const [enviando, setEnviando] = useState(false);

  async function guardar(e: FormEvent) {
    e.preventDefault();
    setError(null);
    setListo(false);

    if (nueva !== confirmacion) return setError('La confirmación no coincide con la contraseña nueva.');

    setEnviando(true);
    try {
      await cambiarContrasena(actual, nueva);
      setListo(true);
      setActual('');
      setNueva('');
      setConfirmacion('');
    } catch (err) {
      setError(mensajeDe(err));
    } finally {
      setEnviando(false);
    }
  }

  return (
    <section className="estrecho">
      <h2>Mi cuenta</h2>
      <p className="texto-suave">
        {usuario?.nombreCompleto} · usuario <strong>{usuario?.nombreUsuario}</strong> ·{' '}
        {usuario?.rol === 'Dueno' ? 'Dueño' : 'Empleado'}
      </p>

      <form className="panel formulario" onSubmit={guardar}>
        <h3>Cambiar contraseña</h3>

        <label className="campo">
          Contraseña actual
          <input type="password" autoComplete="current-password" value={actual} onChange={(e) => setActual(e.target.value)} />
        </label>
        <label className="campo">
          Contraseña nueva (mínimo 8 caracteres)
          <input type="password" autoComplete="new-password" value={nueva} onChange={(e) => setNueva(e.target.value)} />
        </label>
        <label className="campo">
          Repite la contraseña nueva
          <input
            type="password"
            autoComplete="new-password"
            value={confirmacion}
            onChange={(e) => setConfirmacion(e.target.value)}
          />
        </label>

        {error && <Aviso tipo="error">{error}</Aviso>}
        {listo && <Aviso tipo="exito">Contraseña actualizada.</Aviso>}

        <button type="submit" className="boton-principal" disabled={enviando || !actual || !nueva || !confirmacion}>
          {enviando ? 'Guardando…' : 'Guardar contraseña'}
        </button>
      </form>
    </section>
  );
}
