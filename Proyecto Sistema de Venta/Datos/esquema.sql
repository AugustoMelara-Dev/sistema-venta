-- Esquema de la base de datos del Sistema de Venta (MySQL / MariaDB).
-- El programa ejecuta este archivo al iniciar; todas las sentencias son seguras de repetir.

CREATE TABLE IF NOT EXISTS usuarios (
  id INT NOT NULL AUTO_INCREMENT,
  codigo VARCHAR(20) NOT NULL,
  nombre VARCHAR(80) NOT NULL,
  clave_hash VARCHAR(255) NOT NULL,
  tipo VARCHAR(20) NOT NULL DEFAULT 'Empleado',
  activo TINYINT(1) NOT NULL DEFAULT 1,
  cambiar_clave TINYINT(1) NOT NULL DEFAULT 0,
  intentos_fallidos INT NOT NULL DEFAULT 0,
  bloqueado_hasta DATETIME NULL,
  creado DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (id),
  UNIQUE KEY uq_usuarios_codigo (codigo),
  UNIQUE KEY uq_usuarios_nombre (nombre)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS genero (
  codigo VARCHAR(20) NOT NULL,
  nombre VARCHAR(80) NOT NULL,
  PRIMARY KEY (codigo),
  UNIQUE KEY uq_genero_nombre (nombre)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS productos (
  codigo VARCHAR(30) NOT NULL,
  codigo_barras VARCHAR(64) NULL,
  descripcion VARCHAR(255) NOT NULL,
  nombre VARCHAR(150) NOT NULL DEFAULT '',
  genero VARCHAR(80) NOT NULL DEFAULT '',
  precio DECIMAL(12,2) NOT NULL DEFAULT 0,
  stock DECIMAL(12,3) NOT NULL DEFAULT 0,
  stock_minimo DECIMAL(12,3) NOT NULL DEFAULT 5,
  PRIMARY KEY (codigo),
  UNIQUE KEY uq_productos_barras (codigo_barras)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS clientes (
  codigo VARCHAR(20) NOT NULL,
  nombre VARCHAR(150) NOT NULL,
  direccion VARCHAR(255) NOT NULL DEFAULT '',
  ruc VARCHAR(30) NOT NULL DEFAULT '',
  dni VARCHAR(30) NOT NULL DEFAULT '',
  celular VARCHAR(30) NOT NULL DEFAULT '',
  mail VARCHAR(120) NOT NULL DEFAULT '',
  fecha_registro DATE NULL,
  fecha DATE NULL,
  PRIMARY KEY (codigo)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS ventas (
  id INT NOT NULL AUTO_INCREMENT,
  fecha DATETIME NOT NULL,
  cliente_codigo VARCHAR(20) NULL,
  cliente_nombre VARCHAR(150) NOT NULL DEFAULT '',
  cliente_ruc VARCHAR(30) NOT NULL DEFAULT '',
  cajero VARCHAR(80) NOT NULL DEFAULT '',
  subtotal DECIMAL(12,2) NOT NULL DEFAULT 0,
  descuento DECIMAL(12,2) NOT NULL DEFAULT 0,
  impuesto DECIMAL(12,2) NOT NULL DEFAULT 0,
  impuesto_porc DECIMAL(5,2) NOT NULL DEFAULT 0,
  total DECIMAL(12,2) NOT NULL DEFAULT 0,
  recibido DECIMAL(12,2) NOT NULL DEFAULT 0,
  cambio DECIMAL(12,2) NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  KEY ix_ventas_fecha (fecha)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS detalle_venta (
  id INT NOT NULL AUTO_INCREMENT,
  venta_id INT NOT NULL,
  producto_codigo VARCHAR(30) NOT NULL,
  descripcion VARCHAR(255) NOT NULL,
  cantidad DECIMAL(12,3) NOT NULL,
  precio DECIMAL(12,2) NOT NULL,
  importe DECIMAL(12,2) NOT NULL,
  PRIMARY KEY (id),
  KEY ix_detalle_venta (venta_id),
  CONSTRAINT fk_detalle_venta FOREIGN KEY (venta_id) REFERENCES ventas (id) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Turnos de caja: apertura con fondo inicial y cierre con arqueo del efectivo.
CREATE TABLE IF NOT EXISTS turnos_caja (
  id INT NOT NULL AUTO_INCREMENT,
  abierto DATETIME NOT NULL,
  cerrado DATETIME NULL,
  usuario_apertura VARCHAR(80) NOT NULL DEFAULT '',
  usuario_cierre VARCHAR(80) NOT NULL DEFAULT '',
  monto_inicial DECIMAL(12,2) NOT NULL DEFAULT 0,
  efectivo_esperado DECIMAL(12,2) NULL,
  efectivo_contado DECIMAL(12,2) NULL,
  diferencia DECIMAL(12,2) NULL,
  nota VARCHAR(255) NOT NULL DEFAULT '',
  PRIMARY KEY (id),
  KEY ix_turnos_cerrado (cerrado)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Entradas y salidas de efectivo que no son ventas (cambio, pago a proveedor, retiro...).
CREATE TABLE IF NOT EXISTS movimientos_caja (
  id INT NOT NULL AUTO_INCREMENT,
  turno_id INT NOT NULL,
  fecha DATETIME NOT NULL,
  tipo VARCHAR(10) NOT NULL,
  monto DECIMAL(12,2) NOT NULL,
  concepto VARCHAR(255) NOT NULL DEFAULT '',
  usuario VARCHAR(80) NOT NULL DEFAULT '',
  PRIMARY KEY (id),
  KEY ix_movcaja_turno (turno_id),
  CONSTRAINT fk_movcaja_turno FOREIGN KEY (turno_id) REFERENCES turnos_caja (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Kardex: cada cambio de stock (venta, entrada de mercadería, ajuste, anulación).
CREATE TABLE IF NOT EXISTS movimientos_inventario (
  id INT NOT NULL AUTO_INCREMENT,
  fecha DATETIME NOT NULL,
  producto_codigo VARCHAR(30) NOT NULL,
  tipo VARCHAR(20) NOT NULL,
  cantidad DECIMAL(12,3) NOT NULL,
  stock_resultante DECIMAL(12,3) NOT NULL,
  referencia VARCHAR(150) NOT NULL DEFAULT '',
  usuario VARCHAR(80) NOT NULL DEFAULT '',
  PRIMARY KEY (id),
  KEY ix_movinv_producto (producto_codigo, fecha),
  KEY ix_movinv_fecha (fecha)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Ajustes que deben ser iguales en todas las cajas (país fiscal, tasas de impuesto).
CREATE TABLE IF NOT EXISTS ajustes (
  clave VARCHAR(60) NOT NULL,
  valor VARCHAR(255) NOT NULL DEFAULT '',
  PRIMARY KEY (clave)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Autorizaciones de numeración fiscal (en Honduras, el CAI que entrega el SAR con su rango
-- y fecha límite de emisión). "siguiente" es el próximo correlativo que se va a usar.
CREATE TABLE IF NOT EXISTS fiscal_autorizaciones (
  id INT NOT NULL AUTO_INCREMENT,
  tipo_documento CHAR(2) NOT NULL DEFAULT '01',
  cai VARCHAR(40) NOT NULL,
  establecimiento CHAR(3) NOT NULL,
  punto_emision CHAR(3) NOT NULL,
  rango_desde INT NOT NULL,
  rango_hasta INT NOT NULL,
  siguiente INT NOT NULL,
  fecha_limite DATE NOT NULL,
  activa TINYINT(1) NOT NULL DEFAULT 1,
  creada DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  usuario VARCHAR(80) NOT NULL DEFAULT '',
  PRIMARY KEY (id),
  UNIQUE KEY uq_fiscal_aut (cai, tipo_documento, establecimiento, punto_emision, rango_desde),
  KEY ix_fiscal_aut_punto (tipo_documento, establecimiento, punto_emision, activa)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Documentos fiscales emitidos. Lo emitido no se modifica: solo puede pasar a "Anulada".
-- Guarda una copia de los datos tal como se imprimieron (emisor, cliente, CAI, desglose).
CREATE TABLE IF NOT EXISTS fiscal_documentos (
  id INT NOT NULL AUTO_INCREMENT,
  venta_id INT NOT NULL,
  tipo_documento CHAR(2) NOT NULL DEFAULT '01',
  autorizacion_id INT NOT NULL,
  correlativo INT NOT NULL,
  numero VARCHAR(19) NOT NULL,
  cai VARCHAR(40) NOT NULL,
  fecha_limite DATE NOT NULL,
  rango_desde VARCHAR(19) NOT NULL,
  rango_hasta VARCHAR(19) NOT NULL,
  fecha DATETIME NOT NULL,
  emisor_nombre VARCHAR(150) NOT NULL DEFAULT '',
  emisor_rtn VARCHAR(20) NOT NULL DEFAULT '',
  cliente_nombre VARCHAR(150) NOT NULL DEFAULT '',
  cliente_rtn VARCHAR(20) NOT NULL DEFAULT '',
  base_general DECIMAL(12,2) NOT NULL DEFAULT 0,
  base_especial DECIMAL(12,2) NOT NULL DEFAULT 0,
  base_exenta DECIMAL(12,2) NOT NULL DEFAULT 0,
  tasa_general DECIMAL(5,2) NOT NULL DEFAULT 0,
  tasa_especial DECIMAL(5,2) NOT NULL DEFAULT 0,
  isv_general DECIMAL(12,2) NOT NULL DEFAULT 0,
  isv_especial DECIMAL(12,2) NOT NULL DEFAULT 0,
  descuento DECIMAL(12,2) NOT NULL DEFAULT 0,
  total DECIMAL(12,2) NOT NULL DEFAULT 0,
  estado VARCHAR(12) NOT NULL DEFAULT 'Emitida',
  anulada_por VARCHAR(80) NOT NULL DEFAULT '',
  anulada_fecha DATETIME NULL,
  anulada_motivo VARCHAR(255) NOT NULL DEFAULT '',
  PRIMARY KEY (id),
  UNIQUE KEY uq_fiscal_correlativo (autorizacion_id, correlativo),
  UNIQUE KEY uq_fiscal_venta (venta_id, tipo_documento),
  KEY ix_fiscal_fecha (fecha),
  CONSTRAINT fk_fiscal_autorizacion FOREIGN KEY (autorizacion_id) REFERENCES fiscal_autorizaciones (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
