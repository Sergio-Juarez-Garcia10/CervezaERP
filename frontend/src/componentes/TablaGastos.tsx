import { Fragment, useState } from 'react';
import { mensajeDe } from '../api/cliente';
import { anularGasto } from '../api/servicios';
import type { GastoResumen } from '../api/tipos';
import { textoCategoria } from '../utils/categoriasGasto';
import { formatoFechaHora, formatoMoneda } from '../utils/formato';
import { Aviso } from './Aviso';

interface Props {
  gastos: GastoResumen[];
  alCambiar: () => Promise<void>;
}

export function TablaGastos({ gastos, alCambiar }: Props) {
  const [anulando, setAnulando] = useState<number | null>(null);
  const [motivo, setMotivo] = useState('');
  const [error, setError] = useState<string | null>(null);

  async function confirmar(id: number) {
    setError(null);
    try {
      await anularGasto(id, motivo);
      setAnulando(null);
      setMotivo('');
      await alCambiar();
    } catch (e) {
      setError(mensajeDe(e));
    }
  }

  return (
    <>
      {error && <Aviso tipo="error">{error}</Aviso>}
      <div className="tabla-contenedor panel">
        <table>
          <thead>
            <tr>
              <th>Fecha</th>
              <th>Categoría</th>
              <th>Descripción</th>
              <th>Pagado a</th>
              <th>Método</th>
              <th className="numero">Monto</th>
              <th>Registró</th>
              <th />
            </tr>
          </thead>
          <tbody>
            {gastos.map((g) => (
              <Fragment key={g.id}>
                <tr className={g.anulado ? 'fila-anulada' : ''}>
                  <td>{formatoFechaHora(g.fecha)}</td>
                  <td>{textoCategoria(g.categoria)}</td>
                  <td className="notas">
                    {g.descripcion}
                    {g.notas && <span className="texto-suave"> · {g.notas}</span>}
                    {g.anulado && <span className="etiqueta"> Anulado: {g.motivoAnulacion}</span>}
                  </td>
                  <td>{g.beneficiario ?? '—'}</td>
                  <td>{g.metodoPago}</td>
                  <td className="numero">{formatoMoneda(g.monto)}</td>
                  <td>{g.usuario ?? '—'}</td>
                  <td className="acciones">
                    {!g.anulado && (
                      <button
                        type="button"
                        className="boton-chico"
                        onClick={() => {
                          setError(null);
                          setMotivo('');
                          setAnulando(g.id);
                        }}
                      >
                        Anular
                      </button>
                    )}
                  </td>
                </tr>
                {anulando === g.id && (
                  <tr>
                    <td colSpan={8}>
                      <div className="restablecer">
                        <input
                          type="text"
                          maxLength={200}
                          placeholder="¿Por qué se anula? (obligatorio)"
                          value={motivo}
                          onChange={(e) => setMotivo(e.target.value)}
                          aria-label="Motivo de la anulación"
                        />
                        <button type="button" className="boton-chico boton-chico-principal" disabled={!motivo.trim()} onClick={() => confirmar(g.id)}>
                          Anular gasto
                        </button>
                        <button type="button" className="boton-chico" onClick={() => setAnulando(null)}>
                          Cancelar
                        </button>
                      </div>
                    </td>
                  </tr>
                )}
              </Fragment>
            ))}
          </tbody>
        </table>
      </div>
    </>
  );
}
