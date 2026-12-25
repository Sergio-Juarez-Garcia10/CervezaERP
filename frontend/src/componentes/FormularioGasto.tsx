import { useState } from 'react';
import type { FormEvent } from 'react';
import { mensajeDe } from '../api/cliente';
import { registrarGasto } from '../api/servicios';
import type { CategoriaGasto, GastoResumen, MetodoPago } from '../api/tipos';
import { CATEGORIAS_GASTO } from '../utils/categoriasGasto';
import { fechaHoy, formatoMoneda } from '../utils/formato';
import { Aviso } from './Aviso';

const METODOS: MetodoPago[] = ['Efectivo', 'Transferencia', 'Tarjeta'];

interface Props {
  alRegistrar: (gasto: GastoResumen) => Promise<void>;
}

export function FormularioGasto({ alRegistrar }: Props) {
  const [categoria, setCategoria] = useState<CategoriaGasto | ''>('');
  const [descripcion, setDescripcion] = useState('');
  const [monto, setMonto] = useState('');
  const [metodo, setMetodo] = useState<MetodoPago>('Efectivo');
  const [beneficiario, setBeneficiario] = useState('');
  const [notas, setNotas] = useState('');
  const [otroDia, setOtroDia] = useState(false);
  const [fecha, setFecha] = useState(fechaHoy());
  const [error, setError] = useState<string | null>(null);
  const [exito, setExito] = useState<string | null>(null);
  const [enviando, setEnviando] = useState(false);

  const importe = Number(monto);
  const valido = categoria !== '' && descripcion.trim() !== '' && monto.trim() !== '' && importe > 0;

  async function enviar(e: FormEvent) {
    e.preventDefault();
    if (categoria === '') return;
    setError(null);
    setExito(null);
    setEnviando(true);
    try {
      const gasto = await registrarGasto({
        // A mediodía hora local, para que no cambie de día al convertir a UTC.
        fecha: otroDia ? new Date(`${fecha}T12:00:00`).toISOString() : undefined,
        categoria,
        descripcion: descripcion.trim(),
        monto: importe,
        metodoPago: metodo,
        beneficiario: beneficiario.trim() || undefined,
        notas: notas.trim() || undefined
      });
      setExito(`Gasto registrado: ${formatoMoneda(gasto.monto)} en ${gasto.descripcion}.`);
      setDescripcion('');
      setMonto('');
      setBeneficiario('');
      setNotas('');
      setOtroDia(false);
      await alRegistrar(gasto);
    } catch (err) {
      setError(mensajeDe(err));
    } finally {
      setEnviando(false);
    }
  }

  return (
    <form className="panel formulario" onSubmit={enviar}>
      <h3>Registrar gasto</h3>

      <div className="fila">
        <label className="campo">
          Categoría
          <select value={categoria} onChange={(e) => setCategoria(e.target.value as CategoriaGasto | '')}>
            <option value="">Elige una…</option>
            {CATEGORIAS_GASTO.map((c) => (
              <option key={c.valor} value={c.valor}>
                {c.texto}
              </option>
            ))}
          </select>
        </label>
        <label className="campo">
          Monto
          <input type="number" inputMode="decimal" min="0.01" step="0.01" placeholder="350" value={monto} onChange={(e) => setMonto(e.target.value)} />
        </label>
      </div>

      <label className="campo">
        ¿En qué se gastó?
        <input type="text" maxLength={200} placeholder="Recibo de luz de noviembre" value={descripcion} onChange={(e) => setDescripcion(e.target.value)} />
      </label>

      <div className="fila">
        <label className="campo">
          Se pagó con
          <select value={metodo} onChange={(e) => setMetodo(e.target.value as MetodoPago)}>
            {METODOS.map((m) => (
              <option key={m} value={m}>
                {m}
              </option>
            ))}
          </select>
        </label>
        <label className="campo">
          Pagado a (opcional)
          <input type="text" maxLength={100} placeholder="CFE" value={beneficiario} onChange={(e) => setBeneficiario(e.target.value)} />
        </label>
      </div>

      <label className="campo">
        Notas (opcional)
        <input type="text" maxLength={500} value={notas} onChange={(e) => setNotas(e.target.value)} />
      </label>

      <label className="casilla">
        <input type="checkbox" checked={otroDia} onChange={(e) => setOtroDia(e.target.checked)} />
        Fue otro día
      </label>
      {otroDia && (
        <label className="campo">
          Fecha del gasto
          <input type="date" max={fechaHoy()} value={fecha} onChange={(e) => e.target.value && setFecha(e.target.value)} />
          {metodo === 'Efectivo' && (
            <span className="texto-suave">Un gasto en efectivo solo se puede registrar después del último corte de caja.</span>
          )}
        </label>
      )}

      {categoria === 'PAGO_COMPRA' && (
        <Aviso tipo="info">
          Úsalo cuando pagues mercancía con efectivo de la caja. Baja el efectivo (se descuenta en el corte), pero no resta a la
          utilidad: el costo de la mercancía ya se descuenta al venderla. La compra en sí se registra aparte, en Compras.
        </Aviso>
      )}

      {categoria === 'RETIRO_DUENO' && (
        <Aviso tipo="info">
          Un retiro del dueño baja el efectivo de la caja (se descuenta en el corte), pero no cuenta como gasto del negocio: no resta a la utilidad.
        </Aviso>
      )}

      {error && <Aviso tipo="error">{error}</Aviso>}
      {exito && <Aviso tipo="exito">{exito}</Aviso>}

      <button type="submit" className="boton-principal" disabled={enviando || !valido}>
        {enviando ? 'Guardando…' : 'Guardar gasto'}
      </button>
    </form>
  );
}
