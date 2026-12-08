-- =====================================================
-- Migración 002: usuarios, bitácora y "quién lo hizo"
-- PostgreSQL 14+. Ejecutar UNA vez sobre la base existente
-- (después de schema.sql). Es segura de repetir: no pisa datos.
-- =====================================================

BEGIN;

-- ---------- USUARIOS ----------
CREATE TABLE IF NOT EXISTS usuarios (
    id                bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    nombre_usuario    varchar(30)  NOT NULL,
    nombre_completo   varchar(100) NOT NULL,
    hash_contrasena   varchar(500) NOT NULL,
    rol               varchar(10)  NOT NULL CHECK (rol IN ('DUENO','EMPLEADO')),
    activo            boolean      NOT NULL DEFAULT true,
    sello_seguridad   varchar(36)  NOT NULL,
    intentos_fallidos int          NOT NULL DEFAULT 0 CHECK (intentos_fallidos >= 0),
    bloqueado_hasta   timestamptz,
    ultimo_acceso_en  timestamptz,
    creado_en         timestamptz  NOT NULL DEFAULT now(),
    actualizado_en    timestamptz  NOT NULL DEFAULT now()
);

CREATE UNIQUE INDEX IF NOT EXISTS ux_usuarios_nombre_usuario ON usuarios (nombre_usuario);

-- ---------- BITÁCORA ----------
CREATE TABLE IF NOT EXISTS bitacora (
    id               bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    accion           varchar(50)  NOT NULL,
    detalle          varchar(500),
    usuario_id       bigint REFERENCES usuarios(id),
    creado_en        timestamptz  NOT NULL DEFAULT now(),
    actualizado_en   timestamptz  NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS ix_bitacora_creado_en  ON bitacora (creado_en);
CREATE INDEX IF NOT EXISTS ix_bitacora_usuario_id ON bitacora (usuario_id);

-- ---------- QUIÉN REGISTRÓ CADA OPERACIÓN ----------
-- Nulo en los registros anteriores a que existieran los usuarios.
ALTER TABLE compras                ADD COLUMN IF NOT EXISTS usuario_id bigint REFERENCES usuarios(id);
ALTER TABLE ventas                 ADD COLUMN IF NOT EXISTS usuario_id bigint REFERENCES usuarios(id);
ALTER TABLE movimientos_inventario ADD COLUMN IF NOT EXISTS usuario_id bigint REFERENCES usuarios(id);

CREATE INDEX IF NOT EXISTS ix_compras_usuario_id    ON compras (usuario_id);
CREATE INDEX IF NOT EXISTS ix_ventas_usuario_id     ON ventas (usuario_id);
CREATE INDEX IF NOT EXISTS ix_movimientos_usuario_id ON movimientos_inventario (usuario_id);

-- ---------- TRIGGERS DE AUDITORÍA (actualizado_en) ----------
DO $$
DECLARE t text;
BEGIN
    FOREACH t IN ARRAY ARRAY['usuarios','bitacora']
    LOOP
        IF NOT EXISTS (
            SELECT 1 FROM pg_trigger WHERE tgname = format('trg_%s_actualizado_en', t)
        ) THEN
            EXECUTE format(
                'CREATE TRIGGER trg_%I_actualizado_en BEFORE UPDATE ON %I
                 FOR EACH ROW EXECUTE FUNCTION set_actualizado_en();', t, t);
        END IF;
    END LOOP;
END $$;

COMMIT;
