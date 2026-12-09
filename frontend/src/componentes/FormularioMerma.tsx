import { useMemo, useState } from 'react';
import type { FormEvent } from 'react';
import { mensajeDe } from '../api/cliente';
import { registrarMerma } from '../api/servicios';
import type { MotivoMerma, MovimientoRegistrado, ProductoConsulta } from '../api/tipos';
import { formatoMoneda, textoPiezas } from '../utils/formato';
import { Aviso } from './Aviso';

export const MOTIVOS_MERMA: { valor: MotivoMerma; texto: string }[] = [
  { valor: 'ROTA', texto: 'Rota o dañada' },
  { valor: 'CADUCADA', texto: 'Caducada' },
  { valor: 'FALTANTE', texto: 'Faltante (se perdió o se extravió)' },
  { valor: 'CONSUMO_PROPIO', texto: 'Consumo propio' },
  { valor: 'OTRO', texto: 'Otro (explícalo en las notas)' }
];

interface Props {
  productos: ProductoConsulta[];
  alRegistrar: () => Promise<void>;
}

export function FormularioMerma({ productos, alRegistrar }: Props) {
  const [presentacionId, setPresentacionId] = useState<number | ''>('');
  const [cantidad, setCantidad] = useState('');
  const [motivo, setMotivo] = useState<MotivoMerma>('ROTA');
  const [notas, setNotas] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [enviando, setEnviando] = useState(false);
  const [resultado, setResultado] = useState<MovimientoRegistrado | null>(null);

  const opciones = useMemo(
    () =>
      productos.flatMap((p) =>
        p.presentaciones
          .filter((x) => x.activo)
          .map((x) => ({
            presentacionId: x.id,
            etiqueta: `${p.nombre} — ${x.nombre} (${x.piezas} pzas)`,
            piezas: x.piezas,
            existencia: p.existenciaPiezas
          }))
      ),
    [productos]
  );

  const elegida = opciones.find((o) => o.presentacionId === presentacionId);
  const cant = Number(cantidad);
  const piezas = elegida && Number.isInteger(cant) && cant > 0 ? cant * elegida.piezas : 0;
  const excede = elegida !== undefined && piezas > elegida.existencia;

  async function enviar(e: FormEvent) {
    e.preventDefault();
    if (!elegida) return setError('Elige qué se perdió.');
    setError(null);
    setResultado(null);
    setEnviando(true);
    try {
      setResultado(
        await registrarMerma({
          presentacionId: elegida.presentacionId,
          cantidad: cant,
          motivo,
          notas: notas.trim() || undefined
        })
      );
      setCantidad('');
      setNotas('');
      await alRegistrar();
    } catch (err) {
      setError(mensajeDe(err));
    } finally {
      setEnviando(false);
    }
  }

  return (
    <form className="panel formulario" onSubmit={enviar}>
      <h3>Registrar merma</h3>
      <p className="texto-suave">Piezas que se perdieron: rotas, caducadas, faltantes. Bajan el inventario y quedan en el historial.</p>

      <label className="campo">
        ¿Qué se perdió?
        <select value={presentacionId} onChange={(e) => setPresentacionId(e.target.value === '' ? '' : Number(e.target.value))}>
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
          <input type="number" inputMode="numeric" min="1" step="1" value={cantidad} onChange={(e) => setCantidad(e.target.value)} />
        </label>
        <label className="campo">
          Motivo
          <select value={motivo} onChange={(e) => setMotivo(e.target.value as MotivoMerma)}>
            {MOTIVOS_MERMA.map((m) => (
              <option key={m.valor} value={m.valor}>
                {m.texto}
              </option>
            ))}
          </select>
        </label>
      </div>

      {elegida && piezas > 0 && (
        <p className={excede ? 'texto-error' : 'texto-suave'}>
          = {textoPiezas(piezas)}. En el sistema hay {elegida.existencia}.
        </p>
      )}

      <label className="campo">
        Notas {motivo === 'OTRO' ? '(obligatorias)' : '(opcional)'}
        <input type="text" maxLength={500} value={notas} onChange={(e) => setNotas(e.target.value)} />
      </label>

      {error && <Aviso tipo="error">{error}</Aviso>}
      {resultado && (
        <Aviso tipo="exito">
          Se dio de baja {textoPiezas(Math.abs(resultado.piezasAfectadas))} de {resultado.producto} (valor{' '}
          {formatoMoneda(Math.abs(resultado.valor))}). Ahora hay {resultado.existenciaNueva}.
        </Aviso>
      )}

      <button type="submit" className="boton-secundario" disabled={enviando || !elegida || piezas === 0 || excede || (motivo === 'OTRO' && !notas.trim())}>
        {enviando ? 'Registrando…' : 'Registrar merma'}
      </button>
    </form>
  );
}
