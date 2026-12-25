import { useMemo, useState } from 'react';
import type { FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { mensajeDe } from '../api/cliente';
import { listarProductos, registrarCompra } from '../api/servicios';
import type { RegistrarCompraResultado } from '../api/tipos';
import { Aviso } from '../componentes/Aviso';
import { formatoMoneda, formatoMonedaPrecisa } from '../utils/formato';
import { useCargar } from '../utils/useCargar';

interface Opcion {
  presentacionId: number;
  etiqueta: string;
}

interface Linea {
  presentacionId: number;
  etiqueta: string;
  cantidad: number;
  costoUnitario: number;
}

export default function Comprar() {
  const { datos: productos, error, cargando, recargar } = useCargar(listarProductos);

  const [presentacionId, setPresentacionId] = useState<number | ''>('');
  const [cantidad, setCantidad] = useState('');
  const [costo, setCosto] = useState('');
  const [notas, setNotas] = useState('');
  const [lineas, setLineas] = useState<Linea[]>([]);
  const [errorForm, setErrorForm] = useState<string | null>(null);
  const [enviando, setEnviando] = useState(false);
  const [resultado, setResultado] = useState<RegistrarCompraResultado | null>(null);

  const opciones = useMemo<Opcion[]>(
    () =>
      (productos ?? []).flatMap((p) =>
        p.presentaciones
          .filter((x) => x.seCompra)
          .map((x) => ({
            presentacionId: x.id,
            etiqueta: `${p.nombre} — ${x.nombre} (${x.piezas} pzas)`
          }))
      ),
    [productos]
  );

  const total = lineas.reduce((suma, l) => suma + l.cantidad * l.costoUnitario, 0);

  function agregarLinea(e: FormEvent) {
    e.preventDefault();
    setErrorForm(null);

    const cant = Number(cantidad);
    const costoUnitario = Number(costo);
    const opcion = opciones.find((o) => o.presentacionId === presentacionId);

    if (!opcion) return setErrorForm('Elige qué presentación compraste.');
    if (!Number.isInteger(cant) || cant <= 0) return setErrorForm('La cantidad debe ser un número entero mayor a cero.');
    if (!(costoUnitario >= 0) || costo.trim() === '') return setErrorForm('Escribe el costo de cada unidad.');

    setLineas((actual) => [
      ...actual,
      { presentacionId: opcion.presentacionId, etiqueta: opcion.etiqueta, cantidad: cant, costoUnitario }
    ]);
    setCantidad('');
    setCosto('');
    setResultado(null);
  }

  function quitarLinea(indice: number) {
    setLineas((actual) => actual.filter((_, i) => i !== indice));
  }

  async function guardar() {
    setEnviando(true);
    setErrorForm(null);
    try {
      const r = await registrarCompra({
        notas: notas.trim() || undefined,
        detalles: lineas.map((l) => ({
          presentacionId: l.presentacionId,
          cantidad: l.cantidad,
          costoUnitario: l.costoUnitario
        }))
      });
      setResultado(r);
      setLineas([]);
      setNotas('');
      await recargar();
    } catch (e) {
      setErrorForm(mensajeDe(e));
    } finally {
      setEnviando(false);
    }
  }

  if (cargando && !productos) return <p className="cargando">Cargando productos…</p>;
  if (error && !productos) return <Aviso tipo="error">{error}</Aviso>;

  return (
    <div className="dos-columnas">
      <section>
        <h2>Registrar compra</h2>
        {error && <Aviso tipo="error">{error}</Aviso>}

        <form className="panel formulario" onSubmit={agregarLinea}>
          <label className="campo">
            Presentación
            <select
              value={presentacionId}
              onChange={(e) => setPresentacionId(e.target.value === '' ? '' : Number(e.target.value))}
            >
              <option value="">Elige una…</option>
              {opciones.map((o) => (
                <option key={o.presentacionId} value={o.presentacionId}>
                  {o.etiqueta}
                </option>
              ))}
            </select>
          </label>

          <div className="fila">
            <label className="campo">
              Cantidad
              <input
                type="number"
                inputMode="numeric"
                min="1"
                step="1"
                value={cantidad}
                onChange={(e) => setCantidad(e.target.value)}
              />
            </label>
            <label className="campo">
              Costo de cada una
              <input
                type="number"
                inputMode="decimal"
                min="0"
                step="0.01"
                value={costo}
                onChange={(e) => setCosto(e.target.value)}
                placeholder="400"
              />
            </label>
          </div>

          {errorForm && lineas.length === 0 && <Aviso tipo="error">{errorForm}</Aviso>}

          <button type="submit" className="boton-secundario">
            Agregar a la compra
          </button>
        </form>
      </section>

      <aside className="panel">
        <h3>Compra actual</h3>

        {lineas.length === 0 ? (
          <p className="texto-suave">Agrega lo que compraste.</p>
        ) : (
          <ul className="lista-carrito">
            {lineas.map((l, i) => (
              <li key={`${l.presentacionId}-${i}`}>
                <div className="carrito-info">
                  <strong>{l.etiqueta}</strong>
                  <span className="texto-suave">
                    {l.cantidad} × {formatoMoneda(l.costoUnitario)}
                  </span>
                </div>
                <span className="subtotal">{formatoMoneda(l.cantidad * l.costoUnitario)}</span>
                <button type="button" className="boton-quitar" onClick={() => quitarLinea(i)} aria-label="Quitar">
                  ✕
                </button>
              </li>
            ))}
          </ul>
        )}

        <label className="campo">
          Notas (opcional)
          <input type="text" maxLength={500} value={notas} onChange={(e) => setNotas(e.target.value)} />
        </label>

        <div className="total">
          <span>Total</span>
          <strong>{formatoMoneda(total)}</strong>
        </div>

        {errorForm && lineas.length > 0 && <Aviso tipo="error">{errorForm}</Aviso>}

        <button
          type="button"
          className="boton-principal"
          disabled={lineas.length === 0 || enviando}
          onClick={guardar}
        >
          {enviando ? 'Guardando…' : 'Guardar compra'}
        </button>

        {resultado && (
          <Aviso tipo="exito">
            <strong>Compra #{resultado.compraId} registrada por {formatoMoneda(resultado.total)}.</strong>
            <ul className="resumen-resultado">
              {resultado.detalles.map((d, i) => (
                <li key={i}>
                  {d.producto}: ahora hay {d.existenciaNueva} piezas, costo promedio{' '}
                  {formatoMonedaPrecisa(d.costoPromedioNuevo)} por pieza.
                </li>
              ))}
            </ul>
          </Aviso>
        )}

        {resultado && (
          <Aviso tipo="info">
            ¿Pagaste con efectivo de la caja? Regístralo en <Link to="/gastos">Gastos</Link> como «Pago de compra de mercancía» para
            que el corte de caja cuadre.
          </Aviso>
        )}
      </aside>
    </div>
  );
}
