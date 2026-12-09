import type { CorteCajaResumen } from '../api/tipos';
import { formatoFechaHora, formatoMoneda } from '../utils/formato';

export function TablaCortes({ cortes }: { cortes: CorteCajaResumen[] }) {
  return (
    <div className="tabla-contenedor panel">
      <table>
        <thead>
          <tr>
            <th>Cierre</th>
            <th>Registró</th>
            <th className="numero">Ventas</th>
            <th className="numero">Vendido</th>
            <th className="numero">Esperado</th>
            <th className="numero">Contado</th>
            <th className="numero">Diferencia</th>
            <th>Notas</th>
          </tr>
        </thead>
        <tbody>
          {cortes.map((c) => (
            <tr key={c.id}>
              <td>{formatoFechaHora(c.hastaUtc)}</td>
              <td>{c.usuario ?? '—'}</td>
              <td className="numero">{c.numeroVentas}</td>
              <td className="numero">{formatoMoneda(c.totalVendido)}</td>
              <td className="numero">{formatoMoneda(c.efectivoEsperado)}</td>
              <td className="numero">{formatoMoneda(c.efectivoContado)}</td>
              <td className={`numero ${c.diferencia === 0 ? 'texto-ok' : 'texto-error'}`}>
                {c.diferencia === 0 ? 'Cuadra' : `${c.diferencia < 0 ? 'Falta ' : 'Sobra '}${formatoMoneda(Math.abs(c.diferencia))}`}
              </td>
              <td className="notas">{c.notas ?? ''}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
