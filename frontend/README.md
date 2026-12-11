# Cerveza Web (frontend)

React + TypeScript + Vite. Consume la API de `src/Cerveza.Api`.

## Pantallas

Al abrir la aplicación se pide iniciar sesión. Lo que se ve depende del rol:

- **Dueño:** todo.
- **Empleado:** Vender e Inventario (sin costos ni valores), y su propia cuenta.

- **Vender**: venta rápida con botones grandes, cuenta, método de pago y cobro.
- **Comprar**: registra compras (presentación, cantidad y costo de cada una).
- **Inventario**: existencias, costo promedio, valor y unidades disponibles por presentación.
- **Reporte**: utilidad del día (vendido, costo, utilidad bruta, gastos de operación, utilidad neta, por presentación y por método de pago).
- **Catálogo** (dueño): crear productos con sus presentaciones (hay plantilla de charola, six-pack y pieza), cambiar precios,
  agregar presentaciones y desactivar lo que ya no se usa.
- **Gastos** (dueño): registrar gastos por categoría y método de pago, filtrar por fechas y anular los capturados por error.
- **Corte** (dueño): ve lo vendido desde el último corte por método de pago, cuenta el efectivo y cierra la caja
  (esperado, contado y diferencia) con historial.
- **Ajustes** (dueño): registrar mermas (rotas, caducadas, faltantes), conteo físico con ajuste automático de la diferencia
  e historial de movimientos con quién los registró.
- **Usuarios** (dueño): crear usuarios, activar/desactivar, restablecer contraseñas.
- **Mi cuenta**: cambiar la propia contraseña.

## Cómo correrlo en desarrollo

1. Arranca la API (`dotnet run --project src/Cerveza.Api`, escucha en `http://localhost:5080`).
2. En otra terminal:

```
cd frontend
npm install
npm run dev
```

3. Abre http://localhost:5173

El servidor de desarrollo reenvía todo lo que empiece con `/api` a la API, así que no hace falta configurar CORS.
Si tu API usa otro puerto, crea `frontend/.env.local` con:

```
API_URL=http://localhost:5080
```

## Comandos

- `npm run dev`: servidor de desarrollo con recarga automática.
- `npm run build`: revisa los tipos y genera la versión de producción en `dist/`.

## Notas

- La sesión vive en una cookie HttpOnly que maneja el servidor: la aplicación nunca ve ni guarda la contraseña ni un token.
- Ocultar pantallas según el rol es solo comodidad; la API es la que realmente impide el acceso (403) y no envía costos
  ni utilidades a los empleados.
- Antes de publicar en un servidor: HTTPS obligatorio y servir la aplicación y la API bajo el mismo dominio.
- Los montos se muestran en pesos mexicanos (MXN).
