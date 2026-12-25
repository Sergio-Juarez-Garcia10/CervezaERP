// Tipos que reflejan las respuestas de la API (ASP.NET devuelve JSON en camelCase).

export type MetodoPago = 'Efectivo' | 'Transferencia' | 'Tarjeta';
export type Rol = 'Dueno' | 'Empleado';

// ----- Sesión y usuarios -----
export interface Sesion {
  id: number;
  nombreUsuario: string;
  nombreCompleto: string;
  rol: Rol;
}

export interface UsuarioResumen {
  id: number;
  nombreUsuario: string;
  nombreCompleto: string;
  rol: Rol;
  activo: boolean;
  ultimoAccesoEn: string | null;
  creadoEn: string;
}

export interface CrearUsuarioSolicitud {
  nombreUsuario: string;
  nombreCompleto: string;
  contrasena: string;
  rol: Rol;
}

// ----- Productos / inventario -----
export interface PresentacionConsulta {
  id: number;
  nombre: string;
  piezas: number;
  precioVenta: number | null;
  seCompra: boolean;
  seVende: boolean;
  disponibles: number;
  activo: boolean;
}

export interface ProductoConsulta {
  id: number;
  nombre: string;
  marca: string | null;
  /** Nulo para empleados: solo el dueño ve los costos. */
  costoPromedioPieza: number | null;
  existenciaPiezas: number;
  /** Nulo para empleados. */
  valorInventario: number | null;
  activo: boolean;
  presentaciones: PresentacionConsulta[];
}

// ----- Compras -----
export interface DetalleCompraSolicitud {
  presentacionId: number;
  cantidad: number;
  costoUnitario: number;
}

export interface RegistrarCompraSolicitud {
  notas?: string;
  detalles: DetalleCompraSolicitud[];
}

export interface DetalleCompraResultado {
  productoId: number;
  producto: string;
  presentacion: string;
  cantidad: number;
  costoUnitario: number;
  piezasAgregadas: number;
  costoPorPieza: number;
  costoPromedioNuevo: number;
  existenciaNueva: number;
}

export interface RegistrarCompraResultado {
  compraId: number;
  fecha: string;
  total: number;
  detalles: DetalleCompraResultado[];
}

// ----- Ventas -----
export interface DetalleVentaSolicitud {
  presentacionId: number;
  cantidad: number;
}

export interface RegistrarVentaSolicitud {
  metodoPago: MetodoPago;
  detalles: DetalleVentaSolicitud[];
}

export interface DetalleVentaResultado {
  productoId: number;
  producto: string;
  presentacion: string;
  cantidad: number;
  precioUnitario: number;
  piezasVendidas: number;
  costoPorPieza: number | null;
  subtotal: number;
  utilidad: number | null;
  existenciaRestante: number;
}

export interface RegistrarVentaResultado {
  ventaId: number;
  fecha: string;
  metodoPago: MetodoPago;
  total: number;
  /** Nulo para empleados. */
  utilidad: number | null;
  detalles: DetalleVentaResultado[];
}

// ----- Reportes -----
export interface VentaPorMetodoPago {
  metodoPago: MetodoPago;
  numeroVentas: number;
  total: number;
}

export interface VentaPorPresentacion {
  producto: string;
  presentacion: string;
  cantidad: number;
  piezas: number;
  total: number;
  utilidad: number;
}

export interface ReporteUtilidadDiaria {
  fecha: string; // AAAA-MM-DD
  numeroVentas: number;
  totalVendido: number;
  costoVentas: number;
  utilidad: number;
  margenPorcentaje: number;
  totalCompras: number;
  porMetodoPago: VentaPorMetodoPago[];
  porPresentacion: VentaPorPresentacion[];
  /** Gastos del negocio ese día (no incluye retiros del dueño). */
  gastosOperativos: number;
  utilidadNeta: number;
}

// ----- Catálogo (solo dueño) -----
export interface PresentacionSolicitud {
  nombre: string;
  piezas: number;
  precioVenta: number | null;
  seCompra: boolean;
  seVende: boolean;
}

export interface CrearProductoSolicitud {
  nombre: string;
  marca?: string;
  presentaciones: PresentacionSolicitud[];
}

export interface ActualizarPresentacionSolicitud {
  nombre: string;
  precioVenta: number | null;
  seCompra: boolean;
  seVende: boolean;
}

// ----- Inventario: mermas, ajustes y kardex (solo dueño) -----
export type TipoMovimiento = 'Compra' | 'Venta' | 'Merma' | 'Ajuste';

export type MotivoMerma = 'ROTA' | 'CADUCADA' | 'FALTANTE' | 'CONSUMO_PROPIO' | 'OTRO';

export interface RegistrarMermaSolicitud {
  presentacionId: number;
  cantidad: number;
  motivo: MotivoMerma;
  notas?: string;
}

export interface RegistrarAjusteSolicitud {
  productoId: number;
  piezasContadas: number;
  notas?: string;
}

export interface MovimientoRegistrado {
  productoId: number;
  producto: string;
  /** Con signo: negativo si bajó el inventario, positivo si subió. */
  piezasAfectadas: number;
  existenciaAnterior: number;
  existenciaNueva: number;
  costoPorPieza: number;
  valor: number;
}

export interface MovimientoConsulta {
  id: number;
  fecha: string;
  productoId: number;
  producto: string;
  tipo: TipoMovimiento;
  motivo: string | null;
  piezas: number;
  costoPorPieza: number;
  valor: number;
  notas: string | null;
  usuario: string | null;
}

// ----- Corte de caja (solo dueño) -----
export interface CortePreliminar {
  desdeUtc: string;
  hastaUtc: string;
  /** Si es true, no hay un corte previo y hay que indicar el fondo inicial. */
  esPrimerCorte: boolean;
  fondoInicial: number | null;
  numeroVentas: number;
  ventasEfectivo: number;
  ventasTransferencia: number;
  ventasTarjeta: number;
  totalVendido: number;
  /** Gastos y retiros pagados en efectivo en el periodo (salen de la caja). */
  gastosEfectivo: number;
}

export interface RegistrarCorteSolicitud {
  hastaUtc: string;
  fondoInicial?: number;
  efectivoContado: number;
  fondoSiguiente?: number;
  notas?: string;
}

export interface CorteCajaResumen {
  id: number;
  desdeUtc: string;
  hastaUtc: string;
  fondoInicial: number;
  numeroVentas: number;
  ventasEfectivo: number;
  ventasTransferencia: number;
  ventasTarjeta: number;
  totalVendido: number;
  /** Gastos y retiros en efectivo del periodo, calculados al cerrar el corte. */
  retiros: number;
  efectivoEsperado: number;
  efectivoContado: number;
  /** Negativo = faltante, positivo = sobrante. */
  diferencia: number;
  fondoSiguiente: number;
  notas: string | null;
  usuario: string | null;
}

// ----- Gastos (solo dueño) -----
export type CategoriaGasto =
  | 'RENTA'
  | 'SERVICIOS'
  | 'SUELDOS'
  | 'TRANSPORTE'
  | 'MANTENIMIENTO'
  | 'PUBLICIDAD'
  | 'IMPUESTOS'
  | 'INSUMOS'
  | 'OTROS'
  | 'PAGO_COMPRA'
  | 'RETIRO_DUENO';

export interface RegistrarGastoSolicitud {
  /** Si no se manda, ahora. */
  fecha?: string;
  categoria: CategoriaGasto;
  descripcion: string;
  monto: number;
  metodoPago: MetodoPago;
  beneficiario?: string;
  notas?: string;
}

export interface GastoResumen {
  id: number;
  fecha: string;
  categoria: CategoriaGasto;
  descripcion: string;
  monto: number;
  metodoPago: MetodoPago;
  beneficiario: string | null;
  notas: string | null;
  anulado: boolean;
  motivoAnulacion: string | null;
  usuario: string | null;
}
