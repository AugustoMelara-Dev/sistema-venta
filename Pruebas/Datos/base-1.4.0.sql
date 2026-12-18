
/*!40101 SET @OLD_CHARACTER_SET_CLIENT=@@CHARACTER_SET_CLIENT */;
/*!40101 SET @OLD_CHARACTER_SET_RESULTS=@@CHARACTER_SET_RESULTS */;
/*!40101 SET @OLD_COLLATION_CONNECTION=@@COLLATION_CONNECTION */;
/*!40101 SET NAMES utf8mb4 */;
/*!40103 SET @OLD_TIME_ZONE=@@TIME_ZONE */;
/*!40103 SET TIME_ZONE='+00:00' */;
/*!40014 SET @OLD_UNIQUE_CHECKS=@@UNIQUE_CHECKS, UNIQUE_CHECKS=0 */;
/*!40014 SET @OLD_FOREIGN_KEY_CHECKS=@@FOREIGN_KEY_CHECKS, FOREIGN_KEY_CHECKS=0 */;
/*!40101 SET @OLD_SQL_MODE=@@SQL_MODE, SQL_MODE='NO_AUTO_VALUE_ON_ZERO' */;
/*!40111 SET @OLD_SQL_NOTES=@@SQL_NOTES, SQL_NOTES=0 */;
DROP TABLE IF EXISTS `abonos_apartado`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `abonos_apartado` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `apartado_id` int(11) NOT NULL,
  `fecha` datetime NOT NULL,
  `monto` decimal(12,2) NOT NULL,
  `metodo` varchar(20) NOT NULL DEFAULT '',
  `referencia` varchar(120) NOT NULL DEFAULT '',
  `usuario` varchar(80) NOT NULL DEFAULT '',
  `turno_id` int(11) DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `ix_abonos_apartado` (`apartado_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `abonos_apartado` WRITE;
/*!40000 ALTER TABLE `abonos_apartado` DISABLE KEYS */;
/*!40000 ALTER TABLE `abonos_apartado` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `ajustes`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `ajustes` (
  `clave` varchar(60) NOT NULL,
  `valor` varchar(255) NOT NULL DEFAULT '',
  PRIMARY KEY (`clave`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `ajustes` WRITE;
/*!40000 ALTER TABLE `ajustes` DISABLE KEYS */;
INSERT INTO `ajustes` VALUES ('esquema.version','15'),('permisos.iniciales','1'),('tienda.id','bcb452e8-fad0-11f1-a253-0a002700000e'),('venta.descuento','15'),('venta.impuesto','15');
/*!40000 ALTER TABLE `ajustes` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `apartados`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `apartados` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `fecha` datetime NOT NULL,
  `vence` date NOT NULL,
  `cliente_codigo` varchar(20) NOT NULL,
  `cliente_nombre` varchar(150) NOT NULL DEFAULT '',
  `total` decimal(12,2) NOT NULL,
  `tasa_general` decimal(5,2) NOT NULL DEFAULT 0.00,
  `tasa_especial` decimal(5,2) NOT NULL DEFAULT 0.00,
  `estado` varchar(12) NOT NULL DEFAULT 'Pendiente',
  `usuario` varchar(80) NOT NULL DEFAULT '',
  `venta_id` int(11) DEFAULT NULL,
  `cerrado` datetime DEFAULT NULL,
  `motivo` varchar(200) NOT NULL DEFAULT '',
  `precios_con_isv` tinyint(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (`id`),
  KEY `ix_apartados_estado` (`estado`,`id`),
  KEY `ix_apartados_cliente` (`cliente_codigo`),
  KEY `ix_apartados_venta` (`venta_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `apartados` WRITE;
/*!40000 ALTER TABLE `apartados` DISABLE KEYS */;
/*!40000 ALTER TABLE `apartados` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `bitacora`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `bitacora` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `fecha` datetime NOT NULL DEFAULT current_timestamp(),
  `usuario` varchar(80) NOT NULL DEFAULT '',
  `accion` varchar(40) NOT NULL,
  `detalle` varchar(500) NOT NULL DEFAULT '',
  `autorizado_por` varchar(80) NOT NULL DEFAULT '',
  `equipo` varchar(80) NOT NULL DEFAULT '',
  `anterior` char(64) DEFAULT NULL,
  `huella` char(64) DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `ix_bitacora_fecha` (`fecha`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `bitacora` WRITE;
/*!40000 ALTER TABLE `bitacora` DISABLE KEYS */;
/*!40000 ALTER TABLE `bitacora` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `bitacora_cadena`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `bitacora_cadena` (
  `id` int(11) NOT NULL,
  `ultima` char(64) NOT NULL DEFAULT '',
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `bitacora_cadena` WRITE;
/*!40000 ALTER TABLE `bitacora_cadena` DISABLE KEYS */;
/*!40000 ALTER TABLE `bitacora_cadena` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `cajas`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `cajas` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `nombre` varchar(60) NOT NULL,
  `equipo` varchar(80) NOT NULL DEFAULT '',
  `activa` tinyint(1) NOT NULL DEFAULT 1,
  PRIMARY KEY (`id`),
  UNIQUE KEY `ux_cajas_nombre` (`nombre`)
) ENGINE=InnoDB AUTO_INCREMENT=2 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `cajas` WRITE;
/*!40000 ALTER TABLE `cajas` DISABLE KEYS */;
INSERT INTO `cajas` VALUES (1,'Caja 1','',1);
/*!40000 ALTER TABLE `cajas` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `clientes`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `clientes` (
  `codigo` varchar(20) NOT NULL,
  `nombre` varchar(150) NOT NULL,
  `direccion` varchar(255) NOT NULL DEFAULT '',
  `ruc` varchar(30) NOT NULL DEFAULT '',
  `dni` varchar(30) NOT NULL DEFAULT '',
  `celular` varchar(30) NOT NULL DEFAULT '',
  `mail` varchar(120) NOT NULL DEFAULT '',
  `fecha_registro` date DEFAULT NULL,
  `fecha` date DEFAULT NULL,
  `exento` tinyint(1) NOT NULL DEFAULT 0,
  `limite_credito` decimal(12,2) NOT NULL DEFAULT 0.00,
  `lista_id` int(11) DEFAULT NULL,
  PRIMARY KEY (`codigo`),
  KEY `ix_clientes_nombre` (`nombre`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `clientes` WRITE;
/*!40000 ALTER TABLE `clientes` DISABLE KEYS */;
INSERT INTO `clientes` VALUES ('CL001','Consumidor final','','','','','','2026-12-18','2026-12-18',0,0.00,NULL),('CL900','Cliente de la 1.4.0','','08011990000999','','99990000','',NULL,NULL,0,0.00,NULL);
/*!40000 ALTER TABLE `clientes` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `codigos_producto`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `codigos_producto` (
  `codigo` varchar(64) NOT NULL,
  `producto_codigo` varchar(30) NOT NULL,
  PRIMARY KEY (`codigo`),
  KEY `ix_codigos_producto` (`producto_codigo`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `codigos_producto` WRITE;
/*!40000 ALTER TABLE `codigos_producto` DISABLE KEYS */;
/*!40000 ALTER TABLE `codigos_producto` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `cola_impresion`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `cola_impresion` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `equipo` varchar(80) NOT NULL,
  `tipo` varchar(20) NOT NULL,
  `referencia` int(11) NOT NULL,
  `creado` datetime NOT NULL DEFAULT current_timestamp(),
  `intentos` int(11) NOT NULL DEFAULT 0,
  `ultimo_error` varchar(255) NOT NULL DEFAULT '',
  `impreso` datetime DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `ix_cola_pendiente` (`equipo`,`impreso`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `cola_impresion` WRITE;
/*!40000 ALTER TABLE `cola_impresion` DISABLE KEYS */;
/*!40000 ALTER TABLE `cola_impresion` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `comandas`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `comandas` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `mesa_id` int(11) NOT NULL,
  `estado` varchar(12) NOT NULL DEFAULT 'Abierta',
  `abierta` datetime NOT NULL,
  `mesero` varchar(80) NOT NULL DEFAULT '',
  `personas` int(11) NOT NULL DEFAULT 0,
  `venta_id` int(11) DEFAULT NULL,
  `cerrada` datetime DEFAULT NULL,
  `motivo` varchar(200) NOT NULL DEFAULT '',
  PRIMARY KEY (`id`),
  KEY `ix_comandas_mesa` (`mesa_id`,`estado`),
  KEY `ix_comandas_venta` (`venta_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `comandas` WRITE;
/*!40000 ALTER TABLE `comandas` DISABLE KEYS */;
/*!40000 ALTER TABLE `comandas` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `componentes_producto`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `componentes_producto` (
  `producto_codigo` varchar(30) NOT NULL,
  `componente_codigo` varchar(30) NOT NULL,
  `cantidad` decimal(12,3) NOT NULL,
  PRIMARY KEY (`producto_codigo`,`componente_codigo`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `componentes_producto` WRITE;
/*!40000 ALTER TABLE `componentes_producto` DISABLE KEYS */;
/*!40000 ALTER TABLE `componentes_producto` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `componentes_vendidos`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `componentes_vendidos` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `venta_id` int(11) NOT NULL,
  `producto_codigo` varchar(30) NOT NULL,
  `componente_codigo` varchar(30) NOT NULL,
  `cantidad` decimal(12,3) NOT NULL,
  `devuelto` decimal(12,3) NOT NULL DEFAULT 0.000,
  PRIMARY KEY (`id`),
  KEY `ix_componentes_vendidos` (`venta_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `componentes_vendidos` WRITE;
/*!40000 ALTER TABLE `componentes_vendidos` DISABLE KEYS */;
/*!40000 ALTER TABLE `componentes_vendidos` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `compras`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `compras` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `fecha` datetime NOT NULL,
  `proveedor_id` int(11) NOT NULL,
  `factura` varchar(40) NOT NULL DEFAULT '',
  `usuario` varchar(80) NOT NULL DEFAULT '',
  `total` decimal(12,2) NOT NULL DEFAULT 0.00,
  `nota` varchar(255) NOT NULL DEFAULT '',
  `estado` varchar(12) NOT NULL DEFAULT 'Recibida',
  `anulada_por` varchar(80) NOT NULL DEFAULT '',
  `anulada_motivo` varchar(255) NOT NULL DEFAULT '',
  `al_credito` tinyint(1) NOT NULL DEFAULT 0,
  `pedido_id` int(11) DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `ix_compras_fecha` (`fecha`),
  KEY `ix_compras_proveedor` (`proveedor_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `compras` WRITE;
/*!40000 ALTER TABLE `compras` DISABLE KEYS */;
/*!40000 ALTER TABLE `compras` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `cotizaciones`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `cotizaciones` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `fecha` datetime NOT NULL,
  `vence` date NOT NULL,
  `cliente_codigo` varchar(20) DEFAULT NULL,
  `cliente_nombre` varchar(150) NOT NULL DEFAULT '',
  `nota` varchar(200) NOT NULL DEFAULT '',
  `subtotal` decimal(12,2) NOT NULL DEFAULT 0.00,
  `impuesto` decimal(12,2) NOT NULL DEFAULT 0.00,
  `total` decimal(12,2) NOT NULL DEFAULT 0.00,
  `tasa_general` decimal(5,2) NOT NULL DEFAULT 0.00,
  `tasa_especial` decimal(5,2) NOT NULL DEFAULT 0.00,
  `usuario` varchar(80) NOT NULL DEFAULT '',
  `precios_con_isv` tinyint(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (`id`),
  KEY `ix_cotizaciones_fecha` (`fecha`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `cotizaciones` WRITE;
/*!40000 ALTER TABLE `cotizaciones` DISABLE KEYS */;
/*!40000 ALTER TABLE `cotizaciones` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `cuenta_cliente`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `cuenta_cliente` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `cliente_codigo` varchar(20) NOT NULL,
  `fecha` datetime NOT NULL,
  `tipo` varchar(20) NOT NULL,
  `monto` decimal(12,2) NOT NULL,
  `venta_id` int(11) DEFAULT NULL,
  `referencia` varchar(120) NOT NULL DEFAULT '',
  `metodo` varchar(20) NOT NULL DEFAULT '',
  `usuario` varchar(80) NOT NULL DEFAULT '',
  `turno_id` int(11) DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `ix_cuenta_cliente` (`cliente_codigo`,`fecha`),
  KEY `ix_cuenta_venta` (`venta_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `cuenta_cliente` WRITE;
/*!40000 ALTER TABLE `cuenta_cliente` DISABLE KEYS */;
/*!40000 ALTER TABLE `cuenta_cliente` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `detalle_apartado`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `detalle_apartado` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `apartado_id` int(11) NOT NULL,
  `producto_codigo` varchar(50) NOT NULL,
  `descripcion` varchar(255) NOT NULL DEFAULT '',
  `cantidad` decimal(12,3) NOT NULL,
  `precio` decimal(12,2) NOT NULL,
  `impuesto` varchar(20) NOT NULL DEFAULT 'general',
  `controla_stock` tinyint(1) NOT NULL DEFAULT 1,
  PRIMARY KEY (`id`),
  KEY `ix_detalle_apartado` (`apartado_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `detalle_apartado` WRITE;
/*!40000 ALTER TABLE `detalle_apartado` DISABLE KEYS */;
/*!40000 ALTER TABLE `detalle_apartado` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `detalle_comanda`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `detalle_comanda` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `comanda_id` int(11) NOT NULL,
  `producto_codigo` varchar(30) NOT NULL,
  `descripcion` varchar(255) NOT NULL DEFAULT '',
  `cantidad` decimal(12,3) NOT NULL,
  `enviado` decimal(12,3) NOT NULL DEFAULT 0.000,
  `nota` varchar(120) NOT NULL DEFAULT '',
  `estacion` varchar(20) NOT NULL DEFAULT '',
  `agregado` datetime NOT NULL,
  `usuario` varchar(80) NOT NULL DEFAULT '',
  PRIMARY KEY (`id`),
  KEY `ix_detalle_comanda` (`comanda_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `detalle_comanda` WRITE;
/*!40000 ALTER TABLE `detalle_comanda` DISABLE KEYS */;
/*!40000 ALTER TABLE `detalle_comanda` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `detalle_compra`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `detalle_compra` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `compra_id` int(11) NOT NULL,
  `producto_codigo` varchar(30) NOT NULL,
  `descripcion` varchar(255) NOT NULL DEFAULT '',
  `cantidad` decimal(12,3) NOT NULL,
  `costo` decimal(12,2) NOT NULL,
  `importe` decimal(12,2) NOT NULL,
  PRIMARY KEY (`id`),
  KEY `ix_detalle_compra` (`compra_id`),
  KEY `ix_detalle_compra_producto` (`producto_codigo`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `detalle_compra` WRITE;
/*!40000 ALTER TABLE `detalle_compra` DISABLE KEYS */;
/*!40000 ALTER TABLE `detalle_compra` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `detalle_cotizacion`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `detalle_cotizacion` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `cotizacion_id` int(11) NOT NULL,
  `producto_codigo` varchar(50) NOT NULL,
  `descripcion` varchar(255) NOT NULL DEFAULT '',
  `cantidad` decimal(12,3) NOT NULL,
  `precio` decimal(12,2) NOT NULL,
  `impuesto` varchar(20) NOT NULL DEFAULT 'general',
  PRIMARY KEY (`id`),
  KEY `ix_detalle_cotizacion` (`cotizacion_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `detalle_cotizacion` WRITE;
/*!40000 ALTER TABLE `detalle_cotizacion` DISABLE KEYS */;
/*!40000 ALTER TABLE `detalle_cotizacion` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `detalle_devolucion`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `detalle_devolucion` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `devolucion_id` int(11) NOT NULL,
  `detalle_id` int(11) NOT NULL,
  `producto_codigo` varchar(50) NOT NULL,
  `descripcion` varchar(200) NOT NULL DEFAULT '',
  `cantidad` decimal(12,3) NOT NULL,
  `precio` decimal(12,2) NOT NULL,
  `impuesto` varchar(10) NOT NULL DEFAULT 'general',
  `importe` decimal(12,2) NOT NULL,
  `devuelto_al_stock` tinyint(1) NOT NULL DEFAULT 1,
  PRIMARY KEY (`id`),
  KEY `ix_detalle_devolucion` (`devolucion_id`),
  KEY `ix_detalle_devolucion_linea` (`detalle_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `detalle_devolucion` WRITE;
/*!40000 ALTER TABLE `detalle_devolucion` DISABLE KEYS */;
/*!40000 ALTER TABLE `detalle_devolucion` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `detalle_pedido`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `detalle_pedido` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `pedido_id` int(11) NOT NULL,
  `producto_codigo` varchar(30) NOT NULL,
  `descripcion` varchar(255) NOT NULL DEFAULT '',
  `cantidad` decimal(12,3) NOT NULL,
  `recibido` decimal(12,3) NOT NULL DEFAULT 0.000,
  `costo` decimal(12,2) NOT NULL DEFAULT 0.00,
  PRIMARY KEY (`id`),
  KEY `ix_detalle_pedido` (`pedido_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `detalle_pedido` WRITE;
/*!40000 ALTER TABLE `detalle_pedido` DISABLE KEYS */;
/*!40000 ALTER TABLE `detalle_pedido` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `detalle_venta`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `detalle_venta` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `venta_id` int(11) NOT NULL,
  `producto_codigo` varchar(30) NOT NULL,
  `descripcion` varchar(255) NOT NULL,
  `cantidad` decimal(12,3) NOT NULL,
  `precio` decimal(12,2) NOT NULL,
  `importe` decimal(12,2) NOT NULL,
  `impuesto` varchar(10) NOT NULL DEFAULT 'general',
  `devuelto` decimal(12,3) NOT NULL DEFAULT 0.000,
  `costo` decimal(12,2) DEFAULT NULL,
  `precio_lista` decimal(12,2) DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `ix_detalle_venta` (`venta_id`),
  KEY `ix_detalle_producto` (`producto_codigo`,`venta_id`),
  CONSTRAINT `fk_detalle_venta` FOREIGN KEY (`venta_id`) REFERENCES `ventas` (`id`) ON DELETE CASCADE
) ENGINE=InnoDB AUTO_INCREMENT=6 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `detalle_venta` WRITE;
/*!40000 ALTER TABLE `detalle_venta` DISABLE KEYS */;
INSERT INTO `detalle_venta` VALUES (1,1,'P001','Producto',1.000,101.00,101.00,'general',0.000,61.00,NULL),(2,2,'P002','Producto',2.000,102.00,204.00,'general',0.000,62.00,NULL),(3,3,'P003','Producto',3.000,103.00,309.00,'general',0.000,63.00,NULL),(4,4,'P004','Producto',4.000,104.00,416.00,'general',0.000,64.00,NULL),(5,5,'P005','Producto',5.000,105.00,525.00,'general',0.000,65.00,NULL);
/*!40000 ALTER TABLE `detalle_venta` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `devoluciones`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `devoluciones` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `venta_id` int(11) NOT NULL,
  `fecha` datetime NOT NULL,
  `usuario` varchar(80) NOT NULL DEFAULT '',
  `autorizado_por` varchar(80) NOT NULL DEFAULT '',
  `motivo` varchar(255) NOT NULL DEFAULT '',
  `turno_id` int(11) DEFAULT NULL,
  `metodo_pago` varchar(20) NOT NULL DEFAULT 'Efectivo',
  `subtotal` decimal(12,2) NOT NULL DEFAULT 0.00,
  `descuento` decimal(12,2) NOT NULL DEFAULT 0.00,
  `impuesto` decimal(12,2) NOT NULL DEFAULT 0.00,
  `total` decimal(12,2) NOT NULL DEFAULT 0.00,
  `base_general` decimal(12,2) NOT NULL DEFAULT 0.00,
  `base_especial` decimal(12,2) NOT NULL DEFAULT 0.00,
  `base_exenta` decimal(12,2) NOT NULL DEFAULT 0.00,
  `isv_general` decimal(12,2) NOT NULL DEFAULT 0.00,
  `isv_especial` decimal(12,2) NOT NULL DEFAULT 0.00,
  `uid` varchar(36) DEFAULT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `ux_devoluciones_uid` (`uid`),
  KEY `ix_devoluciones_venta` (`venta_id`),
  KEY `ix_devoluciones_turno` (`turno_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `devoluciones` WRITE;
/*!40000 ALTER TABLE `devoluciones` DISABLE KEYS */;
/*!40000 ALTER TABLE `devoluciones` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `fiscal_autorizaciones`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `fiscal_autorizaciones` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `tipo_documento` char(2) NOT NULL DEFAULT '01',
  `cai` varchar(40) NOT NULL,
  `establecimiento` char(3) NOT NULL,
  `punto_emision` char(3) NOT NULL,
  `rango_desde` int(11) NOT NULL,
  `rango_hasta` int(11) NOT NULL,
  `siguiente` int(11) NOT NULL,
  `fecha_limite` date NOT NULL,
  `activa` tinyint(1) NOT NULL DEFAULT 1,
  `creada` datetime NOT NULL DEFAULT current_timestamp(),
  `usuario` varchar(80) NOT NULL DEFAULT '',
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_fiscal_aut` (`cai`,`tipo_documento`,`establecimiento`,`punto_emision`,`rango_desde`),
  KEY `ix_fiscal_aut_punto` (`tipo_documento`,`establecimiento`,`punto_emision`,`activa`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `fiscal_autorizaciones` WRITE;
/*!40000 ALTER TABLE `fiscal_autorizaciones` DISABLE KEYS */;
/*!40000 ALTER TABLE `fiscal_autorizaciones` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `fiscal_documentos`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `fiscal_documentos` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `venta_id` int(11) NOT NULL,
  `tipo_documento` char(2) NOT NULL DEFAULT '01',
  `autorizacion_id` int(11) NOT NULL,
  `correlativo` int(11) NOT NULL,
  `numero` varchar(19) NOT NULL,
  `cai` varchar(40) NOT NULL,
  `fecha_limite` date NOT NULL,
  `rango_desde` varchar(19) NOT NULL,
  `rango_hasta` varchar(19) NOT NULL,
  `fecha` datetime NOT NULL,
  `emisor_nombre` varchar(150) NOT NULL DEFAULT '',
  `emisor_rtn` varchar(20) NOT NULL DEFAULT '',
  `cliente_nombre` varchar(150) NOT NULL DEFAULT '',
  `cliente_rtn` varchar(20) NOT NULL DEFAULT '',
  `base_general` decimal(12,2) NOT NULL DEFAULT 0.00,
  `base_especial` decimal(12,2) NOT NULL DEFAULT 0.00,
  `base_exenta` decimal(12,2) NOT NULL DEFAULT 0.00,
  `tasa_general` decimal(5,2) NOT NULL DEFAULT 0.00,
  `tasa_especial` decimal(5,2) NOT NULL DEFAULT 0.00,
  `isv_general` decimal(12,2) NOT NULL DEFAULT 0.00,
  `isv_especial` decimal(12,2) NOT NULL DEFAULT 0.00,
  `descuento` decimal(12,2) NOT NULL DEFAULT 0.00,
  `total` decimal(12,2) NOT NULL DEFAULT 0.00,
  `estado` varchar(12) NOT NULL DEFAULT 'Emitida',
  `anulada_por` varchar(80) NOT NULL DEFAULT '',
  `anulada_fecha` datetime DEFAULT NULL,
  `anulada_motivo` varchar(255) NOT NULL DEFAULT '',
  `devolucion_id` int(11) NOT NULL DEFAULT 0,
  `documento_referencia` varchar(30) NOT NULL DEFAULT '',
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_fiscal_correlativo` (`autorizacion_id`,`correlativo`),
  UNIQUE KEY `uq_fiscal_documento` (`venta_id`,`tipo_documento`,`devolucion_id`),
  KEY `ix_fiscal_fecha` (`fecha`),
  CONSTRAINT `fk_fiscal_autorizacion` FOREIGN KEY (`autorizacion_id`) REFERENCES `fiscal_autorizaciones` (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `fiscal_documentos` WRITE;
/*!40000 ALTER TABLE `fiscal_documentos` DISABLE KEYS */;
/*!40000 ALTER TABLE `fiscal_documentos` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `genero`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `genero` (
  `codigo` varchar(20) NOT NULL,
  `nombre` varchar(80) NOT NULL,
  `estacion` varchar(20) NOT NULL DEFAULT '',
  PRIMARY KEY (`codigo`),
  UNIQUE KEY `uq_genero_nombre` (`nombre`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `genero` WRITE;
/*!40000 ALTER TABLE `genero` DISABLE KEYS */;
INSERT INTO `genero` VALUES ('','Accesorios','');
/*!40000 ALTER TABLE `genero` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `listas_precio`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `listas_precio` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `nombre` varchar(60) NOT NULL,
  `porcentaje` decimal(5,2) NOT NULL DEFAULT 0.00,
  PRIMARY KEY (`id`),
  UNIQUE KEY `ux_listas_nombre` (`nombre`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `listas_precio` WRITE;
/*!40000 ALTER TABLE `listas_precio` DISABLE KEYS */;
/*!40000 ALTER TABLE `listas_precio` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `lotes`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `lotes` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `producto_codigo` varchar(30) NOT NULL,
  `lote` varchar(40) NOT NULL DEFAULT '',
  `vence` date DEFAULT NULL,
  `cantidad` decimal(12,3) NOT NULL,
  `inicial` decimal(12,3) NOT NULL,
  `fecha` datetime NOT NULL,
  `referencia` varchar(120) NOT NULL DEFAULT '',
  PRIMARY KEY (`id`),
  KEY `ix_lotes_producto` (`producto_codigo`,`cantidad`),
  KEY `ix_lotes_vence` (`vence`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `lotes` WRITE;
/*!40000 ALTER TABLE `lotes` DISABLE KEYS */;
/*!40000 ALTER TABLE `lotes` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `mesas`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `mesas` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `nombre` varchar(40) NOT NULL,
  `area` varchar(40) NOT NULL DEFAULT '',
  `orden` int(11) NOT NULL DEFAULT 0,
  `activo` tinyint(1) NOT NULL DEFAULT 1,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `mesas` WRITE;
/*!40000 ALTER TABLE `mesas` DISABLE KEYS */;
/*!40000 ALTER TABLE `mesas` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `movimientos_caja`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `movimientos_caja` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `turno_id` int(11) NOT NULL,
  `fecha` datetime NOT NULL,
  `tipo` varchar(10) NOT NULL,
  `monto` decimal(12,2) NOT NULL,
  `concepto` varchar(255) NOT NULL DEFAULT '',
  `usuario` varchar(80) NOT NULL DEFAULT '',
  `autorizado_por` varchar(80) NOT NULL DEFAULT '',
  PRIMARY KEY (`id`),
  KEY `ix_movcaja_turno` (`turno_id`),
  KEY `ix_movcaja_fecha` (`fecha`),
  CONSTRAINT `fk_movcaja_turno` FOREIGN KEY (`turno_id`) REFERENCES `turnos_caja` (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `movimientos_caja` WRITE;
/*!40000 ALTER TABLE `movimientos_caja` DISABLE KEYS */;
/*!40000 ALTER TABLE `movimientos_caja` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `movimientos_inventario`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `movimientos_inventario` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `fecha` datetime NOT NULL,
  `producto_codigo` varchar(30) NOT NULL,
  `tipo` varchar(20) NOT NULL,
  `cantidad` decimal(12,3) NOT NULL,
  `stock_resultante` decimal(12,3) NOT NULL,
  `referencia` varchar(150) NOT NULL DEFAULT '',
  `usuario` varchar(80) NOT NULL DEFAULT '',
  PRIMARY KEY (`id`),
  KEY `ix_movinv_producto` (`producto_codigo`,`fecha`),
  KEY `ix_movinv_fecha` (`fecha`)
) ENGINE=InnoDB AUTO_INCREMENT=6 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `movimientos_inventario` WRITE;
/*!40000 ALTER TABLE `movimientos_inventario` DISABLE KEYS */;
INSERT INTO `movimientos_inventario` VALUES (1,'2026-12-18 04:49:36','P001','Venta',-1.000,49.000,'Ticket 000001','admin'),(2,'2026-12-18 04:49:36','P002','Venta',-2.000,48.000,'Ticket 000002','admin'),(3,'2026-12-18 04:49:36','P003','Venta',-3.000,47.000,'Ticket 000003','admin'),(4,'2026-12-18 04:49:36','P004','Venta',-4.000,46.000,'Ticket 000004','admin'),(5,'2026-12-18 04:49:36','P005','Venta',-5.000,45.000,'Ticket 000005','admin');
/*!40000 ALTER TABLE `movimientos_inventario` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `pagos`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `pagos` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `venta_id` int(11) NOT NULL,
  `metodo` varchar(20) NOT NULL,
  `monto` decimal(12,2) NOT NULL,
  `referencia` varchar(60) NOT NULL DEFAULT '',
  PRIMARY KEY (`id`),
  KEY `ix_pagos_venta_monto` (`venta_id`,`metodo`,`monto`)
) ENGINE=InnoDB AUTO_INCREMENT=6 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `pagos` WRITE;
/*!40000 ALTER TABLE `pagos` DISABLE KEYS */;
INSERT INTO `pagos` VALUES (1,1,'Efectivo',116.15,''),(2,2,'Efectivo',234.60,''),(3,3,'Efectivo',355.35,''),(4,4,'Efectivo',478.40,''),(5,5,'Efectivo',603.75,'');
/*!40000 ALTER TABLE `pagos` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `pagos_proveedor`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `pagos_proveedor` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `proveedor_id` int(11) NOT NULL,
  `fecha` datetime NOT NULL,
  `monto` decimal(12,2) NOT NULL,
  `metodo` varchar(20) NOT NULL DEFAULT '',
  `referencia` varchar(120) NOT NULL DEFAULT '',
  `usuario` varchar(80) NOT NULL DEFAULT '',
  `turno_id` int(11) DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `ix_pagos_proveedor` (`proveedor_id`,`fecha`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `pagos_proveedor` WRITE;
/*!40000 ALTER TABLE `pagos_proveedor` DISABLE KEYS */;
/*!40000 ALTER TABLE `pagos_proveedor` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `pedidos_compra`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `pedidos_compra` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `fecha` datetime NOT NULL,
  `proveedor_id` int(11) NOT NULL,
  `usuario` varchar(80) NOT NULL DEFAULT '',
  `nota` varchar(255) NOT NULL DEFAULT '',
  `estado` varchar(12) NOT NULL DEFAULT 'Pendiente',
  `cerrado_por` varchar(80) DEFAULT NULL,
  `cerrado_fecha` datetime DEFAULT NULL,
  `cerrado_motivo` varchar(255) DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `ix_pedidos_estado` (`estado`,`fecha`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `pedidos_compra` WRITE;
/*!40000 ALTER TABLE `pedidos_compra` DISABLE KEYS */;
/*!40000 ALTER TABLE `pedidos_compra` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `precios_lista`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `precios_lista` (
  `lista_id` int(11) NOT NULL,
  `producto_codigo` varchar(30) NOT NULL,
  `precio` decimal(12,2) NOT NULL,
  PRIMARY KEY (`lista_id`,`producto_codigo`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `precios_lista` WRITE;
/*!40000 ALTER TABLE `precios_lista` DISABLE KEYS */;
/*!40000 ALTER TABLE `precios_lista` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `productos`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `productos` (
  `codigo` varchar(30) NOT NULL,
  `codigo_barras` varchar(64) DEFAULT NULL,
  `descripcion` varchar(255) NOT NULL,
  `nombre` varchar(150) NOT NULL DEFAULT '',
  `genero` varchar(80) NOT NULL DEFAULT '',
  `precio` decimal(12,2) NOT NULL DEFAULT 0.00,
  `stock` decimal(12,3) NOT NULL DEFAULT 0.000,
  `stock_minimo` decimal(12,3) NOT NULL DEFAULT 5.000,
  `costo` decimal(12,2) NOT NULL DEFAULT 0.00,
  `impuesto` varchar(10) NOT NULL DEFAULT 'general',
  `activo` tinyint(1) NOT NULL DEFAULT 1,
  `controla_stock` tinyint(1) NOT NULL DEFAULT 1,
  `precio_mayoreo` decimal(12,2) DEFAULT NULL,
  `mayoreo_desde` int(11) NOT NULL DEFAULT 0,
  `unidad` varchar(10) NOT NULL DEFAULT '',
  `fraccionable` tinyint(1) NOT NULL DEFAULT 0,
  `usa_lotes` tinyint(1) NOT NULL DEFAULT 0,
  `usa_series` tinyint(1) NOT NULL DEFAULT 0,
  `garantia_meses` int(11) NOT NULL DEFAULT 0,
  PRIMARY KEY (`codigo`),
  UNIQUE KEY `uq_productos_barras` (`codigo_barras`),
  KEY `ix_productos_descripcion` (`descripcion`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `productos` WRITE;
/*!40000 ALTER TABLE `productos` DISABLE KEYS */;
INSERT INTO `productos` VALUES ('P001',NULL,'Producto de 1.4.0 número 1','Producto 1','Accesorios',101.00,49.000,5.000,61.00,'general',1,1,NULL,0,'',0,0,0,0),('P002',NULL,'Producto de 1.4.0 número 2','Producto 2','Accesorios',102.00,48.000,5.000,62.00,'general',1,1,NULL,0,'',0,0,0,0),('P003',NULL,'Producto de 1.4.0 número 3','Producto 3','Accesorios',103.00,47.000,5.000,63.00,'general',1,1,NULL,0,'',0,0,0,0),('P004',NULL,'Producto de 1.4.0 número 4','Producto 4','Accesorios',104.00,46.000,5.000,64.00,'general',1,1,NULL,0,'',0,0,0,0),('P005',NULL,'Producto de 1.4.0 número 5','Producto 5','Accesorios',105.00,45.000,5.000,65.00,'general',1,1,NULL,0,'',0,0,0,0),('P006',NULL,'Producto de 1.4.0 número 6','Producto 6','Accesorios',106.00,50.000,5.000,66.00,'general',1,1,NULL,0,'',0,0,0,0),('P007',NULL,'Producto de 1.4.0 número 7','Producto 7','Accesorios',107.00,50.000,5.000,67.00,'general',1,1,NULL,0,'',0,0,0,0),('P008',NULL,'Producto de 1.4.0 número 8','Producto 8','Accesorios',108.00,50.000,5.000,68.00,'general',1,1,NULL,0,'',0,0,0,0),('P009',NULL,'Producto de 1.4.0 número 9','Producto 9','Accesorios',109.00,50.000,5.000,69.00,'general',1,1,NULL,0,'',0,0,0,0),('P010',NULL,'Producto de 1.4.0 número 10','Producto 10','Accesorios',110.00,50.000,5.000,70.00,'general',1,1,NULL,0,'',0,0,0,0),('P011',NULL,'Producto de 1.4.0 número 11','Producto 11','Accesorios',111.00,50.000,5.000,71.00,'general',1,1,NULL,0,'',0,0,0,0),('P012',NULL,'Producto de 1.4.0 número 12','Producto 12','Accesorios',112.00,50.000,5.000,72.00,'general',1,1,NULL,0,'',0,0,0,0);
/*!40000 ALTER TABLE `productos` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `proveedores`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `proveedores` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `nombre` varchar(150) NOT NULL,
  `rtn` varchar(30) NOT NULL DEFAULT '',
  `telefono` varchar(30) NOT NULL DEFAULT '',
  `contacto` varchar(120) NOT NULL DEFAULT '',
  `activo` tinyint(1) NOT NULL DEFAULT 1,
  PRIMARY KEY (`id`),
  KEY `ix_proveedores_nombre` (`nombre`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `proveedores` WRITE;
/*!40000 ALTER TABLE `proveedores` DISABLE KEYS */;
/*!40000 ALTER TABLE `proveedores` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `roles_permisos`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `roles_permisos` (
  `rol` varchar(20) NOT NULL,
  `permiso` varchar(30) NOT NULL,
  PRIMARY KEY (`rol`,`permiso`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `roles_permisos` WRITE;
/*!40000 ALTER TABLE `roles_permisos` DISABLE KEYS */;
INSERT INTO `roles_permisos` VALUES ('Contador','compras'),('Contador','credito'),('Contador','fiscal'),('Contador','reportes'),('Empleado','vender'),('Inventario','compras'),('Inventario','inventario'),('Inventario','vender'),('Supervisor','anular'),('Supervisor','autorizar'),('Supervisor','credito'),('Supervisor','descontar'),('Supervisor','devolver'),('Supervisor','reportes'),('Supervisor','sacar_efectivo'),('Supervisor','vender'),('Supervisor','ver_esperado');
/*!40000 ALTER TABLE `roles_permisos` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `series`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `series` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `producto_codigo` varchar(30) NOT NULL,
  `serie` varchar(60) NOT NULL,
  `estado` varchar(12) NOT NULL DEFAULT 'Disponible',
  `entrada` datetime NOT NULL,
  `referencia` varchar(120) NOT NULL DEFAULT '',
  `venta_id` int(11) DEFAULT NULL,
  `vendida` datetime DEFAULT NULL,
  `garantia_hasta` date DEFAULT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `ux_series_producto` (`producto_codigo`,`serie`),
  KEY `ix_series_serie` (`serie`),
  KEY `ix_series_venta` (`venta_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `series` WRITE;
/*!40000 ALTER TABLE `series` DISABLE KEYS */;
/*!40000 ALTER TABLE `series` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `turnos_caja`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `turnos_caja` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `abierto` datetime NOT NULL,
  `cerrado` datetime DEFAULT NULL,
  `usuario_apertura` varchar(80) NOT NULL DEFAULT '',
  `usuario_cierre` varchar(80) NOT NULL DEFAULT '',
  `monto_inicial` decimal(12,2) NOT NULL DEFAULT 0.00,
  `efectivo_esperado` decimal(12,2) DEFAULT NULL,
  `efectivo_contado` decimal(12,2) DEFAULT NULL,
  `diferencia` decimal(12,2) DEFAULT NULL,
  `nota` varchar(255) NOT NULL DEFAULT '',
  `caja_id` int(11) NOT NULL DEFAULT 1,
  `fondo_siguiente` decimal(12,2) DEFAULT NULL,
  `conteo` varchar(500) NOT NULL DEFAULT '',
  PRIMARY KEY (`id`),
  KEY `ix_turnos_cerrado` (`cerrado`),
  KEY `ix_turnos_caja` (`caja_id`,`cerrado`)
) ENGINE=InnoDB AUTO_INCREMENT=2 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `turnos_caja` WRITE;
/*!40000 ALTER TABLE `turnos_caja` DISABLE KEYS */;
INSERT INTO `turnos_caja` VALUES (1,'2026-12-18 04:49:36',NULL,'admin','',500.00,NULL,NULL,NULL,'',1,NULL,'');
/*!40000 ALTER TABLE `turnos_caja` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `usuarios`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `usuarios` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `codigo` varchar(20) NOT NULL,
  `nombre` varchar(80) NOT NULL,
  `clave_hash` varchar(255) NOT NULL,
  `tipo` varchar(20) NOT NULL DEFAULT 'Empleado',
  `activo` tinyint(1) NOT NULL DEFAULT 1,
  `cambiar_clave` tinyint(1) NOT NULL DEFAULT 0,
  `intentos_fallidos` int(11) NOT NULL DEFAULT 0,
  `bloqueado_hasta` datetime DEFAULT NULL,
  `creado` datetime NOT NULL DEFAULT current_timestamp(),
  `pin_hash` varchar(200) NOT NULL DEFAULT '',
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_usuarios_codigo` (`codigo`),
  UNIQUE KEY `uq_usuarios_nombre` (`nombre`)
) ENGINE=InnoDB AUTO_INCREMENT=2 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `usuarios` WRITE;
/*!40000 ALTER TABLE `usuarios` DISABLE KEYS */;
INSERT INTO `usuarios` VALUES (1,'UR001','admin','pbkdf2$100000$SVZvFyEELDRI9krXcURPmg==$CehMjvWS+Ll4h6nY600xbI9H7vmeLCzDibxbgH5eb5Q=','Administrador',1,0,0,NULL,'2026-12-18 04:49:35','');
/*!40000 ALTER TABLE `usuarios` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `ventas`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `ventas` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `fecha` datetime NOT NULL,
  `cliente_codigo` varchar(20) DEFAULT NULL,
  `cliente_nombre` varchar(150) NOT NULL DEFAULT '',
  `cliente_ruc` varchar(30) NOT NULL DEFAULT '',
  `cajero` varchar(80) NOT NULL DEFAULT '',
  `subtotal` decimal(12,2) NOT NULL DEFAULT 0.00,
  `descuento` decimal(12,2) NOT NULL DEFAULT 0.00,
  `impuesto` decimal(12,2) NOT NULL DEFAULT 0.00,
  `impuesto_porc` decimal(5,2) NOT NULL DEFAULT 0.00,
  `total` decimal(12,2) NOT NULL DEFAULT 0.00,
  `recibido` decimal(12,2) NOT NULL DEFAULT 0.00,
  `cambio` decimal(12,2) NOT NULL DEFAULT 0.00,
  `metodo_pago` varchar(20) NOT NULL DEFAULT 'Efectivo',
  `estado` varchar(12) NOT NULL DEFAULT 'Completada',
  `turno_id` int(11) DEFAULT NULL,
  `anulada_por` varchar(80) NOT NULL DEFAULT '',
  `anulada_fecha` datetime DEFAULT NULL,
  `anulada_motivo` varchar(255) NOT NULL DEFAULT '',
  `uid` varchar(36) DEFAULT NULL,
  `anulada_turno_id` int(11) DEFAULT NULL,
  `impuesto_especial_porc` decimal(5,2) NOT NULL DEFAULT 0.00,
  `base_general` decimal(12,2) DEFAULT NULL,
  `base_especial` decimal(12,2) DEFAULT NULL,
  `base_exenta` decimal(12,2) DEFAULT NULL,
  `isv_general` decimal(12,2) DEFAULT NULL,
  `isv_especial` decimal(12,2) DEFAULT NULL,
  `huella` char(64) DEFAULT NULL,
  `descuento_porc` decimal(5,2) NOT NULL DEFAULT 0.00,
  `descuento_autorizado_por` varchar(80) NOT NULL DEFAULT '',
  `cliente_documento` varchar(30) NOT NULL DEFAULT '',
  `impresiones` int(11) NOT NULL DEFAULT 0,
  `exento_documento` varchar(60) NOT NULL DEFAULT '',
  `precios_con_isv` tinyint(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (`id`),
  UNIQUE KEY `ux_ventas_uid` (`uid`),
  KEY `ix_ventas_turno` (`turno_id`,`estado`,`metodo_pago`),
  KEY `ix_ventas_cajero` (`cajero`,`id`),
  KEY `ix_ventas_fecha_estado` (`fecha`,`estado`,`total`)
) ENGINE=InnoDB AUTO_INCREMENT=6 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `ventas` WRITE;
/*!40000 ALTER TABLE `ventas` DISABLE KEYS */;
INSERT INTO `ventas` VALUES (1,'2026-12-18 04:49:36','CL900','Cliente de la 1.4.0','08011990000999','admin',101.00,0.00,15.15,15.00,116.15,116.15,0.00,'Efectivo','Completada',1,'',NULL,'',NULL,NULL,15.00,101.00,0.00,0.00,15.15,0.00,'86b2dec96061889ee458a5991b413af304eca581464c63ee2ad56f9bd90c7364',0.00,'','',0,'',0),(2,'2026-12-18 04:49:36','CL900','Cliente de la 1.4.0','08011990000999','admin',204.00,0.00,30.60,15.00,234.60,234.60,0.00,'Efectivo','Completada',1,'',NULL,'',NULL,NULL,15.00,204.00,0.00,0.00,30.60,0.00,'ff93c327402e272601729f68b2553ecbb0a29ab3018bedf89608005780cb616e',0.00,'','',0,'',0),(3,'2026-12-18 04:49:36','CL900','Cliente de la 1.4.0','08011990000999','admin',309.00,0.00,46.35,15.00,355.35,355.35,0.00,'Efectivo','Completada',1,'',NULL,'',NULL,NULL,15.00,309.00,0.00,0.00,46.35,0.00,'c0bcc991761ad93181022417c1618e98adba56f04d91c8ba507a4cd8388628ee',0.00,'','',0,'',0),(4,'2026-12-18 04:49:36','CL900','Cliente de la 1.4.0','08011990000999','admin',416.00,0.00,62.40,15.00,478.40,478.40,0.00,'Efectivo','Completada',1,'',NULL,'',NULL,NULL,15.00,416.00,0.00,0.00,62.40,0.00,'f0e4778424706963b32ea50816c945f1861c6fc6e4291e7cbc8f66bd93f6f1ed',0.00,'','',0,'',0),(5,'2026-12-18 04:49:36','CL900','Cliente de la 1.4.0','08011990000999','admin',525.00,0.00,78.75,15.00,603.75,603.75,0.00,'Efectivo','Completada',1,'',NULL,'',NULL,NULL,15.00,525.00,0.00,0.00,78.75,0.00,'f8e8af5ef85b2d69da7ff0f5b44804e949a6659745f97144c6fcda2ca198e9d5',0.00,'','',0,'',0);
/*!40000 ALTER TABLE `ventas` ENABLE KEYS */;
UNLOCK TABLES;
DROP TABLE IF EXISTS `ventas_espera`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!40101 SET character_set_client = utf8 */;
CREATE TABLE `ventas_espera` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `equipo` varchar(80) NOT NULL DEFAULT '',
  `usuario` varchar(80) NOT NULL DEFAULT '',
  `creado` datetime NOT NULL DEFAULT current_timestamp(),
  `nota` varchar(100) NOT NULL DEFAULT '',
  `cliente_codigo` varchar(20) NOT NULL DEFAULT '',
  `lineas` text NOT NULL,
  `total` decimal(12,2) NOT NULL DEFAULT 0.00,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

LOCK TABLES `ventas_espera` WRITE;
/*!40000 ALTER TABLE `ventas_espera` DISABLE KEYS */;
/*!40000 ALTER TABLE `ventas_espera` ENABLE KEYS */;
UNLOCK TABLES;
/*!40103 SET TIME_ZONE=@OLD_TIME_ZONE */;

/*!40101 SET SQL_MODE=@OLD_SQL_MODE */;
/*!40014 SET FOREIGN_KEY_CHECKS=@OLD_FOREIGN_KEY_CHECKS */;
/*!40014 SET UNIQUE_CHECKS=@OLD_UNIQUE_CHECKS */;
/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
/*!40101 SET CHARACTER_SET_RESULTS=@OLD_CHARACTER_SET_RESULTS */;
/*!40101 SET COLLATION_CONNECTION=@OLD_COLLATION_CONNECTION */;
/*!40111 SET SQL_NOTES=@OLD_SQL_NOTES */;

