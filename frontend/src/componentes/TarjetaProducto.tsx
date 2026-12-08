import { useState } from 'react';
import { mensajeDe } from '../api/cliente';
import {
  actualizarPresentacion,
  actualizarProducto,
  agregarPresentacion,
  cambiarEstadoPresentacion,
  cambiarEstadoProducto
} from '../api/servicios';
import type { PresentacionConsulta, ProductoConsulta } from '../api/tipos';
import { formatoMoneda } from '../utils/formato';
import { Aviso } from './Aviso';
import { aSolicitud, borradorVacio, EditorPresentacion } from './EditorPresentacion';
import type { BorradorPresentacion } from './EditorPresentacion';

interface Props {
  producto: ProductoConsulta;
  /** Se llama después de cada cambio para volver a cargar el catálogo. */
  alCambiar: (mensaje: string) => Promise<void>;
}

const aBorrador = (p: PresentacionConsulta): BorradorPresentacion => ({
  nombre: p.nombre,
  piezas: String(p.piezas),
  precio: p.precioVenta === null ? '' : String(p.precioVenta),
  seCompra: p.seCompra,
  seVende: p.seVende
});

export function TarjetaProducto({ producto, alCambiar }: Props) {
  const [error, setError] = useState<string | null>(null);

  const [editandoDatos, setEditandoDatos] = useState(false);
  const [nombre, setNombre] = useState(producto.nombre);
  const [marca, setMarca] = useState(producto.marca ?? '');

  const [editando, setEditando] = useState<number | null>(null);
  const [borrador, setBorrador] = useState<BorradorPresentacion>(borradorVacio());

  const [agregando, setAgregando] = useState(false);
  const [nueva, setNueva] = useState<BorradorPresentacion>(borradorVacio());

  /** Ejecuta una acción del catálogo, muestra el error si falla y recarga si sale bien. */
  async function ejecutar(accion: () => Promise<void>, mensaje: string, alTerminar?: () => void) {
    setError(null);
    try {
      await accion();
      alTerminar?.();
      await alCambiar(mensaje);
    } catch (e) {
      setError(mensajeDe(e));
    }
  }

  const guardarDatos = () =>
    ejecutar(() => actualizarProducto(producto.id, nombre, marca), `Producto "${nombre.trim()}" actualizado.`, () =>
      setEditandoDatos(false)
    );

  const guardarPresentacion = (p: PresentacionConsulta) => {
    const { solicitud, error: invalido } = aSolicitud(borrador);
    if (!solicitud) return setError(invalido ?? 'Datos inválidos.');

    return ejecutar(
      () =>
        actualizarPresentacion(p.id, {
          nombre: solicitud.nombre,
          precioVenta: solicitud.precioVenta,
          seCompra: solicitud.seCompra,
          seVende: solicitud.seVende
        }),
      `Presentación "${solicitud.nombre}" actualizada.`,
      () => setEditando(null)
    );
  };

  const guardarNueva = () => {
    const { solicitud, error: invalido } = aSolicitud(nueva);
    if (!solicitud) return setError(invalido ?? 'Datos inválidos.');

    return ejecutar(() => agregarPresentacion(producto.id, solicitud).then(() => undefined), `Presentación "${solicitud.nombre}" agregada.`, () => {
      setAgregando(false);
      setNueva(borradorVacio());
    });
  };

  return (
    <article className={`panel producto${producto.activo ? '' : ' inactivo'}`}>
      <header className="encabezado-seccion">
        {editandoDatos ? (
          <div className="restablecer">
            <input type="text" maxLength={150} value={nombre} onChange={(e) => setNombre(e.target.value)} aria-label="Nombre del producto" />
            <input type="text" maxLength={100} placeholder="Marca (opcional)" value={marca} onChange={(e) => setMarca(e.target.value)} aria-label="Marca" />
            <button type="button" className="boton-chico boton-chico-principal" onClick={guardarDatos} disabled={!nombre.trim()}>
              Guardar
            </button>
            <button type="button" className="boton-chico" onClick={() => setEditandoDatos(false)}>
              Cancelar
            </button>
          </div>
        ) : (
          <div>
            <h3>{producto.nombre}</h3>
            <span className="texto-suave">
              {producto.marca ?? 'Sin marca'} · {producto.existenciaPiezas} piezas en existencia
            </span>
            {!producto.activo && <span className="etiqueta etiqueta-neutra">Desactivado</span>}
          </div>
        )}

        {!editandoDatos && (
          <div className="acciones">
            <button
              type="button"
              className="boton-chico"
              onClick={() => {
                setNombre(producto.nombre);
                setMarca(producto.marca ?? '');
                setEditandoDatos(true);
              }}
            >
              Editar datos
            </button>
            <button
              type="button"
              className="boton-chico"
              onClick={() =>
                ejecutar(
                  () => cambiarEstadoProducto(producto.id, !producto.activo),
                  `Producto "${producto.nombre}" ${producto.activo ? 'desactivado' : 'activado'}.`
                )
              }
            >
              {producto.activo ? 'Desactivar' : 'Activar'}
            </button>
          </div>
        )}
      </header>

      {error && <Aviso tipo="error">{error}</Aviso>}

      <div className="tabla-contenedor">
        <table>
          <thead>
            <tr>
              <th>Presentación</th>
              <th className="numero">Piezas</th>
              <th className="numero">Precio de venta</th>
              <th>Se compra</th>
              <th>Se vende</th>
              <th>Estado</th>
              <th />
            </tr>
          </thead>
          <tbody>
            {producto.presentaciones.map((p) =>
              editando === p.id ? (
                <tr key={p.id}>
                  <td colSpan={7}>
                    <EditorPresentacion valor={borrador} alCambiar={setBorrador} piezasBloqueadas />
                    <div className="restablecer">
                      <button type="button" className="boton-chico boton-chico-principal" onClick={() => guardarPresentacion(p)}>
                        Guardar cambios
                      </button>
                      <button type="button" className="boton-chico" onClick={() => setEditando(null)}>
                        Cancelar
                      </button>
                      <span className="texto-suave">Las piezas no se pueden cambiar; si cambian, crea otra presentación.</span>
                    </div>
                  </td>
                </tr>
              ) : (
                <tr key={p.id} className={p.activo ? '' : 'fila-inactiva'}>
                  <td>{p.nombre}</td>
                  <td className="numero">{p.piezas}</td>
                  <td className="numero">{p.precioVenta === null ? '—' : formatoMoneda(p.precioVenta)}</td>
                  <td>{p.seCompra ? 'Sí' : '—'}</td>
                  <td>{p.seVende ? 'Sí' : '—'}</td>
                  <td>{p.activo ? <span className="etiqueta etiqueta-ok">Activa</span> : <span className="etiqueta">Desactivada</span>}</td>
                  <td className="acciones">
                    <button
                      type="button"
                      className="boton-chico"
                      onClick={() => {
                        setError(null);
                        setBorrador(aBorrador(p));
                        setEditando(p.id);
                      }}
                    >
                      Editar
                    </button>
                    <button
                      type="button"
                      className="boton-chico"
                      onClick={() =>
                        ejecutar(
                          () => cambiarEstadoPresentacion(p.id, !p.activo),
                          `Presentación "${p.nombre}" ${p.activo ? 'desactivada' : 'activada'}.`
                        )
                      }
                    >
                      {p.activo ? 'Desactivar' : 'Activar'}
                    </button>
                  </td>
                </tr>
              )
            )}
          </tbody>
        </table>
      </div>

      {agregando ? (
        <div className="bloque-nuevo">
          <EditorPresentacion valor={nueva} alCambiar={setNueva} />
          <div className="restablecer">
            <button type="button" className="boton-chico boton-chico-principal" onClick={guardarNueva}>
              Agregar presentación
            </button>
            <button type="button" className="boton-chico" onClick={() => setAgregando(false)}>
              Cancelar
            </button>
          </div>
        </div>
      ) : (
        <button type="button" className="boton-chico" onClick={() => { setError(null); setAgregando(true); }}>
          + Agregar presentación
        </button>
      )}
    </article>
  );
}
