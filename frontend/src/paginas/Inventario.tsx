import { listarProductos } from '../api/servicios';
import { Aviso } from '../componentes/Aviso';
import { formatoMoneda, formatoMonedaPrecisa } from '../utils/formato';
import { useCargar } from '../utils/useCargar';

export default function Inventario() {
  const { datos: productos, error, cargando, recargar } = useCargar(listarProductos);

  if (cargando && !productos) return <p className="cargando">Cargando inventario…</p>;
  if (error && !productos) return <Aviso tipo="error">{error}</Aviso>;

  // Los empleados reciben costos y valores nulos: solo el dueño los ve.
  const verCostos = (productos ?? []).some((p) => p.valorInventario !== null);
  const valorTotal = (productos ?? []).reduce((suma, p) => suma + (p.valorInventario ?? 0), 0);

  return (
    <section>
      <div className="encabezado-seccion">
        <h2>Inventario</h2>
        <button type="button" className="boton-secundario" onClick={recargar} disabled={cargando}>
          {cargando ? 'Actualizando…' : 'Actualizar'}
        </button>
      </div>

      {error && <Aviso tipo="error">{error}</Aviso>}

      {verCostos && (
        <div className="tarjetas">
          <div className="tarjeta">
            <span className="tarjeta-titulo">Valor del inventario</span>
            <strong className="tarjeta-valor">{formatoMoneda(valorTotal)}</strong>
          </div>
        </div>
      )}

      {(productos ?? []).map((p) => (
        <article key={p.id} className="panel producto">
          <header className="encabezado-seccion">
            <div>
              <h3>{p.nombre}</h3>
              {p.marca && <span className="texto-suave">{p.marca}</span>}
            </div>
            {!p.activo && <span className="etiqueta">Inactivo</span>}
          </header>

          <dl className="datos">
            <div>
              <dt>Existencia</dt>
              <dd>{p.existenciaPiezas} piezas</dd>
            </div>
            {p.costoPromedioPieza !== null && (
              <div>
                <dt>Costo promedio</dt>
                <dd>{formatoMonedaPrecisa(p.costoPromedioPieza)} / pieza</dd>
              </div>
            )}
            {p.valorInventario !== null && (
              <div>
                <dt>Valor</dt>
                <dd>{formatoMoneda(p.valorInventario)}</dd>
              </div>
            )}
          </dl>

          <div className="tabla-contenedor">
            <table>
              <thead>
                <tr>
                  <th>Presentación</th>
                  <th className="numero">Piezas</th>
                  <th className="numero">Precio de venta</th>
                  <th className="numero">Disponibles</th>
                </tr>
              </thead>
              <tbody>
                {p.presentaciones.map((x) => (
                  <tr key={x.id}>
                    <td>{x.nombre}</td>
                    <td className="numero">{x.piezas}</td>
                    <td className="numero">{x.precioVenta === null ? '—' : formatoMoneda(x.precioVenta)}</td>
                    <td className="numero">{x.disponibles}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </article>
      ))}

      {(productos ?? []).length === 0 && <Aviso tipo="info">Todavía no hay productos registrados.</Aviso>}
    </section>
  );
}
