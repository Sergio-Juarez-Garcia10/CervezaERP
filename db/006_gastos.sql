-- =====================================================
-- Migración 006: gastos
-- PostgreSQL 14+. Ejecutar UNA vez sobre la base existente.
-- Es segura de repetir: no pisa datos.
-- =====================================================

BEGIN;

CREATE TABLE IF NOT EXISTS gastos (
    id                      bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    fecha                   timestamptz   NOT NULL,
    categoria               varchar(30)   NOT NULL,
    descripcion             varchar(200)  NOT NULL,
    monto                   numeric(12,2) NOT NULL CHECK (monto > 0),
    metodo_pago             varchar(20)   NOT NULL CHECK (metodo_pago IN ('EFECTIVO','TRANSFERENCIA','TARJETA')),
    beneficiario            varchar(100),
    notas                   varchar(500),
    usuario_id              bigint REFERENCES usuarios(id),
    anulado                 boolean       NOT NULL DEFAULT false,
    anulado_en              timestamptz,
    anulado_por_usuario_id  bigint REFERENCES usuarios(id),
    motivo_anulacion        varchar(200),
    creado_en               timestamptz   NOT NULL DEFAULT now(),
    actualizado_en          timestamptz   NOT NULL DEFAULT now(),
    -- Un gasto anulado siempre dice cuándo y por qué
    CHECK (anulado = false OR (anulado_en IS NOT NULL AND motivo_anulacion IS NOT NULL))
);

CREATE INDEX IF NOT EXISTS ix_gastos_fecha      ON gastos (fecha DESC);
CREATE INDEX IF NOT EXISTS ix_gastos_categoria  ON gastos (categoria);
CREATE INDEX IF NOT EXISTS ix_gastos_usuario_id ON gastos (usuario_id);

DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_trigger WHERE tgname = 'trg_gastos_actualizado_en') THEN
        CREATE TRIGGER trg_gastos_actualizado_en BEFORE UPDATE ON gastos
        FOR EACH ROW EXECUTE FUNCTION set_actualizado_en();
    END IF;
END $$;

COMMIT;
