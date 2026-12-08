import { useCallback, useState } from 'react';
import type { FormEvent } from 'react';
import { mensajeDe } from '../api/cliente';
import { crearProducto, listarProductos } from '../api/servicios';
import type { PresentacionSolicitud } from '../api/tipos';
import { Aviso } from '../componentes/Aviso';
import { aSolicitud, borradorVacio, EditorPresentacion, plantillaCerveza } from '../componentes/EditorPresentacion';
import type { BorradorPresentacion } from '../componentes/EditorPresentacion';
import { TarjetaProducto } from '../componentes/TarjetaProducto';
import { useCargar } from '../utils/useCargar';

export default function Catalogo() {
  // El catálogo incluye lo desactivado, para poder reactivarlo.
  const cargar = useCallback(() => listarProductos(true), []);
  const { datos: productos, error, cargando, recargar } = useCargar(cargar);

  const [nombre, setNombre] = useState('');
  const [marca, setMarca] = useState('');
  const [presentaciones, setPresentaciones] = useState<BorradorPresentacion[]>([]);
  const [errorForm, setErrorForm] = useState<string | null>(null);
  const [creando, setCreando] = useState(false);
  const [exito, setExito] = useState<string | null>(null);

  async function crear(e: FormEvent) {
    e.preventDefault();
    setErrorForm(null);
    setExito(null);

    if (presentaciones.length === 0) return setErrorForm('Agrega al menos una presentación (por ejemplo, Charola o Pieza).');

    const solicitudes: PresentacionSolicitud[] = [];
    for (const borrador of presentaciones) {
      const { solicitud, error: invalido } = aSolicitud(borrador);
      if (!solicitud) return setErrorForm(invalido ?? 'Datos inválidos.');
      solicitudes.push(solicitud);
    }

    setCreando(true);
    try {
      await crearProducto({ nombre, marca: marca.trim() || undefined, presentaciones: solicitudes });
      setExito(`Producto "${nombre.trim()}" creado. Registra una compra para tener existencias.`);
      setNombre('');
      setMarca('');
      setPresentaciones([]);
      await recargar();
    } catch (err) {
      setErrorForm(mensajeDe(err));
    } finally {
      setCreando(false);
    }
  }

  const cambiarPresentacion = (indice: number, valor: BorradorPresentacion) =>
    setPresentaciones((actual) => actual.map((p, i) => (i === indice ? valor : p)));

  return (
    <section>
      <h2>Catálogo</h2>

      <form className="panel formulario" onSubmit={crear}>
        <h3>Nuevo producto</h3>
        <div className="fila">
          <label className="campo">
            Nombre
            <input
              type="text"
              maxLength={150}
              placeholder="Corona Extra 355 ml lata"
              value={nombre}
              onChange={(e) => setNombre(e.target.value)}
            />
          </label>
          <label className="campo">
            Marca (opcional)
            <input type="text" maxLength={100} placeholder="Corona" value={marca} onChange={(e) => setMarca(e.target.value)} />
          </label>
        </div>

        <div className="encabezado-seccion">
          <strong>Presentaciones</strong>
          <div className="acciones">
            <button type="button" className="boton-chico" onClick={() => setPresentaciones(plantillaCerveza())}>
              Usar plantilla: charola, six-pack y pieza
            </button>
            <button type="button" className="boton-chico" onClick={() => setPresentaciones((a) => [...a, borradorVacio()])}>
              + Agregar presentación
            </button>
          </div>
        </div>

        {presentaciones.length === 0 && (
          <p className="texto-suave">
            Una presentación es cómo se compra o se vende: una charola de 24 piezas, un six-pack de 6, una pieza suelta…
            El inventario siempre se lleva en piezas.
          </p>
        )}

        {presentaciones.map((p, i) => (
          <EditorPresentacion
            key={i}
            valor={p}
            alCambiar={(v) => cambiarPresentacion(i, v)}
            alQuitar={() => setPresentaciones((actual) => actual.filter((_, j) => j !== i))}
          />
        ))}

        {errorForm && <Aviso tipo="error">{errorForm}</Aviso>}

        <button type="submit" className="boton-principal" disabled={creando || !nombre.trim()}>
          {creando ? 'Creando…' : 'Crear producto'}
        </button>
      </form>

      {exito && <Aviso tipo="exito">{exito}</Aviso>}
      {error && <Aviso tipo="error">{error}</Aviso>}
      {cargando && !productos && <p className="cargando">Cargando catálogo…</p>}

      {(productos ?? []).map((p) => (
        <TarjetaProducto
          key={p.id}
          producto={p}
          alCambiar={async (mensaje) => {
            setExito(mensaje);
            await recargar();
          }}
        />
      ))}

      {productos && productos.length === 0 && <Aviso tipo="info">Todavía no hay productos. Crea el primero arriba.</Aviso>}
    </section>
  );
}
