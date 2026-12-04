-- =====================================================
-- Modelo de base de datos MVP - Negocio de cerveza
-- PostgreSQL 14+
-- Reglas: inventario en piezas, costo promedio ponderado,
-- llaves bigint, dinero en numeric, auditoria en todas las tablas
-- =====================================================

-- Funcion que actualiza actualizado_en en cada UPDATE
CREATE OR REPLACE FUNCTION set_actualizado_en()
RETURNS trigger AS $$
BEGIN
    NEW.actualizado_en = now();
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

-- ---------- PRODUCTOS ----------
CREATE TABLE productos (
    id                    bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    nombre                varchar(150) NOT NULL,
    marca                 varchar(100),
    costo_promedio_pieza  numeric(12,4) NOT NULL DEFAULT 0 CHECK (costo_promedio_pieza >= 0),
    activo                boolean NOT NULL DEFAULT true,
    creado_en             timestamptz NOT NULL DEFAULT now(),
    actualizado_en        timestamptz NOT NULL DEFAULT now()
);

-- ---------- PRESENTACIONES ----------
CREATE TABLE presentaciones (
    id               bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    producto_id      bigint NOT NULL REFERENCES productos(id),
    nombre           varchar(50) NOT NULL,            -- Charola, Six-pack, Pieza
    piezas           int NOT NULL CHECK (piezas > 0), -- 24, 6, 1
    precio_venta     numeric(12,2) CHECK (precio_venta >= 0),
    se_compra        boolean NOT NULL DEFAULT false,
    se_vende         boolean NOT NULL DEFAULT false,
    activo           boolean NOT NULL DEFAULT true,
    creado_en        timestamptz NOT NULL DEFAULT now(),
    actualizado_en   timestamptz NOT NULL DEFAULT now(),
    UNIQUE (producto_id, nombre)
);

-- ---------- COMPRAS ----------
CREATE TABLE compras (
    id               bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    fecha            timestamptz NOT NULL DEFAULT now(),
    total            numeric(12,2) NOT NULL DEFAULT 0 CHECK (total >= 0),
    notas            varchar(500),
    creado_en        timestamptz NOT NULL DEFAULT now(),
    actualizado_en   timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE compra_detalles (
    id               bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    compra_id        bigint NOT NULL REFERENCES compras(id),
    presentacion_id  bigint NOT NULL REFERENCES presentaciones(id),
    cantidad         int NOT NULL CHECK (cantidad > 0),
    costo_unitario   numeric(12,2) NOT NULL CHECK (costo_unitario >= 0), -- ej. 400 por charola
    piezas_totales   int NOT NULL CHECK (piezas_totales > 0),
    costo_por_pieza  numeric(12,4) NOT NULL CHECK (costo_por_pieza >= 0),
    creado_en        timestamptz NOT NULL DEFAULT now(),
    actualizado_en   timestamptz NOT NULL DEFAULT now()
);

-- ---------- VENTAS ----------
CREATE TABLE ventas (
    id               bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    fecha            timestamptz NOT NULL DEFAULT now(),
    total            numeric(12,2) NOT NULL DEFAULT 0 CHECK (total >= 0),
    metodo_pago      varchar(20) NOT NULL DEFAULT 'EFECTIVO'
                     CHECK (metodo_pago IN ('EFECTIVO','TRANSFERENCIA','TARJETA')),
    notas            varchar(500),
    creado_en        timestamptz NOT NULL DEFAULT now(),
    actualizado_en   timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE venta_detalles (
    id               bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    venta_id         bigint NOT NULL REFERENCES ventas(id),
    presentacion_id  bigint NOT NULL REFERENCES presentaciones(id),
    cantidad         int NOT NULL CHECK (cantidad > 0),
    precio_unitario  numeric(12,2) NOT NULL CHECK (precio_unitario >= 0), -- ej. 140 por six-pack
    piezas_totales   int NOT NULL CHECK (piezas_totales > 0),
    costo_por_pieza  numeric(12,4) NOT NULL CHECK (costo_por_pieza >= 0), -- costo al momento de vender
    creado_en        timestamptz NOT NULL DEFAULT now(),
    actualizado_en   timestamptz NOT NULL DEFAULT now()
);

-- ---------- EXISTENCIAS (stock actual en piezas) ----------
CREATE TABLE existencias (
    producto_id      bigint PRIMARY KEY REFERENCES productos(id),
    piezas           int NOT NULL DEFAULT 0 CHECK (piezas >= 0),
    creado_en        timestamptz NOT NULL DEFAULT now(),
    actualizado_en   timestamptz NOT NULL DEFAULT now()
);

-- ---------- MOVIMIENTOS DE INVENTARIO (kardex) ----------
CREATE TABLE movimientos_inventario (
    id               bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    producto_id      bigint NOT NULL REFERENCES productos(id),
    fecha            timestamptz NOT NULL DEFAULT now(),
    tipo             varchar(10) NOT NULL CHECK (tipo IN ('COMPRA','VENTA','AJUSTE','MERMA')),
    piezas           int NOT NULL CHECK (piezas <> 0), -- positivo entra, negativo sale
    costo_por_pieza  numeric(12,4) NOT NULL CHECK (costo_por_pieza >= 0),
    referencia_id    bigint,                           -- id de la compra o venta de origen
    notas            varchar(500),
    creado_en        timestamptz NOT NULL DEFAULT now(),
    actualizado_en   timestamptz NOT NULL DEFAULT now()
);

-- ---------- INDICES ----------
CREATE INDEX ix_presentaciones_producto   ON presentaciones(producto_id);
CREATE INDEX ix_compras_fecha             ON compras(fecha);
CREATE INDEX ix_compra_detalles_compra    ON compra_detalles(compra_id);
CREATE INDEX ix_ventas_fecha              ON ventas(fecha);
CREATE INDEX ix_venta_detalles_venta      ON venta_detalles(venta_id);
CREATE INDEX ix_movimientos_producto_fecha ON movimientos_inventario(producto_id, fecha);

-- ---------- TRIGGERS DE AUDITORIA ----------
DO $$
DECLARE t text;
BEGIN
    FOREACH t IN ARRAY ARRAY[
        'productos','presentaciones','compras','compra_detalles',
        'ventas','venta_detalles','existencias','movimientos_inventario'
    ]
    LOOP
        EXECUTE format(
            'CREATE TRIGGER trg_%I_actualizado_en BEFORE UPDATE ON %I
             FOR EACH ROW EXECUTE FUNCTION set_actualizado_en();', t, t);
    END LOOP;
END $$;

-- =====================================================
-- DATOS INICIALES: Modelo Especial 355 ml lata
-- =====================================================
INSERT INTO productos (nombre, marca) VALUES ('Modelo Especial 355 ml lata', 'Modelo');

INSERT INTO existencias (producto_id, piezas) VALUES (1, 0);

INSERT INTO presentaciones (producto_id, nombre, piezas, precio_venta, se_compra, se_vende) VALUES
    (1, 'Charola',  24, NULL, true,  false),  -- se compra a $400
    (1, 'Six-pack',  6, 140,  false, true),   -- se vende a $140
    (1, 'Pieza',     1, 24,   false, true);   -- se vende suelta a $24
