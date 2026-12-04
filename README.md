# Cerveza ERP

Sistema de gestión de compras, ventas e inventario para el negocio de cerveza.
.NET 10 (LTS) + PostgreSQL + EF Core. Arquitectura por capas (Clean Architecture simplificada).

## Capas y dependencias

```
Api  ──►  Application  ──►  Domain
 └──────►  Infrastructure ──►  Application
```

- **Domain**: entidades y reglas de negocio. No depende de nada.
- **Application**: interfaces (repositorios, unidad de trabajo) y, próximamente, casos de uso.
- **Infrastructure**: EF Core, PostgreSQL, implementación de repositorios.
- **Api**: configuración, inyección de dependencias y endpoints.

## Cómo arrancar

1. Instala el SDK de .NET 10 y PostgreSQL.
2. Crea la base y ejecuta `schema.sql`.
3. Configura la contraseña de la base de datos (ver "Secretos" más abajo).
   `appsettings.json` no lleva contraseñas reales.
4. Desde esta carpeta:

```
dotnet build
dotnet run --project src/Cerveza.Api
```

Prueba: http://localhost:5080/api/salud

Si tu IDE no abre `CervezaERP.slnx`, genera una solución clásica:

```
dotnet new sln -n CervezaERP
dotnet sln add src/Cerveza.Domain src/Cerveza.Application src/Cerveza.Infrastructure src/Cerveza.Api
```

## Notas

- El esquema de la base lo controla `schema.sql`. No ejecutes migraciones de EF sobre esta base.
- `creado_en` y `actualizado_en` los maneja PostgreSQL; EF Core solo los lee.
- El inventario siempre se guarda en piezas.

## Pruebas

```
dotnet test
```

## Registrar una compra

`POST /api/compras`

```json
{
  "notas": "Compra de la semana",
  "detalles": [
    { "presentacionId": 1, "cantidad": 3, "costoUnitario": 400 }
  ]
}
```

`presentacionId: 1` es la Charola de Modelo Especial (datos iniciales de `schema.sql`).
Errores: 404 si la presentación no existe, 422 si se rompe una regla de negocio.

## Secretos (contraseña de la base de datos)

Nunca se guardan contraseñas en el repositorio. `appsettings.json` trae un valor de ejemplo
(`CONFIGURAR_EN_USER_SECRETS`) y la aplicación se niega a arrancar si no se reemplaza.

**Desarrollo (tu equipo):** usa user-secrets. Se guardan fuera del repo, en tu perfil de usuario.

```
cd src/Cerveza.Api
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=beerbusiness;Username=postgres;Password=TU_CONTRASENA"
```

**Servidor / producción:** usa una variable de entorno (el doble guion bajo equivale a `:`).

```
ConnectionStrings__Default="Host=...;Port=5432;Database=...;Username=...;Password=..."
```

Usa contraseñas largas y distintas en cada ambiente.

## Registrar una venta

`POST /api/ventas`

```json
{
  "metodoPago": "Efectivo",
  "detalles": [
    { "presentacionId": 2, "cantidad": 1 },
    { "presentacionId": 3, "cantidad": 2 }
  ]
}
```

- `presentacionId: 2` es el Six-pack ($140) y `3` la Pieza ($24) de los datos iniciales.
- `metodoPago`: `Efectivo` (por defecto), `Transferencia` o `Tarjeta`.
- `precioUnitario` es opcional en cada línea (descuentos o precios especiales).
- Responde con el total, la utilidad real (usando el costo promedio vigente) y la existencia restante.
- 422 si no hay inventario suficiente o la presentación no se vende; 404 si no existe.

## Consultas y reportes

**Inventario actual:** `GET /api/productos`

Devuelve cada producto con su costo promedio, existencia en piezas, valor del inventario y, por presentación,
cuántas unidades completas hay disponibles (por ejemplo, 11 six-packs). Parámetro opcional: `?incluirInactivos=true`.

**Utilidad del día:** `GET /api/reportes/utilidad-diaria?fecha=2026-12-04`

- Si omites `fecha`, usa el día de hoy.
- Incluye: total vendido, costo de lo vendido, utilidad, margen %, ventas por método de pago y por presentación.
- Las compras del día se muestran aparte (`totalCompras`): son inversión en inventario, no se restan de la utilidad.
- El "día" se calcula con la zona horaria del negocio (`Negocio:ZonaHoraria` en `appsettings.json`,
  por defecto `America/Mexico_City`), aunque las fechas se guardan en UTC.

## Frontend

La interfaz web está en `frontend/` (React + TypeScript + Vite). Consulta `frontend/README.md`
para correrla junto con la API.
