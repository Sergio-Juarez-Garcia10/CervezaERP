import type { CategoriaGasto } from '../api/tipos';

export const CATEGORIAS_GASTO: { valor: CategoriaGasto; texto: string }[] = [
  { valor: 'RENTA', texto: 'Renta' },
  { valor: 'SERVICIOS', texto: 'Servicios (luz, agua, gas, internet)' },
  { valor: 'SUELDOS', texto: 'Sueldos y comisiones' },
  { valor: 'TRANSPORTE', texto: 'Fletes y transporte' },
  { valor: 'MANTENIMIENTO', texto: 'Mantenimiento y reparaciones' },
  { valor: 'PUBLICIDAD', texto: 'Publicidad' },
  { valor: 'IMPUESTOS', texto: 'Impuestos y permisos' },
  { valor: 'INSUMOS', texto: 'Insumos (hielo, bolsas, limpieza)' },
  { valor: 'OTROS', texto: 'Otros gastos' },
  { valor: 'PAGO_COMPRA', texto: 'Pago de compra de mercancía (sale de la caja; no es gasto)' },
  { valor: 'RETIRO_DUENO', texto: 'Retiro del dueño (no es gasto del negocio)' }
];

export const textoCategoria = (categoria: string) =>
  CATEGORIAS_GASTO.find((c) => c.valor === categoria)?.texto.split(' (')[0] ?? categoria;
