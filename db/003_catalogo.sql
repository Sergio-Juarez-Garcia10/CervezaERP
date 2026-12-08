-- =====================================================
-- Migración 003: catálogo
-- PostgreSQL 14+. Ejecutar UNA vez sobre la base existente.
-- Es segura de repetir: no pisa datos.
-- =====================================================

-- Evita productos repetidos aunque dos personas los creen al mismo tiempo
-- (sin distinguir mayúsculas: "Corona" y "CORONA" cuentan como el mismo).
-- Si falla porque ya tienes dos productos con el mismo nombre, renombra uno y vuelve a ejecutar.
CREATE UNIQUE INDEX IF NOT EXISTS ux_productos_nombre ON productos (lower(nombre));
