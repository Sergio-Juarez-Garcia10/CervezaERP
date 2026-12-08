const moneda = new Intl.NumberFormat('es-MX', {
  style: 'currency',
  currency: 'MXN'
});

// Para costos por pieza, donde importan los decimales (ej. $16.6667).
const monedaPrecisa = new Intl.NumberFormat('es-MX', {
  style: 'currency',
  currency: 'MXN',
  minimumFractionDigits: 2,
  maximumFractionDigits: 4
});

export const formatoMoneda = (valor: number) => moneda.format(valor);
export const formatoMonedaPrecisa = (valor: number) => monedaPrecisa.format(valor);

/** Fecha de hoy en el equipo del usuario, como AAAA-MM-DD. */
export function fechaHoy(): string {
  const ahora = new Date();
  const mes = String(ahora.getMonth() + 1).padStart(2, '0');
  const dia = String(ahora.getDate()).padStart(2, '0');
  return `${ahora.getFullYear()}-${mes}-${dia}`;
}

export function formatoFechaHora(iso: string | null): string {
  if (!iso) return '—';
  return new Date(iso).toLocaleString('es-MX', { dateStyle: 'medium', timeStyle: 'short' });
}
