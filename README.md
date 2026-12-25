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

## Autenticación y usuarios

La API exige iniciar sesión (cookie `cerveza.sesion`, HttpOnly y SameSite=Strict: el JavaScript no puede leerla).
Solo `/api/salud` y `/api/auth/login` son públicos.

**Roles**

| | Dueño | Empleado |
|---|---|---|
| Vender (`POST /api/ventas`) | Sí | Sí |
| Ver inventario (`GET /api/productos`) | Con costos y valor | Sin costos ni valor |
| Utilidad de la venta | Se muestra | Se oculta |
| Compras, reportes y usuarios | Sí | No (403) |

**Primer arranque**

1. Ejecuta `db/002_usuarios_y_bitacora.sql` en tu base (una sola vez; en una base nueva, después de `schema.sql`).
2. Define al dueño inicial en user-secrets (no se guarda nada en el repositorio):

```
cd src/Cerveza.Api
dotnet user-secrets set "Inicial:Usuario" "tu_usuario"
dotnet user-secrets set "Inicial:NombreCompleto" "Tu Nombre"
dotnet user-secrets set "Inicial:Contrasena" "una-contrasena-larga"
```

3. Arranca la API: si no existe ningún usuario, crea al dueño. Después puedes borrar `Inicial:Contrasena`
   con `dotnet user-secrets remove "Inicial:Contrasena"`.

**Endpoints**

- `POST /api/auth/login` `{ "usuario": "...", "contrasena": "..." }`, `POST /api/auth/logout`, `GET /api/auth/yo`
- `POST /api/auth/cambiar-contrasena` `{ "contrasenaActual": "...", "contrasenaNueva": "..." }`
- Solo dueño: `GET/POST /api/usuarios`, `PUT /api/usuarios/{id}/activo` `{ "activo": false }`,
  `POST /api/usuarios/{id}/restablecer-contrasena` `{ "contrasenaNueva": "..." }`

**En Postman:** primero haz `POST /api/auth/login`; Postman guarda la cookie y la envía en las siguientes peticiones.

**Reglas de seguridad**

- Contraseñas con hash PBKDF2 (nunca se guardan en claro); mínimo 8 caracteres.
- 5 intentos fallidos bloquean la cuenta 15 minutos. Los errores de inicio de sesión no revelan si el usuario existe.
- Desactivar un usuario o cambiar su contraseña cierra sus sesiones abiertas de inmediato.
- Cada venta, compra y movimiento de inventario guarda quién lo registró (`usuario_id`).
- La tabla `bitacora` registra accesos (exitosos y fallidos), altas de usuarios, cambios de contraseña y activaciones.
- No se puede desactivar tu propia cuenta ni al último dueño activo.

**Antes de publicar en un servidor:** usa HTTPS (la cookie se marca `Secure` fuera de desarrollo) y guarda las llaves de
protección de datos de ASP.NET en un lugar persistente; si no, las sesiones se pierden cada vez que se reinicie la API.

## Catálogo (solo dueño)

Los productos y sus presentaciones se administran desde la pantalla **Catálogo** o con la API.
Antes de usarlo, ejecuta `db/003_catalogo.sql` (evita nombres de producto repetidos).

- `POST /api/catalogo/productos` `{ "nombre": "...", "marca": "...", "presentaciones": [ { "nombre": "Charola", "piezas": 24, "precioVenta": null, "seCompra": true, "seVende": false } ] }`
- `PUT /api/catalogo/productos/{id}` `{ "nombre": "...", "marca": "..." }` y `PUT /api/catalogo/productos/{id}/activo` `{ "activo": false }`
- `POST /api/catalogo/productos/{id}/presentaciones` (mismo cuerpo que una presentación de arriba)
- `PUT /api/catalogo/presentaciones/{id}` `{ "nombre": "...", "precioVenta": 150, "seCompra": false, "seVende": true }`
- `PUT /api/catalogo/presentaciones/{id}/activo` `{ "activo": false }`
- `GET /api/productos?incluirInactivos=true` incluye lo desactivado (solo para el dueño).

**Reglas**

- El inventario siempre se lleva en piezas. Cada presentación indica cuántas piezas trae (charola 24, six-pack 6, pieza 1).
- Las piezas de una presentación **no se pueden cambiar** una vez creada; si cambian, se crea otra presentación.
- Una presentación que se vende debe tener precio. Dos productos no pueden llamarse igual, ni dos presentaciones del mismo producto.
- Cambiar un precio no altera las ventas ya hechas (cada venta guarda el precio con el que se hizo) y queda en la bitácora con el antes y el después.
- Desactivar un producto o una presentación la saca de Vender y Comprar, pero conserva su historial y su existencia.
- Un producto nuevo empieza sin existencias: se llenan al registrar una compra.

## Mermas, ajustes y kardex (solo dueño)

Ejecuta `db/004_motivo_movimientos.sql` antes de usarlo. En la pantalla **Ajustes** o con la API:

- `POST /api/inventario/mermas` `{ "presentacionId": 1, "cantidad": 2, "motivo": "CADUCADA", "notas": "..." }`
  Motivos: `ROTA`, `CADUCADA`, `FALTANTE`, `CONSUMO_PROPIO`, `OTRO` (este último exige notas).
  Se indica la presentación y la cantidad (2 charolas = 48 piezas); se valúa al costo promedio vigente.
- `POST /api/inventario/ajustes` `{ "productoId": 1, "piezasContadas": 66, "notas": "..." }`
  Conteo físico: el sistema calcula la diferencia contra su existencia y la registra como ajuste (faltante o sobrante).
- `GET /api/inventario/movimientos?tipo=Merma&desde=2026-12-01&hasta=2026-12-08&productoId=1`
  Kardex (por defecto los últimos 30 días), con el motivo y quién registró cada movimiento.

**Reglas**

- Una merma no puede dejar el inventario en negativo.
- Un ajuste exige notas que expliquen la diferencia, y no se acepta si el conteo coincide con el sistema.
- No se dan de alta existencias por ajuste en un producto sin costo registrado (inflaría las utilidades): primero se registra una compra.
- Un ajuste no cambia el costo promedio.
- Todo queda en el kardex (`movimientos_inventario`) y en la bitácora.

## Corte de caja (solo dueño)

Ejecuta `db/005_cortes_caja.sql` antes de usarlo. En la pantalla **Corte** o con la API:

- `GET /api/cortes/preliminar`: lo vendido desde el último corte hasta ahora, por método de pago (no guarda nada).
- `POST /api/cortes` `{ "hastaUtc": "...", "fondoInicial": 500, "efectivoContado": 900, "fondoSiguiente": 300, "notas": "..." }`
  Cierra el periodo. `hastaUtc` es el que devolvió el preliminar; `fondoInicial` solo se manda en el primer corte.
- `GET /api/cortes?limite=30`: historial de cortes con quién los hizo.

**Cómo se calcula**

```
efectivo esperado = fondo inicial + ventas en efectivo − gastos y retiros en efectivo
diferencia        = efectivo contado − efectivo esperado   (negativo = faltante, positivo = sobrante)
```

- Las ventas con transferencia o tarjeta se muestran pero no cuentan como efectivo en caja.
- **Los cortes son contiguos:** cada uno empieza donde terminó el anterior, así ninguna venta se cuenta dos veces ni se queda fuera.
  El primer corte empieza al inicio del día de hoy (hora del negocio).
- El servidor recalcula las ventas al cerrar; no confía en cifras del navegador.
- El fondo inicial es el que dejó el corte anterior (`fondoSiguiente`, por defecto todo lo contado). Solo el primer corte lo pide.
- Si hay diferencia (faltante o sobrante) las notas son obligatorias.
- Los gastos y retiros en efectivo salen del módulo de **Gastos**: el corte suma automáticamente lo pagado en efectivo
  dentro del periodo (ya no se capturan a mano). Si falta un gasto, regístralo antes de cerrar el corte.
- Un corte no se puede modificar ni borrar. Queda en la bitácora.

## Gastos (solo dueño)

Ejecuta `db/006_gastos.sql` antes de usarlo. En la pantalla **Gastos** o con la API:

- `POST /api/gastos` `{ "categoria": "SERVICIOS", "descripcion": "Recibo de luz", "monto": 850, "metodoPago": "Transferencia", "beneficiario": "CFE", "fecha": "..." }`
  `fecha` y `metodoPago` son opcionales (por defecto, ahora y efectivo).
- `GET /api/gastos?desde=2026-12-01&hasta=2026-12-31&categoria=RENTA&incluirAnulados=true` (por defecto, el mes en curso).
- `POST /api/gastos/{id}/anular` `{ "motivo": "..." }`

Categorías: `RENTA`, `SERVICIOS`, `SUELDOS`, `TRANSPORTE`, `MANTENIMIENTO`, `PUBLICIDAD`, `IMPUESTOS`, `INSUMOS`, `OTROS`, `PAGO_COMPRA` y `RETIRO_DUENO`.

**Reglas**

- **Gastos de operación** (todas las categorías menos `RETIRO_DUENO` y `PAGO_COMPRA`): restan a la utilidad. El reporte muestra utilidad bruta,
  gastos de operación y **utilidad neta**.
- **Retiro del dueño:** baja el efectivo de la caja (se descuenta en el corte) pero **no** es un gasto del negocio: no resta a la utilidad.
- **Las compras de inventario no son gastos:** se registran en Compras; son inversión en mercancía y la utilidad ya descuenta su costo al vender.
- **Pago de compra de mercancía** (`PAGO_COMPRA`): si pagas una compra con **efectivo de la caja**, regístralo en Gastos con esta categoría.
  Baja el efectivo esperado del corte (para que la caja cuadre) pero **no** resta a la utilidad (sería descontar la mercancía dos veces).
  Si la compra se pagó por transferencia o tarjeta, o con dinero de tu bolsillo, no hace falta registrar nada en Gastos.
- Un gasto **en efectivo** solo se registra dentro del periodo abierto (después del último corte), porque un corte cerrado no se modifica.
  Los gastos por transferencia o tarjeta pueden tener una fecha anterior.
- Un gasto no se borra: se **anula** con un motivo (queda quién y cuándo). Los anulados no cuentan en ningún total.
  Un gasto en efectivo que ya entró en un corte cerrado no se puede anular.
- Todo queda en la bitácora.

## Despliegue

Para instalar el sistema en un servidor (Docker, HTTPS automático, migraciones, respaldos diarios y actualizaciones),
consulta [docs/DESPLIEGUE.md](docs/DESPLIEGUE.md).

Resumen: `cp .env.example .env`, llenar el `.env` y `docker compose up -d --build`.
