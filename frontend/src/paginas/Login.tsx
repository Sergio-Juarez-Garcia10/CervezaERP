import { useState } from 'react';
import type { FormEvent } from 'react';
import { mensajeDe } from '../api/cliente';
import { Aviso } from '../componentes/Aviso';
import { useSesion } from '../contexto/Sesion';

export default function Login() {
  const { entrar } = useSesion();
  const [usuario, setUsuario] = useState('');
  const [contrasena, setContrasena] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [enviando, setEnviando] = useState(false);

  async function enviar(e: FormEvent) {
    e.preventDefault();
    setError(null);
    setEnviando(true);
    try {
      await entrar(usuario, contrasena);
    } catch (err) {
      setError(mensajeDe(err));
      setContrasena('');
      setEnviando(false);
    }
  }

  return (
    <div className="login">
      <form className="panel login-tarjeta" onSubmit={enviar}>
        <h1>🍺 Cerveza ERP</h1>
        <p className="texto-suave">Inicia sesión para continuar.</p>

        <label className="campo">
          Usuario
          <input
            type="text"
            autoComplete="username"
            autoCapitalize="none"
            autoCorrect="off"
            autoFocus
            value={usuario}
            onChange={(e) => setUsuario(e.target.value)}
          />
        </label>

        <label className="campo">
          Contraseña
          <input
            type="password"
            autoComplete="current-password"
            value={contrasena}
            onChange={(e) => setContrasena(e.target.value)}
          />
        </label>

        {error && <Aviso tipo="error">{error}</Aviso>}

        <button type="submit" className="boton-principal" disabled={enviando || !usuario.trim() || !contrasena}>
          {enviando ? 'Entrando…' : 'Entrar'}
        </button>
      </form>
    </div>
  );
}
