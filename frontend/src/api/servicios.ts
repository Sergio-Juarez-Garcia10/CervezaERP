import { actualizar, enviar, ErrorApi, obtener } from './cliente';
import type {
  RegistrarCompraResultado,
  RegistrarCompraSolicitud,
  RegistrarVentaResultado,
  RegistrarVentaSolicitud,
  ReporteUtilidadDiaria,
  ProductoConsulta,
  ActualizarPresentacionSolicitud,
  CrearProductoSolicitud,
  CrearUsuarioSolicitud,
  CortePreliminar,
  CorteCajaResumen,
  MovimientoConsulta,
  MovimientoRegistrado,
  PresentacionSolicitud,
  RegistrarAjusteSolicitud,
  RegistrarCorteSolicitud,
  RegistrarMermaSolicitud,
  TipoMovimiento,
  Sesion,
  UsuarioResumen
} from './tipos';

/** Con incluirInactivos solo responde al dueño; a los demás los ignora. */
export const listarProductos = (incluirInactivos = false) =>
  obtener<ProductoConsulta[]>(incluirInactivos ? '/api/productos?incluirInactivos=true' : '/api/productos');

export const registrarCompra = (solicitud: RegistrarCompraSolicitud) =>
  enviar<RegistrarCompraResultado>('/api/compras', solicitud);

export const registrarVenta = (solicitud: RegistrarVentaSolicitud) =>
  enviar<RegistrarVentaResultado>('/api/ventas', solicitud);

export const obtenerReporteUtilidadDiaria = (fecha: string) =>
  obtener<ReporteUtilidadDiaria>(`/api/reportes/utilidad-diaria?fecha=${encodeURIComponent(fecha)}`);

// ----- Sesión -----
export const iniciarSesion = (usuario: string, contrasena: string) =>
  enviar<Sesion>('/api/auth/login', { usuario, contrasena });

export const cerrarSesion = () => enviar<void>('/api/auth/logout');

/** Devuelve la sesión abierta, o null si no hay (401). */
export async function obtenerSesion(): Promise<Sesion | null> {
  try {
    return await obtener<Sesion>('/api/auth/yo');
  } catch (e) {
    if (e instanceof ErrorApi && e.estado === 401) return null;
    throw e;
  }
}

export const cambiarContrasena = (contrasenaActual: string, contrasenaNueva: string) =>
  enviar<Sesion>('/api/auth/cambiar-contrasena', { contrasenaActual, contrasenaNueva });

// ----- Usuarios (solo dueño) -----
export const listarUsuarios = () => obtener<UsuarioResumen[]>('/api/usuarios');

export const crearUsuario = (solicitud: CrearUsuarioSolicitud) =>
  enviar<UsuarioResumen>('/api/usuarios', solicitud);

export const cambiarEstadoUsuario = (id: number, activo: boolean) =>
  actualizar<UsuarioResumen>(`/api/usuarios/${id}/activo`, { activo });

export const restablecerContrasena = (id: number, contrasenaNueva: string) =>
  enviar<void>(`/api/usuarios/${id}/restablecer-contrasena`, { contrasenaNueva });

// ----- Catálogo (solo dueño) -----
export const crearProducto = (solicitud: CrearProductoSolicitud) =>
  enviar<{ id: number }>('/api/catalogo/productos', solicitud);

export const actualizarProducto = (id: number, nombre: string, marca: string) =>
  actualizar<void>(`/api/catalogo/productos/${id}`, { nombre, marca: marca.trim() || null });

export const cambiarEstadoProducto = (id: number, activo: boolean) =>
  actualizar<void>(`/api/catalogo/productos/${id}/activo`, { activo });

export const agregarPresentacion = (productoId: number, solicitud: PresentacionSolicitud) =>
  enviar<{ id: number }>(`/api/catalogo/productos/${productoId}/presentaciones`, solicitud);

export const actualizarPresentacion = (id: number, solicitud: ActualizarPresentacionSolicitud) =>
  actualizar<void>(`/api/catalogo/presentaciones/${id}`, solicitud);

export const cambiarEstadoPresentacion = (id: number, activo: boolean) =>
  actualizar<void>(`/api/catalogo/presentaciones/${id}/activo`, { activo });

// ----- Inventario (solo dueño) -----
export const registrarMerma = (solicitud: RegistrarMermaSolicitud) =>
  enviar<MovimientoRegistrado>('/api/inventario/mermas', solicitud);

export const registrarAjusteConteo = (solicitud: RegistrarAjusteSolicitud) =>
  enviar<MovimientoRegistrado>('/api/inventario/ajustes', solicitud);

/** Kardex de los últimos 30 días (o el rango indicado), con quién registró cada movimiento. */
export function listarMovimientos(tipo?: TipoMovimiento) {
  const parametros = new URLSearchParams();
  if (tipo) parametros.set('tipo', tipo);
  const consulta = parametros.toString();
  return obtener<MovimientoConsulta[]>(`/api/inventario/movimientos${consulta ? `?${consulta}` : ''}`);
}

// ----- Corte de caja (solo dueño) -----
export const obtenerCortePreliminar = () => obtener<CortePreliminar>('/api/cortes/preliminar');

export const registrarCorte = (solicitud: RegistrarCorteSolicitud) =>
  enviar<CorteCajaResumen>('/api/cortes', solicitud);

export const listarCortes = () => obtener<CorteCajaResumen[]>('/api/cortes?limite=30');
