import { useState } from 'react';
import type { FormEvent } from 'react';
import { mensajeDe } from '../api/cliente';
import { registrarCorte } from '../api/servicios';
import type { CorteCajaResumen, CortePreliminar } from '../api/tipos';
import { formatoMoneda } from '../utils/formato';
import { Aviso } from './Aviso';

const redondear = (valor: number) => Math.round(valor * 100) / 100;

/** Convierte lo escrito en un campo: vacío = null; no numérico = NaN. */
const numero = (texto: string): number | null => (texto.trim() === '' ? null : Number(texto));

interface Props {
  preliminar: CortePreliminar;
  alRegistrar: (corte: CorteCajaResumen) => Promise<void>;
}

export function FormularioCorte({ preliminar, alRegistrar }: Props) {
  const [fondoInicial, setFondoInicial] = useState('');
  const [retiros, setRetiros] = useState('');
  const [contado, setContado] = useState('');
  const [fondoSiguiente, setFondoSiguiente] = useState('');
  const [notas, setNotas] = useState('');
  const [confirmando, setConfirmando] = useState(false);
  const [enviando, setEnviando] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const fondo = preliminar.esPrimerCorte ? numero(fondoInicial) : preliminar.fondoInicial;
  const retirado = numero(retiros) ?? 0;
  const efectivoContado = numero(contado);
  const siguiente = numero(fondoSiguiente);

  const valido = (v: number | null) => v !== null && Number.isFinite(v) && v >= 0;
  const camposValidos =
    valido(fondo) && Number.isFinite(retirado) && retirado >= 0 && valido(efectivoContado) && (siguiente === null || valido(siguiente));

  const esperado = fondo !== null ? redondear(fondo + preliminar.ventasEfectivo - retirado) : null;
  const diferencia = esperado !== null && efectivoContado !== null && Number.isFinite(efectivoContado)
    ? redondear(efectivoContado - esperado)
    : null;
  const necesitaNotas = diferencia !== null && diferencia !== 0;

  function revisar(e: FormEvent) {
    e.preventDefault();
    setError(null);
    if (!camposValidos) return setError('Revisa los importes: deben ser números de cero en adelante.');
    if (esperado !== null && esperado < 0) return setError('Los retiros son mayores al efectivo disponible en caja.');
    if (necesitaNotas && !notas.trim()) return setError('Hay una diferencia: explícala en las notas para poder cerrar el corte.');
    if (siguiente !== null && efectivoContado !== null && siguiente > efectivoContado)
      return setError('El fondo para el siguiente corte no puede ser mayor al efectivo contado.');
    setConfirmando(true);
  }

  async function cerrar() {
    if (efectivoContado === null) return;
    setEnviando(true);
    setError(null);
    try {
      const corte = await registrarCorte({
        hastaUtc: preliminar.hastaUtc,
        fondoInicial: preliminar.esPrimerCorte && fondo !== null ? fondo : undefined,
        efectivoContado,
        retiros: retirado,
        fondoSiguiente: siguiente ?? undefined,
        notas: notas.trim() || undefined
      });
      await alRegistrar(corte);
    } catch (err) {
      setError(mensajeDe(err));
      setConfirmando(false);
    } finally {
      setEnviando(false);
    }
  }

  return (
    <form className="panel formulario" onSubmit={revisar}>
      <h3>Contar la caja</h3>

      {preliminar.esPrimerCorte ? (
        <label className="campo">
          Fondo inicial: ¿con cuánto efectivo empezó la caja?
          <input
            type="number"
            inputMode="decimal"
            min="0"
            step="0.01"
            placeholder="500"
            value={fondoInicial}
            disabled={confirmando}
            onChange={(e) => setFondoInicial(e.target.value)}
          />
          <span className="texto-suave">Es el primer corte: este dato solo se pide una vez.</span>
        </label>
      ) : (
        <p>
          Fondo inicial: <strong>{formatoMoneda(preliminar.fondoInicial ?? 0)}</strong>{' '}
          <span className="texto-suave">(lo que dejó el corte anterior)</span>
        </p>
      )}

      <label className="campo">
        Retiros: efectivo que sacaste de la caja en este periodo
        <input
          type="number"
          inputMode="decimal"
          min="0"
          step="0.01"
          placeholder="0"
          value={retiros}
          disabled={confirmando}
          onChange={(e) => setRetiros(e.target.value)}
        />
        <span className="texto-suave">Por ejemplo, para pagar la compra de charolas o un gasto.</span>
      </label>

      <div className="resumen-corte">
        <span>Efectivo esperado</span>
        <strong>{esperado === null ? '—' : formatoMoneda(esperado)}</strong>
      </div>
      <p className="texto-suave">
        = fondo inicial + ventas en efectivo ({formatoMoneda(preliminar.ventasEfectivo)}) − retiros
      </p>

      <label className="campo">
        Efectivo contado: lo que realmente hay en la caja
        <input
          type="number"
          inputMode="decimal"
          min="0"
          step="0.01"
          value={contado}
          disabled={confirmando}
          onChange={(e) => setContado(e.target.value)}
        />
      </label>

      {diferencia !== null && (
        <div className={`resumen-corte ${diferencia === 0 ? 'cuadra' : diferencia < 0 ? 'falta' : 'sobra'}`}>
          <span>{diferencia === 0 ? 'La caja cuadra' : diferencia < 0 ? 'Faltante' : 'Sobrante'}</span>
          <strong>{diferencia === 0 ? formatoMoneda(0) : formatoMoneda(Math.abs(diferencia))}</strong>
        </div>
      )}

      <label className="campo">
        Notas {necesitaNotas ? '(obligatorias: explica la diferencia)' : '(opcional)'}
        <input type="text" maxLength={500} value={notas} disabled={confirmando} onChange={(e) => setNotas(e.target.value)} />
      </label>

      <label className="campo">
        Fondo que se queda en la caja para el siguiente corte (opcional)
        <input
          type="number"
          inputMode="decimal"
          min="0"
          step="0.01"
          placeholder="Todo lo contado"
          value={fondoSiguiente}
          disabled={confirmando}
          onChange={(e) => setFondoSiguiente(e.target.value)}
        />
        <span className="texto-suave">Si vas a retirar el dinero y dejar solo cambio, escribe aquí cuánto dejas.</span>
      </label>

      {error && <Aviso tipo="error">{error}</Aviso>}

      {confirmando ? (
        <div className="confirmacion">
          <p>
            Vas a cerrar el corte con <strong>{formatoMoneda(efectivoContado ?? 0)}</strong> contados
            {diferencia !== null && diferencia !== 0 && (
              <>
                {' '}
                y una diferencia de <strong>{formatoMoneda(diferencia)}</strong>
              </>
            )}
            . El corte no se puede modificar después.
          </p>
          <div className="acciones">
            <button type="button" className="boton-secundario" onClick={() => setConfirmando(false)} disabled={enviando}>
              Volver
            </button>
            <button type="button" className="boton-principal" onClick={cerrar} disabled={enviando}>
              {enviando ? 'Cerrando…' : 'Confirmar y cerrar corte'}
            </button>
          </div>
        </div>
      ) : (
        <button type="submit" className="boton-principal" disabled={!camposValidos}>
          Cerrar corte
        </button>
      )}
    </form>
  );
}
