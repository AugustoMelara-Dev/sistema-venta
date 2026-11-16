-- Datos iniciales: son los que estaban en la base de Access original.
-- Solo se cargan la primera vez (cuando la tabla de usuarios está vacía).
-- Los usuarios se crean desde el programa porque la clave se guarda cifrada.

INSERT IGNORE INTO genero (codigo, nombre) VALUES
  ('GN001', 'Gaming'),
  ('GN002', 'Laptop'),
  ('GN003', 'TRABAJO'),
  ('GN004', 'MARIO'),
  ('GN005', 'XBOX');

INSERT IGNORE INTO productos (codigo, codigo_barras, descripcion, nombre, genero, precio, stock) VALUES
  ('LP001', NULL, 'Laptop hp Pavilion 15.6"', 'HP Pavilion 15.6"', 'Gaming', 800, 0),
  ('LP002', NULL, 'Laptop dell Inspiron 14"', 'Dell Inspiron 14"', 'Gaming', 750, 0),
  ('LP003', NULL, 'Laptop Asus VivoBook 15.6"', 'Asus VivoBook 15.6"', 'Laptop', 700, 60),
  ('LP004', NULL, 'Laptop Dell G15 16"', 'Dell G15 16"', 'Gaming', 1400, 10),
  ('LP005', NULL, 'Laptop hp Victus 15.6"', 'Victus 15.6"', 'Laptop', 1400, 40),
  ('LP006', NULL, 'Laptop dell', 'Dell inspiro', 'Laptop', 750, 15),
  ('LP007', NULL, 'LAPTOP HP', 'HP', 'Laptop', 800, 5),
  ('LP008', NULL, 'LAPTOP HP', 'HP PAVILON', 'Laptop', 800, 34),
  ('LP009', NULL, 'LAPTOP PAVILON', 'HP PAVILON', 'Laptop', 800, 34),
  ('LP010', NULL, 'LAPTOP PAVILON', 'HP PAVILON', 'Laptop', 800, 32);

INSERT IGNORE INTO clientes (codigo, nombre, direccion, ruc, dni, celular, mail, fecha_registro, fecha) VALUES
  ('CL001', 'Cliente de Ejemplo Uno', 'Barrio Centro', '00000001', '0000000000001', '00000001', 'cliente1@ejemplo.com', '2024-04-30', '2024-04-30'),
  ('CL002', 'Cliente de Ejemplo Dos', 'Colonia Las Flores', '00000002', '0000000000002', '00000002', 'cliente2@ejemplo.com', '2024-04-30', '2024-04-30'),
  ('CL003', 'Cliente de Ejemplo Tres', 'Barrio El Centro', '00000003', '0000000000003', '00000003', 'cliente3@ejemplo.com', '2024-05-20', '2024-05-20');
