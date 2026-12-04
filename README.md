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
3. Ajusta la cadena de conexión en `src/Cerveza.Api/appsettings.json`
   (en producción usa variables de entorno o user-secrets, nunca contraseñas en el repo).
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
