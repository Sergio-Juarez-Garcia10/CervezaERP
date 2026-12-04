// Tipos que reflejan las respuestas de la API (ASP.NET devuelve JSON en camelCase).

export type MetodoPago = 'Efectivo' | 'Transferencia' | 'Tarjeta';

// ----- Productos / inventario -----
export interface PresentacionConsulta {
  id: number;
  nombre: string;
  piezas: number;
  precioVenta: number | null;
  seCompra: boolean;
  seVende: boolean;
  disponibles: number;
}

export interface ProductoConsulta {
  id: number;
  nombre: string;
  marca: string | null;
  costoPromedioPieza: number;
  existenciaPiezas: number;
  valorInventario: number;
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
  costoPorPieza: number;
  subtotal: number;
  utilidad: number;
  existenciaRestante: number;
}

export interface RegistrarVentaResultado {
  ventaId: number;
  fecha: string;
  metodoPago: MetodoPago;
  total: number;
  utilidad: number;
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
}
