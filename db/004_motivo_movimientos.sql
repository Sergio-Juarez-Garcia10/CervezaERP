-- =====================================================
-- Migración 004: motivo en los movimientos de inventario
-- PostgreSQL 14+. Ejecutar UNA vez sobre la base existente.
-- Es segura de repetir: no pisa datos.
-- =====================================================

-- Por qué se perdió o ajustó el inventario (ROTA, CADUCADA, FALTANTE, CONSUMO_PROPIO, OTRO, CONTEO_FISICO).
-- Queda vacío en compras y ventas.
ALTER TABLE movimientos_inventario ADD COLUMN IF NOT EXISTS motivo varchar(20);

-- Para consultar el kardex por fecha.
CREATE INDEX IF NOT EXISTS ix_movimientos_fecha ON movimientos_inventario (fecha DESC);
