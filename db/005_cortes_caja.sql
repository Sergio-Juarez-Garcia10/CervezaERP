-- =====================================================
-- Migración 005: corte de caja
-- PostgreSQL 14+. Ejecutar UNA vez sobre la base existente.
-- Es segura de repetir: no pisa datos.
-- =====================================================

BEGIN;

CREATE TABLE IF NOT EXISTS cortes_caja (
    id                   bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    desde                timestamptz   NOT NULL,
    hasta                timestamptz   NOT NULL,
    fondo_inicial        numeric(12,2) NOT NULL CHECK (fondo_inicial >= 0),
    numero_ventas        int           NOT NULL CHECK (numero_ventas >= 0),
    ventas_efectivo      numeric(12,2) NOT NULL CHECK (ventas_efectivo >= 0),
    ventas_transferencia numeric(12,2) NOT NULL CHECK (ventas_transferencia >= 0),
    ventas_tarjeta       numeric(12,2) NOT NULL CHECK (ventas_tarjeta >= 0),
    retiros              numeric(12,2) NOT NULL CHECK (retiros >= 0),
    efectivo_esperado    numeric(12,2) NOT NULL,
    efectivo_contado     numeric(12,2) NOT NULL CHECK (efectivo_contado >= 0),
    diferencia           numeric(12,2) NOT NULL,
    fondo_siguiente      numeric(12,2) NOT NULL CHECK (fondo_siguiente >= 0),
    notas                varchar(500),
    usuario_id           bigint REFERENCES usuarios(id),
    creado_en            timestamptz   NOT NULL DEFAULT now(),
    actualizado_en       timestamptz   NOT NULL DEFAULT now(),
    CHECK (hasta > desde)
);

-- Cada corte empieza donde terminó el anterior; este índice impide dos cortes con el mismo inicio.
CREATE UNIQUE INDEX IF NOT EXISTS ux_cortes_caja_desde ON cortes_caja (desde);
CREATE INDEX IF NOT EXISTS ix_cortes_caja_hasta ON cortes_caja (hasta DESC);

DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_trigger WHERE tgname = 'trg_cortes_caja_actualizado_en') THEN
        CREATE TRIGGER trg_cortes_caja_actualizado_en BEFORE UPDATE ON cortes_caja
        FOR EACH ROW EXECUTE FUNCTION set_actualizado_en();
    END IF;
END $$;

COMMIT;
