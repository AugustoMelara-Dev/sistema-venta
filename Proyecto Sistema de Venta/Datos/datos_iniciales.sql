-- Datos de demostración: una tienda de computadoras ficticia.
-- Solo se cargan si en "Primer uso" se marca "Cargar productos y clientes de ejemplo".
-- No crea usuarios: el primer administrador lo elige quien instala.
-- Los códigos de barras usan el prefijo 20, reservado para uso interno de cada tienda.

INSERT IGNORE INTO genero (codigo, nombre) VALUES
  ('GN001', 'Laptops'),
  ('GN002', 'Monitores'),
  ('GN003', 'Accesorios'),
  ('GN004', 'Almacenamiento'),
  ('GN005', 'Gaming');

INSERT IGNORE INTO productos (codigo, codigo_barras, descripcion, nombre, genero, precio, costo, stock, stock_minimo) VALUES
  ('LP001', '2000000000011', 'Laptop HP Pavilion 15.6" Ryzen 5 / 16 GB / 512 GB SSD', 'HP Pavilion 15', 'Laptops', 15999.00, 12800.00, 8, 3),
  ('LP002', '2000000000028', 'Laptop Dell Inspiron 14" Core i5 / 8 GB / 512 GB SSD', 'Dell Inspiron 14', 'Laptops', 13499.00, 10900.00, 2, 3),
  ('LP003', '2000000000035', 'Laptop Asus VivoBook 15.6" Core i3 / 8 GB / 256 GB SSD', 'Asus VivoBook 15', 'Laptops', 10999.00, 8700.00, 12, 3),
  ('LP004', '2000000000042', 'Laptop Lenovo IdeaPad Slim 3 15.6" Ryzen 7 / 16 GB', 'Lenovo IdeaPad Slim 3', 'Laptops', 17499.00, 14100.00, 0, 2),
  ('GM001', '2000000000059', 'Laptop gamer Dell G15 RTX 4050 / 16 GB / 1 TB SSD', 'Dell G15', 'Gaming', 27999.00, 23200.00, 4, 2),
  ('GM002', '2000000000066', 'Laptop gamer HP Victus 15.6" RTX 3050 / 16 GB', 'HP Victus 15', 'Gaming', 22499.00, 18600.00, 6, 2),
  ('GM003', '2000000000073', 'Control inalámbrico Xbox (negro)', 'Control Xbox', 'Gaming', 1599.00, 1150.00, 15, 5),
  ('GM004', '2000000000080', 'Audífonos gamer HyperX Cloud Stinger 2', 'HyperX Cloud Stinger 2', 'Gaming', 1299.00, 900.00, 3, 5),
  ('MN001', '2000000000097', 'Monitor Samsung 24" Full HD 75 Hz', 'Samsung 24"', 'Monitores', 3299.00, 2550.00, 9, 3),
  ('MN002', '2000000000103', 'Monitor LG UltraGear 27" QHD 144 Hz', 'LG UltraGear 27"', 'Monitores', 7499.00, 5900.00, 5, 2),
  ('AC001', '2000000000110', 'Mouse inalámbrico Logitech M185', 'Logitech M185', 'Accesorios', 349.00, 210.00, 40, 10),
  ('AC002', '2000000000127', 'Teclado mecánico Redragon Kumara K552', 'Redragon Kumara', 'Accesorios', 899.00, 610.00, 18, 5),
  ('AC003', '2000000000134', 'Mochila para laptop 15.6" impermeable', 'Mochila 15.6"', 'Accesorios', 699.00, 420.00, 22, 5),
  ('AC004', '2000000000141', 'Cable HDMI 2.0 de 2 metros', 'Cable HDMI 2 m', 'Accesorios', 149.00, 70.00, 60, 15),
  ('AL001', '2000000000158', 'Memoria USB Kingston 64 GB USB 3.2', 'USB Kingston 64 GB', 'Almacenamiento', 229.00, 140.00, 35, 10),
  ('AL002', '2000000000165', 'SSD Kingston NV2 1 TB NVMe', 'SSD Kingston NV2 1 TB', 'Almacenamiento', 1899.00, 1450.00, 7, 4),
  ('AL003', '2000000000172', 'Disco externo Seagate 2 TB USB 3.0', 'Seagate 2 TB', 'Almacenamiento', 2199.00, 1700.00, 0, 3);

INSERT IGNORE INTO clientes (codigo, nombre, direccion, ruc, dni, celular, mail, fecha_registro, fecha) VALUES
  ('CL001', 'Consumidor final', '', '', '', '', '', CURDATE(), CURDATE()),
  ('CL002', 'Cliente de Ejemplo Uno', 'Barrio Centro', '08011990000011', '0801199000001', '00000001', 'cliente1@ejemplo.com', CURDATE(), CURDATE()),
  ('CL003', 'Cliente de Ejemplo Dos', 'Colonia Las Flores', '08011985000022', '0801198500002', '00000002', 'cliente2@ejemplo.com', CURDATE(), CURDATE()),
  ('CL004', 'Empresa de Ejemplo S. de R.L.', 'Boulevard Principal', '08019010000033', '', '00000003', 'compras@ejemplo.com', CURDATE(), CURDATE());
