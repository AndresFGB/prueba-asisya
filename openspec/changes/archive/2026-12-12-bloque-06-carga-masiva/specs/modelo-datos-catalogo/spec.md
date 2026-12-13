# Spec Delta

## MODIFIED Requirements

### Requirement: Datos del producto (R01I)
La base de datos SHALL tener una tabla de productos con: identificador entero generado y nombre de hasta 40 caracteres, los dos únicos obligatorios (solo ProductName está en negrita en el modelo, S-19); y opcionales categoría, proveedor, cantidad por unidad de hasta 20, precio unitario decimal con dos decimales, unidades en existencia, en pedido y nivel de reorden como enteros cortos, descontinuado booleano y la carga masiva que lo creó.

#### Scenario: Columnas del producto
- **WHEN** se inspecciona el esquema tras aplicar las migraciones
- **THEN** la tabla de productos tiene esas columnas con esos tipos y longitudes, y solo el identificador y el nombre son no nulos

#### Scenario: Nombre obligatorio y acotado
- **WHEN** se inserta un producto sin nombre o con un nombre de 41 caracteres
- **THEN** la base de datos rechaza la fila

#### Scenario: Valores por defecto
- **WHEN** se inserta un producto indicando solo el nombre
- **THEN** la fila se guarda con precio, existencias, pedido y reorden en 0, y descontinuado en falso

#### Scenario: Nulo explícito
- **WHEN** se inserta un producto con nulo explícito en precio, existencias, pedido, reorden o descontinuado
- **THEN** la fila se guarda con esos campos vacíos

#### Scenario: Carga inexistente
- **WHEN** se inserta un producto con un identificador de carga que no existe
- **THEN** la base de datos rechaza la fila por la llave foránea

### Requirement: Índices del modelo (S-16)
El esquema SHALL tener un índice sobre el nombre del producto, uno sobre su categoría, uno sobre su proveedor, uno sobre su precio unitario, uno sobre su carga masiva, el índice único del nombre de la categoría, y en proveedores uno sobre el nombre de la empresa y otro sobre el código postal. Donde el modelo repite índices sobre una columna se crea uno solo.

#### Scenario: Índices presentes
- **WHEN** se consultan los índices B-tree de las tres tablas tras aplicar las migraciones
- **THEN** existe exactamente un índice por cada columna listada y ninguno duplicado; el índice de trigramas del nombre es de otro tipo y no cuenta como repetido

## ADDED Requirements

### Requirement: Datos de la carga masiva (R09I)
La base de datos SHALL tener una tabla de cargas con: identificador generado, usuario que la solicitó (llave foránea a usuarios), fecha de solicitud, origen, cantidad solicitada, tamaño de lote, lotes totales y confirmados, insertados, estado, réplica que la procesa y fechas de inicio y fin. Los atributos marcados como fase 2 en ED-05 no se crean.

#### Scenario: Columnas de la carga
- **WHEN** se inspecciona el esquema tras aplicar las migraciones
- **THEN** la tabla de cargas tiene esas columnas; la réplica y las fechas de inicio y fin admiten nulo y las demás no

#### Scenario: Estado fuera de la lista
- **WHEN** se inserta una carga con un estado distinto de Pendiente, EnProceso, Completada o Fallida
- **THEN** la base de datos rechaza la fila por una restricción de verificación

#### Scenario: Usuario inexistente
- **WHEN** se inserta una carga con un usuario que no existe
- **THEN** la base de datos rechaza la fila por la llave foránea
