import { useMemo, useState } from 'react';
import { mensajeDe } from '../api/cliente';
import { listarProductos, registrarVenta } from '../api/servicios';
import type { MetodoPago, RegistrarVentaResultado } from '../api/tipos';
import { Aviso } from '../componentes/Aviso';
import { formatoMoneda } from '../utils/formato';
import { useCargar } from '../utils/useCargar';

interface Articulo {
  productoId: number;
  producto: string;
  presentacionId: number;
  nombre: string;
  piezas: number;
  precio: number;
  existenciaPiezas: number;
}

const METODOS: MetodoPago[] = ['Efectivo', 'Transferencia', 'Tarjeta'];

export default function Vender() {
  const { datos: productos, error, cargando, recargar } = useCargar(listarProductos);

  const [carrito, setCarrito] = useState<Record<number, number>>({});
  const [metodoPago, setMetodoPago] = useState<MetodoPago>('Efectivo');
  const [enviando, setEnviando] = useState(false);
  const [errorVenta, setErrorVenta] = useState<string | null>(null);
  const [ultimaVenta, setUltimaVenta] = useState<RegistrarVentaResultado | null>(null);

  // Todo lo que se puede vender: presentaciones con precio, de cada producto.
  const articulos = useMemo<Articulo[]>(
    () =>
      (productos ?? []).flatMap((p) =>
        p.presentaciones
          .filter((x) => x.seVende && x.precioVenta !== null)
          .map((x) => ({
            productoId: p.id,
            producto: p.nombre,
            presentacionId: x.id,
            nombre: x.nombre,
            piezas: x.piezas,
            precio: x.precioVenta as number,
            existenciaPiezas: p.existenciaPiezas
          }))
      ),
    [productos]
  );

  const lineas = articulos
    .filter((a) => (carrito[a.presentacionId] ?? 0) > 0)
    .map((articulo) => ({ articulo, cantidad: carrito[articulo.presentacionId] }));

  const total = lineas.reduce((suma, l) => suma + l.cantidad * l.articulo.precio, 0);

  const piezasEnCarrito = (productoId: number) =>
    lineas
      .filter((l) => l.articulo.productoId === productoId)
      .reduce((suma, l) => suma + l.cantidad * l.articulo.piezas, 0);

  // Aviso rápido en pantalla; el servidor vuelve a validar el inventario de todos modos.
  const puedeAgregar = (a: Articulo) => piezasEnCarrito(a.productoId) + a.piezas <= a.existenciaPiezas;

  function cambiar(presentacionId: number, delta: number) {
    setUltimaVenta(null);
    setCarrito((actual) => {
      const nueva = Math.max(0, (actual[presentacionId] ?? 0) + delta);
      const { [presentacionId]: _quitada, ...resto } = actual;
      return nueva === 0 ? resto : { ...resto, [presentacionId]: nueva };
    });
  }

  async function cobrar() {
    setEnviando(true);
    setErrorVenta(null);
    setUltimaVenta(null);
    try {
      const resultado = await registrarVenta({
        metodoPago,
        detalles: lineas.map((l) => ({
          presentacionId: l.articulo.presentacionId,
          cantidad: l.cantidad
        }))
      });
      setUltimaVenta(resultado);
      setCarrito({});
      await recargar();
    } catch (e) {
      setErrorVenta(mensajeDe(e));
    } finally {
      setEnviando(false);
    }
  }

  if (cargando && !productos) return <p className="cargando">Cargando productos…</p>;
  if (error && !productos) return <Aviso tipo="error">{error}</Aviso>;

  return (
    <div className="dos-columnas">
      <section>
        <h2>Vender</h2>
        {error && <Aviso tipo="error">{error}</Aviso>}
        {articulos.length === 0 && (
          <Aviso tipo="info">No hay presentaciones a la venta. Revisa el catálogo de productos.</Aviso>
        )}

        <div className="botones-venta">
          {articulos.map((a) => {
            const agotado = a.existenciaPiezas < a.piezas;
            return (
              <button
                key={a.presentacionId}
                type="button"
                className="boton-articulo"
                disabled={agotado || !puedeAgregar(a)}
                onClick={() => cambiar(a.presentacionId, 1)}
              >
                <span className="articulo-nombre">{a.nombre}</span>
                <span className="articulo-producto">{a.producto}</span>
                <span className="articulo-precio">{formatoMoneda(a.precio)}</span>
                <span className="articulo-stock">
                  {agotado ? 'Agotado' : `${Math.floor(a.existenciaPiezas / a.piezas)} disponibles`}
                </span>
              </button>
            );
          })}
        </div>
      </section>

      <aside className="panel">
        <h3>Cuenta</h3>

        {lineas.length === 0 ? (
          <p className="texto-suave">Toca un producto para agregarlo.</p>
        ) : (
          <ul className="lista-carrito">
            {lineas.map(({ articulo, cantidad }) => (
              <li key={articulo.presentacionId}>
                <div className="carrito-info">
                  <strong>{articulo.nombre}</strong>
                  <span className="texto-suave">{formatoMoneda(articulo.precio)} c/u</span>
                </div>
                <div className="cantidad">
                  <button type="button" onClick={() => cambiar(articulo.presentacionId, -1)} aria-label="Quitar uno">
                    −
                  </button>
                  <span>{cantidad}</span>
                  <button
                    type="button"
                    onClick={() => cambiar(articulo.presentacionId, 1)}
                    disabled={!puedeAgregar(articulo)}
                    aria-label="Agregar uno"
                  >
                    +
                  </button>
                </div>
                <span className="subtotal">{formatoMoneda(cantidad * articulo.precio)}</span>
              </li>
            ))}
          </ul>
        )}

        <label className="campo">
          Método de pago
          <select value={metodoPago} onChange={(e) => setMetodoPago(e.target.value as MetodoPago)}>
            {METODOS.map((m) => (
              <option key={m} value={m}>
                {m}
              </option>
            ))}
          </select>
        </label>

        <div className="total">
          <span>Total</span>
          <strong>{formatoMoneda(total)}</strong>
        </div>

        {errorVenta && <Aviso tipo="error">{errorVenta}</Aviso>}

        <button
          type="button"
          className="boton-principal"
          disabled={lineas.length === 0 || enviando}
          onClick={cobrar}
        >
          {enviando ? 'Registrando…' : `Cobrar ${formatoMoneda(total)}`}
        </button>

        {ultimaVenta && (
          <Aviso tipo="exito">
            Venta #{ultimaVenta.ventaId} registrada por {formatoMoneda(ultimaVenta.total)}.
            {ultimaVenta.utilidad !== null && <> Utilidad: {formatoMoneda(ultimaVenta.utilidad)}.</>}
          </Aviso>
        )}
      </aside>
    </div>
  );
}
