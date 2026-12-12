-- =====================================================================
-- LIMPIEZA DE DATOS: borra todo MENOS la tabla "usuarios"
-- =====================================================================
-- ¡ATENCIÓN! Esto es DESTRUCTIVO e IRREVERSIBLE. Antes de ejecutarlo,
-- haz un respaldo:   pg_dump -U postgres -Fc beerbusiness > respaldo.dump
--
-- Qué hace:
--   * Vacía: productos, presentaciones, existencias, compras, ventas,
--     movimientos de inventario, gastos, cortes de caja y bitácora.
--   * Reinicia los contadores (los Id vuelven a empezar en 1).
--   * NO toca la tabla "usuarios": conservas tus usuarios y contraseñas.
--
-- Después tendrás que volver a crear tus productos desde la pantalla
-- Catálogo (el producto de ejemplo "Modelo Especial" también se borra).
--
-- Si quieres CONSERVAR la bitácora (historial de accesos y cambios),
-- borra la línea "bitacora" de la lista del TRUNCATE.
-- =====================================================================

BEGIN;

-- Seguro: solo se ejecuta en la base esperada. Si tu base se llama distinto,
-- cambia el nombre aquí abajo.
DO $$
BEGIN
    IF current_database() <> 'beerbusiness' THEN
        RAISE EXCEPTION
            'Esta limpieza es para la base "beerbusiness" y estás conectado a "%". No se hizo nada.',
            current_database();
    END IF;
END $$;

-- Una sola instrucción con todas las tablas (así PostgreSQL respeta las relaciones entre ellas).
TRUNCATE TABLE
    cortes_caja,
    gastos,
    movimientos_inventario,
    existencias,
    venta_detalles,
    ventas,
    compra_detalles,
    compras,
    presentaciones,
    productos,
    bitacora
RESTART IDENTITY;

-- Aviso si existe alguna tabla que esta limpieza no conoce (por ejemplo, de un módulo nuevo).
-- (schema_migraciones es el historial de migraciones del despliegue: NO se borra.)
DO $$
DECLARE t text;
BEGIN
    FOR t IN
        SELECT table_name FROM information_schema.tables
        WHERE table_schema = 'public' AND table_type = 'BASE TABLE'
          AND table_name NOT IN (
              'usuarios', 'schema_migraciones', 'cortes_caja', 'gastos', 'movimientos_inventario', 'existencias',
              'venta_detalles', 'ventas', 'compra_detalles', 'compras', 'presentaciones',
              'productos', 'bitacora')
    LOOP
        RAISE NOTICE 'OJO: la tabla "%" no está en esta limpieza y NO se vació.', t;
    END LOOP;
END $$;

COMMIT;

-- Resultado: filas que quedaron en cada tabla (todas en 0, menos usuarios).
SELECT 'usuarios' AS tabla, count(*) AS filas FROM usuarios
UNION ALL SELECT 'productos', count(*) FROM productos
UNION ALL SELECT 'presentaciones', count(*) FROM presentaciones
UNION ALL SELECT 'existencias', count(*) FROM existencias
UNION ALL SELECT 'compras', count(*) FROM compras
UNION ALL SELECT 'compra_detalles', count(*) FROM compra_detalles
UNION ALL SELECT 'ventas', count(*) FROM ventas
UNION ALL SELECT 'venta_detalles', count(*) FROM venta_detalles
UNION ALL SELECT 'movimientos_inventario', count(*) FROM movimientos_inventario
UNION ALL SELECT 'gastos', count(*) FROM gastos
UNION ALL SELECT 'cortes_caja', count(*) FROM cortes_caja
UNION ALL SELECT 'bitacora', count(*) FROM bitacora
ORDER BY 1;
