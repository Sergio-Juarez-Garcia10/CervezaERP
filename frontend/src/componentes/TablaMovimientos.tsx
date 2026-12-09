import { useCallback, useState } from 'react';
import { listarMovimientos } from '../api/servicios';
import type { TipoMovimiento } from '../api/tipos';
import { formatoFechaHora, formatoMoneda, formatoPiezasConSigno } from '../utils/formato';
import { useCargar } from '../utils/useCargar';
import { Aviso } from './Aviso';
import { MOTIVOS_MERMA } from './FormularioMerma';

const TEXTO_MOTIVO: Record<string, string> = {
  ...Object.fromEntries(MOTIVOS_MERMA.map((m) => [m.valor, m.texto.split(' (')[0]])),
  CONTEO_FISICO: 'Conteo físico'
};

const FILTROS: { valor: TipoMovimiento | ''; texto: string }[] = [
  { valor: '', texto: 'Todos' },
  { valor: 'Merma', texto: 'Mermas' },
  { valor: 'Ajuste', texto: 'Ajustes' },
  { valor: 'Compra', texto: 'Compras' },
  { valor: 'Venta', texto: 'Ventas' }
];

interface Props {
  /** Cambia cada vez que se registra algo, para volver a cargar la tabla. */
  version: number;
}

export function TablaMovimientos({ version }: Props) {
  const [tipo, setTipo] = useState<TipoMovimiento | ''>('');
  // "version" no se usa dentro: está en las dependencias para volver a consultar cuando se registra algo nuevo.
  // eslint-disable-next-line react-hooks/exhaustive-deps
  const cargar = useCallback(() => listarMovimientos(tipo || undefined), [tipo, version]);
  const { datos: movimientos, error, cargando } = useCargar(cargar);

  return (
    <section>
      <div className="encabezado-seccion">
        <h3>Historial de movimientos (últimos 30 días)</h3>
        <label className="campo campo-fecha">
          Mostrar
          <select value={tipo} onChange={(e) => setTipo(e.target.value as TipoMovimiento | '')}>
            {FILTROS.map((f) => (
              <option key={f.valor} value={f.valor}>
                {f.texto}
              </option>
            ))}
          </select>
        </label>
      </div>

      {error && <Aviso tipo="error">{error}</Aviso>}
      {cargando && !movimientos && <p className="cargando">Cargando…</p>}
      {movimientos && movimientos.length === 0 && <Aviso tipo="info">No hay movimientos en este periodo.</Aviso>}

      {movimientos && movimientos.length > 0 && (
        <div className="tabla-contenedor panel">
          <table>
            <thead>
              <tr>
                <th>Fecha</th>
                <th>Producto</th>
                <th>Tipo</th>
                <th>Motivo</th>
                <th className="numero">Piezas</th>
                <th className="numero">Valor</th>
                <th>Registró</th>
                <th>Notas</th>
              </tr>
            </thead>
            <tbody>
              {movimientos.map((m) => (
                <tr key={m.id}>
                  <td>{formatoFechaHora(m.fecha)}</td>
                  <td>{m.producto}</td>
                  <td>{m.tipo}</td>
                  <td>{m.motivo ? (TEXTO_MOTIVO[m.motivo] ?? m.motivo) : '—'}</td>
                  <td className={`numero ${m.piezas < 0 ? 'texto-error' : 'texto-ok'}`}>{formatoPiezasConSigno(m.piezas)}</td>
                  <td className="numero">{formatoMoneda(m.valor)}</td>
                  <td>{m.usuario ?? '—'}</td>
                  <td className="notas">{m.notas ?? ''}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  );
}
