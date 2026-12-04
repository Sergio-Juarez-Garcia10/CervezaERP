import { enviar, obtener } from './cliente';
import type {
  RegistrarCompraResultado,
  RegistrarCompraSolicitud,
  RegistrarVentaResultado,
  RegistrarVentaSolicitud,
  ReporteUtilidadDiaria,
  ProductoConsulta
} from './tipos';

export const listarProductos = () => obtener<ProductoConsulta[]>('/api/productos');

export const registrarCompra = (solicitud: RegistrarCompraSolicitud) =>
  enviar<RegistrarCompraResultado>('/api/compras', solicitud);

export const registrarVenta = (solicitud: RegistrarVentaSolicitud) =>
  enviar<RegistrarVentaResultado>('/api/ventas', solicitud);

export const obtenerReporteUtilidadDiaria = (fecha: string) =>
  obtener<ReporteUtilidadDiaria>(`/api/reportes/utilidad-diaria?fecha=${encodeURIComponent(fecha)}`);
