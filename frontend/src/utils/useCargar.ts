import { useCallback, useEffect, useState } from 'react';
import { mensajeDe } from '../api/cliente';

/**
 * Carga datos al abrir la pantalla y permite recargarlos.
 * `cargar` debe ser estable (una función del módulo o envuelta en useCallback).
 */
export function useCargar<T>(cargar: () => Promise<T>) {
  const [datos, setDatos] = useState<T | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [cargando, setCargando] = useState(true);

  const recargar = useCallback(async () => {
    setCargando(true);
    setError(null);
    try {
      setDatos(await cargar());
    } catch (e) {
      setError(mensajeDe(e));
    } finally {
      setCargando(false);
    }
  }, [cargar]);

  useEffect(() => {
    void recargar();
  }, [recargar]);

  return { datos, error, cargando, recargar };
}
