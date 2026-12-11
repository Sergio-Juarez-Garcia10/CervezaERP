import { useCallback, useState } from 'react';
import { obtenerReporteUtilidadDiaria } from '../api/servicios';
import { Aviso } from '../componentes/Aviso';
import { fechaHoy, formatoMoneda } from '../utils/formato';
import { useCargar } from '../utils/useCargar';

export default function Reporte() {
  const [fecha, setFecha] = useState(fechaHoy());

  // Cambia solo cuando cambia la fecha, así useCargar vuelve a consultar.
  const cargar = useCallback(() => obtenerReporteUtilidadDiaria(fecha), [fecha]);
  const { datos: reporte, error, cargando } = useCargar(cargar);

  return (
    <section>
      <div className="encabezado-seccion">
        <h2>Utilidad del día</h2>
        <label className="campo campo-fecha">
          Fecha
          <input type="date" value={fecha} max={fechaHoy()} onChange={(e) => e.target.value && setFecha(e.target.value)} />
        </label>
      </div>

      {error && <Aviso tipo="error">{error}</Aviso>}
      {cargando && !reporte && <p className="cargando">Calculando…</p>}

      {reporte && (
        <>
          <div className="tarjetas">
            <div className="tarjeta">
              <span className="tarjeta-titulo">Vendido</span>
              <strong className="tarjeta-valor">{formatoMoneda(reporte.totalVendido)}</strong>
              <span className="texto-suave">{reporte.numeroVentas} ventas</span>
            </div>
            <div className="tarjeta">
              <span className="tarjeta-titulo">Costo de lo vendido</span>
              <strong className="tarjeta-valor">{formatoMoneda(reporte.costoVentas)}</strong>
            </div>
            <div className="tarjeta">
              <span className="tarjeta-titulo">Utilidad bruta</span>
              <strong className="tarjeta-valor">{formatoMoneda(reporte.utilidad)}</strong>
              <span className="texto-suave">Margen {reporte.margenPorcentaje.toFixed(2)} %</span>
            </div>
            <div className="tarjeta">
              <span className="tarjeta-titulo">Gastos de operación</span>
              <strong className="tarjeta-valor">{formatoMoneda(reporte.gastosOperativos)}</strong>
              <span className="texto-suave">Renta, luz, sueldos…</span>
            </div>
            <div className="tarjeta tarjeta-destacada">
              <span className="tarjeta-titulo">Utilidad neta</span>
              <strong className="tarjeta-valor">{formatoMoneda(reporte.utilidadNeta)}</strong>
              <span className="texto-suave">Utilidad bruta − gastos</span>
            </div>
            <div className="tarjeta">
              <span className="tarjeta-titulo">Compras del día</span>
              <strong className="tarjeta-valor">{formatoMoneda(reporte.totalCompras)}</strong>
              <span className="texto-suave">Inversión en inventario</span>
            </div>
          </div>

          {reporte.numeroVentas === 0 ? (
            <Aviso tipo="info">No hay ventas registradas en esta fecha.</Aviso>
          ) : (
            <>
              <h3>Por presentación</h3>
              <div className="tabla-contenedor panel">
                <table>
                  <thead>
                    <tr>
                      <th>Producto</th>
                      <th>Presentación</th>
                      <th className="numero">Cantidad</th>
                      <th className="numero">Piezas</th>
                      <th className="numero">Vendido</th>
                      <th className="numero">Utilidad</th>
                    </tr>
                  </thead>
                  <tbody>
                    {reporte.porPresentacion.map((x, i) => (
                      <tr key={i}>
                        <td>{x.producto}</td>
                        <td>{x.presentacion}</td>
                        <td className="numero">{x.cantidad}</td>
                        <td className="numero">{x.piezas}</td>
                        <td className="numero">{formatoMoneda(x.total)}</td>
                        <td className="numero">{formatoMoneda(x.utilidad)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>

              <h3>Por método de pago</h3>
              <div className="tabla-contenedor panel">
                <table>
                  <thead>
                    <tr>
                      <th>Método</th>
                      <th className="numero">Ventas</th>
                      <th className="numero">Total</th>
                    </tr>
                  </thead>
                  <tbody>
                    {reporte.porMetodoPago.map((x) => (
                      <tr key={x.metodoPago}>
                        <td>{x.metodoPago}</td>
                        <td className="numero">{x.numeroVentas}</td>
                        <td className="numero">{formatoMoneda(x.total)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </>
          )}
        </>
      )}
    </section>
  );
}
