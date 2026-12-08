import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import type { ReactNode } from 'react';
import { registrarAlNoAutorizado } from '../api/cliente';
import { cerrarSesion, iniciarSesion, obtenerSesion } from '../api/servicios';
import type { Sesion } from '../api/tipos';

interface ContextoSesion {
  usuario: Sesion | null;
  cargando: boolean;
  esDueno: boolean;
  entrar: (usuario: string, contrasena: string) => Promise<void>;
  salir: () => Promise<void>;
}

const Contexto = createContext<ContextoSesion | null>(null);

export function SesionProvider({ children }: { children: ReactNode }) {
  const [usuario, setUsuario] = useState<Sesion | null>(null);
  const [cargando, setCargando] = useState(true);

  // Al abrir la aplicación, pregunta al servidor si ya hay una sesión abierta.
  useEffect(() => {
    obtenerSesion()
      .then(setUsuario)
      .catch(() => setUsuario(null))
      .finally(() => setCargando(false));
  }, []);

  // Si el servidor responde 401 en cualquier pantalla, la sesión terminó: vuelve al inicio de sesión.
  useEffect(() => {
    registrarAlNoAutorizado(() => setUsuario(null));
    return () => registrarAlNoAutorizado(null);
  }, []);

  const entrar = useCallback(async (nombre: string, contrasena: string) => {
    setUsuario(await iniciarSesion(nombre, contrasena));
  }, []);

  const salir = useCallback(async () => {
    try {
      await cerrarSesion();
    } finally {
      setUsuario(null);
    }
  }, []);

  const valor = useMemo<ContextoSesion>(
    () => ({ usuario, cargando, esDueno: usuario?.rol === 'Dueno', entrar, salir }),
    [usuario, cargando, entrar, salir]
  );

  return <Contexto.Provider value={valor}>{children}</Contexto.Provider>;
}

export function useSesion(): ContextoSesion {
  const contexto = useContext(Contexto);
  if (!contexto) throw new Error('useSesion debe usarse dentro de SesionProvider.');
  return contexto;
}
