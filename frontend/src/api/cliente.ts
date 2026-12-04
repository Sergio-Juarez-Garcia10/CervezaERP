export class ErrorApi extends Error {
  readonly estado: number;

  constructor(mensaje: string, estado: number) {
    super(mensaje);
    this.name = 'ErrorApi';
    this.estado = estado;
  }
}

/** Convierte cualquier error en un texto para mostrar al usuario. */
export function mensajeDe(error: unknown): string {
  return error instanceof Error ? error.message : 'Ocurrió un error inesperado.';
}

async function leerMensaje(respuesta: Response): Promise<string> {
  try {
    const cuerpo = await respuesta.json();
    if (typeof cuerpo?.detail === 'string') return cuerpo.detail;

    // Errores de validación de ASP.NET: { errors: { campo: ["mensaje"] } }
    if (cuerpo?.errors && typeof cuerpo.errors === 'object') {
      const primero = Object.values(cuerpo.errors as Record<string, string[]>)[0]?.[0];
      if (primero) return primero;
    }
    if (typeof cuerpo?.title === 'string') return cuerpo.title;
  } catch {
    // la respuesta no traía JSON
  }

  return respuesta.status >= 500
    ? 'El servidor no respondió correctamente. ¿Está corriendo la API?'
    : `Error ${respuesta.status}.`;
}

async function solicitar<T>(ruta: string, init?: RequestInit): Promise<T> {
  let respuesta: Response;
  try {
    respuesta = await fetch(ruta, {
      ...init,
      headers: { 'Content-Type': 'application/json', ...init?.headers }
    });
  } catch {
    throw new ErrorApi('No se pudo conectar con el servidor.', 0);
  }

  if (!respuesta.ok) {
    throw new ErrorApi(await leerMensaje(respuesta), respuesta.status);
  }

  return (await respuesta.json()) as T;
}

export const obtener = <T,>(ruta: string) => solicitar<T>(ruta);

export const enviar = <T,>(ruta: string, cuerpo: unknown) =>
  solicitar<T>(ruta, { method: 'POST', body: JSON.stringify(cuerpo) });
