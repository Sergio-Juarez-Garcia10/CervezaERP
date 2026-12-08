import type { PresentacionSolicitud } from '../api/tipos';

/** Valores tal como se escriben en el formulario (texto), antes de validarlos. */
export interface BorradorPresentacion {
  nombre: string;
  piezas: string;
  precio: string;
  seCompra: boolean;
  seVende: boolean;
}

export const borradorVacio = (): BorradorPresentacion => ({
  nombre: '',
  piezas: '',
  precio: '',
  seCompra: false,
  seVende: true
});

/** Las tres presentaciones típicas de una cerveza de lata, para no capturarlas una por una. */
export const plantillaCerveza = (): BorradorPresentacion[] => [
  { nombre: 'Charola', piezas: '24', precio: '', seCompra: true, seVende: false },
  { nombre: 'Six-pack', piezas: '6', precio: '', seCompra: false, seVende: true },
  { nombre: 'Pieza', piezas: '1', precio: '', seCompra: false, seVende: true }
];

export function aSolicitud(b: BorradorPresentacion): { solicitud?: PresentacionSolicitud; error?: string } {
  const nombre = b.nombre.trim();
  const piezas = Number(b.piezas);
  const precio = b.precio.trim() === '' ? null : Number(b.precio);

  if (!nombre) return { error: 'Cada presentación necesita un nombre.' };
  if (!Number.isInteger(piezas) || piezas <= 0) return { error: `"${nombre}": las piezas deben ser un número entero mayor a cero.` };
  if (precio !== null && !(precio >= 0)) return { error: `"${nombre}": el precio no es válido.` };
  if (b.seVende && precio === null) return { error: `"${nombre}": si se vende, necesita un precio.` };

  return { solicitud: { nombre, piezas, precioVenta: precio, seCompra: b.seCompra, seVende: b.seVende } };
}

interface Props {
  valor: BorradorPresentacion;
  alCambiar: (valor: BorradorPresentacion) => void;
  /** Las piezas de una presentación existente no se pueden cambiar. */
  piezasBloqueadas?: boolean;
  alQuitar?: () => void;
}

export function EditorPresentacion({ valor, alCambiar, piezasBloqueadas, alQuitar }: Props) {
  const cambiar = <K extends keyof BorradorPresentacion>(campo: K, v: BorradorPresentacion[K]) =>
    alCambiar({ ...valor, [campo]: v });

  return (
    <div className="editor-presentacion">
      <label className="campo">
        Nombre
        <input type="text" maxLength={50} placeholder="Six-pack" value={valor.nombre} onChange={(e) => cambiar('nombre', e.target.value)} />
      </label>
      <label className="campo">
        Piezas
        <input
          type="number"
          inputMode="numeric"
          min="1"
          step="1"
          placeholder="6"
          value={valor.piezas}
          disabled={piezasBloqueadas}
          onChange={(e) => cambiar('piezas', e.target.value)}
        />
      </label>
      <label className="campo">
        Precio de venta
        <input
          type="number"
          inputMode="decimal"
          min="0"
          step="0.01"
          placeholder="140"
          value={valor.precio}
          onChange={(e) => cambiar('precio', e.target.value)}
        />
      </label>
      <div className="marcas">
        <label className="casilla">
          <input type="checkbox" checked={valor.seCompra} onChange={(e) => cambiar('seCompra', e.target.checked)} />
          Se compra
        </label>
        <label className="casilla">
          <input type="checkbox" checked={valor.seVende} onChange={(e) => cambiar('seVende', e.target.checked)} />
          Se vende
        </label>
      </div>
      {alQuitar && (
        <button type="button" className="boton-quitar" onClick={alQuitar} aria-label="Quitar presentación">
          ✕
        </button>
      )}
    </div>
  );
}
