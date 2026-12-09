import { useState } from 'react';
import type { FormEvent } from 'react';
import { mensajeDe } from '../api/cliente';
import { registrarAjusteConteo } from '../api/servicios';
import type { MovimientoRegistrado, ProductoConsulta } from '../api/tipos';
import { formatoMoneda, formatoPiezasConSigno, textoPiezas } from '../utils/formato';
import { Aviso } from './Aviso';

interface Props {
  productos: ProductoConsulta[];
  alRegistrar: () => Promise<void>;
}

export function FormularioConteo({ productos, alRegistrar }: Props) {
  const [productoId, setProductoId] = useState<number | ''>('');
  const [contadas, setContadas] = useState('');
  const [notas, setNotas] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [enviando, setEnviando] = useState(false);
  const [resultado, setResultado] = useState<MovimientoRegistrado | null>(null);

  const producto = productos.find((p) => p.id === productoId);
  const piezasContadas = contadas.trim() === '' ? null : Number(contadas);
  const valido = piezasContadas !== null && Number.isInteger(piezasContadas) && piezasContadas >= 0;
  const diferencia = producto && valido ? piezasContadas - producto.existenciaPiezas : null;

  async function enviar(e: FormEvent) {
    e.preventDefault();
    if (!producto || !valido) return;
    setError(null);
    setResultado(null);
    setEnviando(true);
    try {
      setResultado(await registrarAjusteConteo({ productoId: producto.id, piezasContadas, notas: notas.trim() || undefined }));
      setContadas('');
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
      <h3>Conteo físico</h3>
      <p className="texto-suave">Cuenta lo que realmente hay y el sistema registra la diferencia como ajuste.</p>

      <label className="campo">
        Producto
        <select value={productoId} onChange={(e) => setProductoId(e.target.value === '' ? '' : Number(e.target.value))}>
          <option value="">Elige uno…</option>
          {productos.map((p) => (
            <option key={p.id} value={p.id}>
              {p.nombre}
            </option>
          ))}
        </select>
      </label>

      {producto && (
        <p className="texto-suave">
          El sistema dice que hay <strong>{textoPiezas(producto.existenciaPiezas)}</strong>.
        </p>
      )}

      <label className="campo">
        Piezas que contaste
        <input type="number" inputMode="numeric" min="0" step="1" value={contadas} onChange={(e) => setContadas(e.target.value)} />
      </label>

      {diferencia !== null && (
        <p className={diferencia === 0 ? 'texto-suave' : diferencia < 0 ? 'texto-error' : 'texto-ok'}>
          {diferencia === 0
            ? 'Coincide con el sistema: no hay nada que ajustar.'
            : diferencia < 0
              ? `${Math.abs(diferencia) === 1 ? 'Falta' : 'Faltan'} ${textoPiezas(Math.abs(diferencia))} (${formatoPiezasConSigno(diferencia)}).`
              : `${diferencia === 1 ? 'Sobra' : 'Sobran'} ${textoPiezas(diferencia)} (${formatoPiezasConSigno(diferencia)}).`}
        </p>
      )}

      <label className="campo">
        Notas (explica la diferencia)
        <input type="text" maxLength={500} value={notas} onChange={(e) => setNotas(e.target.value)} />
      </label>

      {error && <Aviso tipo="error">{error}</Aviso>}
      {resultado && (
        <Aviso tipo="exito">
          Ajuste registrado: {resultado.producto} pasó de {resultado.existenciaAnterior} a {resultado.existenciaNueva} piezas (
          {formatoPiezasConSigno(resultado.piezasAfectadas)}, valor {formatoMoneda(resultado.valor)}).
        </Aviso>
      )}

      <button type="submit" className="boton-secundario" disabled={enviando || !producto || !valido || diferencia === 0 || !notas.trim()}>
        {enviando ? 'Registrando…' : 'Registrar ajuste'}
      </button>
    </form>
  );
}
