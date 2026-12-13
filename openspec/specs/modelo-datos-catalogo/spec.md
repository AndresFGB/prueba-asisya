# modelo-datos-catalogo Specification

## Purpose

Define el esquema persistente del catálogo (productos, categorías y proveedores) conforme al modelo Northwind del enunciado: columnas, nulabilidad, restricciones, llaves e índices.

## Requirements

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

### Requirement: Cantidades y precio no negativos (R01I)
La base de datos SHALL rechazar un producto cuyo precio unitario, unidades en existencia, unidades en pedido o nivel de reorden tenga valor y sea menor que 0; un valor vacío no viola la restricción.

#### Scenario: Precio negativo
- **WHEN** se inserta un producto con precio unitario -0.01
- **THEN** la base de datos rechaza la fila por una restricción de verificación

#### Scenario: Existencia negativa
- **WHEN** se inserta un producto con unidades en existencia, en pedido o nivel de reorden en -1
- **THEN** la base de datos rechaza la fila

#### Scenario: Valores en cero
- **WHEN** se inserta un producto con precio y cantidades en 0
- **THEN** la fila se guarda

### Requirement: Datos de la categoría (R02I)
La base de datos SHALL tener una tabla de categorías con: identificador entero generado, nombre obligatorio y único de hasta 15 caracteres, descripción opcional sin límite de longitud y dirección URL de imagen opcional de hasta 500 caracteres.

#### Scenario: Columnas de la categoría
- **WHEN** se inspecciona el esquema tras aplicar la migración inicial
- **THEN** la tabla de categorías tiene esas columnas con esos tipos, longitudes y nulabilidad

#### Scenario: Nombre duplicado
- **GIVEN** una categoría llamada SERVIDORES
- **WHEN** se inserta otra categoría llamada SERVIDORES
- **THEN** la base de datos rechaza la fila por la restricción única

### Requirement: Relación producto-categoría en la base de datos (R03I)
La categoría de un producto SHALL ser una llave foránea a la tabla de categorías. La columna SHALL admitir nulo, como en el modelo; la obligatoriedad en la API se especifica en el bloque 04.

#### Scenario: Categoría inexistente
- **WHEN** se inserta un producto con un identificador de categoría que no existe
- **THEN** la base de datos rechaza la fila por la llave foránea

#### Scenario: Categoría existente
- **GIVEN** una categoría existente
- **WHEN** se inserta un producto que la referencia
- **THEN** la fila se guarda

### Requirement: Datos del proveedor (R11I)
La base de datos SHALL tener una tabla de proveedores con: identificador entero generado, nombre de la empresa obligatorio de hasta 40 caracteres, y opcionales contacto (30), cargo (30), dirección (60), ciudad (15), región (15), código postal (10), país (15), teléfono (24), fax (24) y página web sin límite.

#### Scenario: Columnas del proveedor
- **WHEN** se inspecciona el esquema tras aplicar la migración inicial
- **THEN** la tabla de proveedores tiene esas columnas, con solo el identificador y el nombre de la empresa obligatorios

#### Scenario: Proveedor sin nombre
- **WHEN** se inserta un proveedor sin nombre de empresa
- **THEN** la base de datos rechaza la fila

### Requirement: Relación producto-proveedor (R17I)
El proveedor de un producto SHALL ser una llave foránea opcional a la tabla de proveedores.

#### Scenario: Proveedor inexistente
- **WHEN** se inserta un producto con un identificador de proveedor que no existe
- **THEN** la base de datos rechaza la fila por la llave foránea

#### Scenario: Producto sin proveedor
- **WHEN** se inserta un producto sin proveedor
- **THEN** la fila se guarda con el campo de proveedor vacío

### Requirement: Índices del modelo (S-16)
El esquema SHALL tener un índice sobre el nombre del producto, uno sobre su categoría, uno sobre su proveedor, uno sobre su precio unitario, uno sobre su carga masiva, el índice único del nombre de la categoría, y en proveedores uno sobre el nombre de la empresa y otro sobre el código postal. Donde el modelo repite índices sobre una columna se crea uno solo.

#### Scenario: Índices presentes
- **WHEN** se consultan los índices B-tree de las tres tablas tras aplicar las migraciones
- **THEN** existe exactamente un índice por cada columna listada y ninguno duplicado; el índice de trigramas del nombre es de otro tipo y no cuenta como repetido

### Requirement: Esquema versionado
El esquema SHALL crearse a partir de las migraciones guardadas en el repositorio y aplicables a una base PostgreSQL vacía.

#### Scenario: Base vacía
- **GIVEN** una base de datos PostgreSQL vacía
- **WHEN** se aplican las migraciones del repositorio
- **THEN** se crean las tres tablas del catálogo y la de usuarios, con sus restricciones e índices sin errores

### Requirement: Índice de trigramas del nombre del producto (R10F, R39NF, AD-03)
El esquema SHALL tener la extensión de trigramas de PostgreSQL y un índice de trigramas sobre el nombre del producto, para la búsqueda parcial sin distinguir mayúsculas.

#### Scenario: Índice presente
- **WHEN** se consultan los índices de la tabla de productos tras aplicar las migraciones
- **THEN** existe un índice GIN con la clase de operadores de trigramas sobre el nombre del producto, y la extensión de trigramas está instalada

#### Scenario: La búsqueda usa el índice
- **GIVEN** suficientes productos para que el planificador prefiera un índice
- **WHEN** se examina el plan de la consulta de búsqueda parcial por nombre
- **THEN** el plan usa el índice de trigramas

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

### Requirement: Datos del cliente (R12I)
La base de datos SHALL tener una tabla de clientes con todas las columnas de ED-08, identificador generado, solo el nombre de la empresa obligatorio e índices sobre ciudad, nombre de la empresa, código postal y región.

#### Scenario: Columnas del cliente
- **WHEN** se inspecciona el esquema tras las migraciones
- **THEN** la tabla tiene las columnas, longitudes, nulabilidad e índices indicados

### Requirement: Datos del empleado y su jerarquía (R13I)
La base de datos SHALL tener una tabla de empleados con todas las columnas de ED-09, apellidos y nombres obligatorios, el jefe como llave foránea opcional a la misma tabla e índices sobre apellidos y código postal, y SHALL sembrar un jefe y al menos tres vendedores.

#### Scenario: Primer arranque
- **WHEN** se aplican las migraciones a una base vacía
- **THEN** existen el jefe y los vendedores, y cada vendedor referencia al jefe

### Requirement: Datos de la transportadora (R14I)
La base de datos SHALL tener una tabla de transportadoras con identificador, nombre obligatorio y teléfono, y SHALL sembrar al menos tres con nombres ficticios.

#### Scenario: Primer arranque
- **WHEN** se aplican las migraciones a una base vacía
- **THEN** existen al menos tres transportadoras

### Requirement: Datos de la orden y su detalle (R15I, R16I, S-24)
La base de datos SHALL tener la tabla de órdenes con las columnas de ED-11 y la de detalle con las de ED-12 y llave compuesta (orden, producto). El estado SHALL ser Pendiente, Despachada o Cancelada, la cantidad mayor que 0 y el descuento entre 0 y 1.

#### Scenario: Valores fuera de rango
- **WHEN** se inserta un estado desconocido, una cantidad 0 o un descuento mayor que 1
- **THEN** la base de datos rechaza la fila

### Requirement: Destino, fallidos y errores de la carga (R10I, R71F)
La carga SHALL guardar su destino (`Productos` u `Ordenes`) y su conteo de fallidos. Cada error SHALL guardar carga, posición, lote, campo opcional, código y mensaje, y referenciar una carga existente.

#### Scenario: Error sin carga
- **WHEN** se intenta guardar un error de una carga que no existe
- **THEN** la base de datos rechaza la fila

#### Scenario: Cargas anteriores
- **WHEN** se aplica la migración sobre cargas existentes
- **THEN** quedan con destino `Productos` y cero fallidos

### Requirement: Datos del evento de auditoría (R07I)
La base SHALL guardar los atributos de ED-04, la fecha en UTC y los valores anteriores y nuevos como JSON.

#### Scenario: Esquema
- **WHEN** se inspecciona la base
- **THEN** existen las columnas de ED-04 con los valores en JSON

### Requirement: Autoría del producto (R08I)
Cada producto SHALL guardar creador y fecha, último modificador y fecha, posición en su carga y versión. La posición MUST ser única dentro de la carga.

#### Scenario: Carga
- **WHEN** termina una carga
- **THEN** todos sus productos tienen creador, fecha y una posición única
