import { useCallback, useState } from 'react';
import { listarGastos } from '../api/servicios';
import type { CategoriaGasto } from '../api/tipos';
import { Aviso } from '../componentes/Aviso';
import { FormularioGasto } from '../componentes/FormularioGasto';
import { TablaGastos } from '../componentes/TablaGastos';
import { CATEGORIAS_GASTO } from '../utils/categoriasGasto';
import { fechaHoy, formatoMoneda } from '../utils/formato';
import { useCargar } from '../utils/useCargar';

const primerDiaDelMes = () => `${fechaHoy().slice(0, 8)}01`;

export default function Gastos() {
  const [desde, setDesde] = useState(primerDiaDelMes());
  const [hasta, setHasta] = useState(fechaHoy());
  const [categoria, setCategoria] = useState<CategoriaGasto | ''>('');
  const [incluirAnulados, setIncluirAnulados] = useState(false);

  const cargar = useCallback(
    () => listarGastos({ desde, hasta, categoria, incluirAnulados }),
    [desde, hasta, categoria, incluirAnulados]
  );
  const { datos: gastos, error, cargando, recargar } = useCargar(cargar);

  const vigentes = (gastos ?? []).filter((g) => !g.anulado);
  // Pagos de compras y retiros del dueño bajan la caja, pero no son gastos de operación.
  const operativos = vigentes
    .filter((g) => g.categoria !== 'RETIRO_DUENO' && g.categoria !== 'PAGO_COMPRA')
    .reduce((s, g) => s + g.monto, 0);
  const retiros = vigentes.filter((g) => g.categoria === 'RETIRO_DUENO').reduce((s, g) => s + g.monto, 0);
  const pagosCompras = vigentes.filter((g) => g.categoria === 'PAGO_COMPRA').reduce((s, g) => s + g.monto, 0);
  const efectivo = vigentes.filter((g) => g.metodoPago === 'Efectivo').reduce((s, g) => s + g.monto, 0);

  return (
    <section>
      <h2>Gastos</h2>

      <FormularioGasto alRegistrar={async () => void (await recargar())} />

      <div className="encabezado-seccion">
        <h3>Gastos registrados</h3>
        <div className="acciones filtros">
          <label className="campo campo-fecha">
            Desde
            <input type="date" max={hasta} value={desde} onChange={(e) => e.target.value && setDesde(e.target.value)} />
          </label>
          <label className="campo campo-fecha">
            Hasta
            <input type="date" min={desde} max={fechaHoy()} value={hasta} onChange={(e) => e.target.value && setHasta(e.target.value)} />
          </label>
          <label className="campo campo-fecha">
            Categoría
            <select value={categoria} onChange={(e) => setCategoria(e.target.value as CategoriaGasto | '')}>
              <option value="">Todas</option>
              {CATEGORIAS_GASTO.map((c) => (
                <option key={c.valor} value={c.valor}>
                  {c.texto.split(' (')[0]}
                </option>
              ))}
            </select>
          </label>
        </div>
      </div>

      <label className="casilla">
        <input type="checkbox" checked={incluirAnulados} onChange={(e) => setIncluirAnulados(e.target.checked)} />
        Mostrar gastos anulados
      </label>

      {error && <Aviso tipo="error">{error}</Aviso>}
      {cargando && !gastos && <p className="cargando">Cargando…</p>}

      {gastos && (
        <>
          <div className="tarjetas">
            <div className="tarjeta tarjeta-destacada">
              <span className="tarjeta-titulo">Gastos de operación</span>
              <strong className="tarjeta-valor">{formatoMoneda(operativos)}</strong>
              <span className="texto-suave">Resta a la utilidad</span>
            </div>
            <div className="tarjeta">
              <span className="tarjeta-titulo">Pagos de compras</span>
              <strong className="tarjeta-valor">{formatoMoneda(pagosCompras)}</strong>
              <span className="texto-suave">No resta a la utilidad</span>
            </div>
            <div className="tarjeta">
              <span className="tarjeta-titulo">Retiros del dueño</span>
              <strong className="tarjeta-valor">{formatoMoneda(retiros)}</strong>
              <span className="texto-suave">No resta a la utilidad</span>
            </div>
            <div className="tarjeta">
              <span className="tarjeta-titulo">Pagado en efectivo</span>
              <strong className="tarjeta-valor">{formatoMoneda(efectivo)}</strong>
              <span className="texto-suave">Sale de la caja</span>
            </div>
          </div>

          {gastos.length === 0 ? (
            <Aviso tipo="info">No hay gastos en este periodo.</Aviso>
          ) : (
            <TablaGastos gastos={gastos} alCambiar={async () => void (await recargar())} />
          )}
        </>
      )}
    </section>
  );
}
