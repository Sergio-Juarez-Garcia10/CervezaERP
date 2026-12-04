# Cerveza Web (frontend)

React + TypeScript + Vite. Consume la API de `src/Cerveza.Api`.

## Pantallas

- **Vender**: venta rápida con botones grandes, cuenta, método de pago y cobro.
- **Comprar**: registra compras (presentación, cantidad y costo de cada una).
- **Inventario**: existencias, costo promedio, valor y unidades disponibles por presentación.
- **Reporte**: utilidad del día (vendido, costo, utilidad, margen, por presentación y por método de pago).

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

- Todavía no hay inicio de sesión: **no publiques esta aplicación ni la API en un servidor** hasta tener autenticación.
- Los montos se muestran en pesos mexicanos (MXN).
