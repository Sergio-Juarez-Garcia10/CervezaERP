import { useState } from 'react';
import { listarCortes, obtenerCortePreliminar } from '../api/servicios';
import type { CorteCajaResumen } from '../api/tipos';
import { Aviso } from '../componentes/Aviso';
import { FormularioCorte } from '../componentes/FormularioCorte';
import { TablaCortes } from '../componentes/TablaCortes';
import { formatoFechaHora, formatoMoneda } from '../utils/formato';
import { useCargar } from '../utils/useCargar';

export default function Corte() {
  const preliminar = useCargar(obtenerCortePreliminar);
  const historial = useCargar(listarCortes);
  const [ultimo, setUltimo] = useState<CorteCajaResumen | null>(null);

  async function alRegistrar(corte: CorteCajaResumen) {
    setUltimo(corte);
    // Empieza un periodo nuevo: se vuelve a calcular y se actualiza el historial.
    await Promise.all([preliminar.recargar(), historial.recargar()]);
  }

  const p = preliminar.datos;

  return (
    <section>
      <div className="encabezado-seccion">
        <h2>Corte de caja</h2>
        <button type="button" className="boton-secundario" onClick={preliminar.recargar} disabled={preliminar.cargando}>
          {preliminar.cargando ? 'Actualizando…' : 'Actualizar ventas'}
        </button>
      </div>

      {ultimo && (
        <Aviso tipo={ultimo.diferencia === 0 ? 'exito' : 'info'}>
          Corte cerrado: esperado {formatoMoneda(ultimo.efectivoEsperado)}, contado {formatoMoneda(ultimo.efectivoContado)}.{' '}
          {ultimo.diferencia === 0
            ? 'La caja cuadra.'
            : `${ultimo.diferencia < 0 ? 'Faltante' : 'Sobrante'} de ${formatoMoneda(Math.abs(ultimo.diferencia))}.`}
        </Aviso>
      )}

      {preliminar.error && <Aviso tipo="error">{preliminar.error}</Aviso>}
      {preliminar.cargando && !p && <p className="cargando">Calculando…</p>}

      {p && (
        <>
          <div className="tarjetas">
            <div className="tarjeta">
              <span className="tarjeta-titulo">Periodo abierto</span>
              <strong>{formatoFechaHora(p.desdeUtc)}</strong>
              <span className="texto-suave">hasta {formatoFechaHora(p.hastaUtc)}</span>
            </div>
            <div className="tarjeta tarjeta-destacada">
              <span className="tarjeta-titulo">Ventas en efectivo</span>
              <strong className="tarjeta-valor">{formatoMoneda(p.ventasEfectivo)}</strong>
              <span className="texto-suave">{p.numeroVentas} ventas en total</span>
            </div>
            <div className="tarjeta">
              <span className="tarjeta-titulo">Transferencia</span>
              <strong className="tarjeta-valor">{formatoMoneda(p.ventasTransferencia)}</strong>
            </div>
            <div className="tarjeta">
              <span className="tarjeta-titulo">Tarjeta</span>
              <strong className="tarjeta-valor">{formatoMoneda(p.ventasTarjeta)}</strong>
            </div>
            <div className="tarjeta">
              <span className="tarjeta-titulo">Gastos en efectivo</span>
              <strong className="tarjeta-valor">{formatoMoneda(p.gastosEfectivo)}</strong>
              <span className="texto-suave">Salieron de la caja</span>
            </div>
          </div>

          <FormularioCorte key={p.hastaUtc} preliminar={p} alRegistrar={alRegistrar} />
        </>
      )}

      <h3>Cortes anteriores</h3>
      {historial.error && <Aviso tipo="error">{historial.error}</Aviso>}
      {historial.datos && historial.datos.length === 0 && <Aviso tipo="info">Todavía no hay cortes.</Aviso>}
      {historial.datos && historial.datos.length > 0 && <TablaCortes cortes={historial.datos} />}
    </section>
  );
}
