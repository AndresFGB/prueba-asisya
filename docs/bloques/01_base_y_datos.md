# Bloque 01 — Base del sistema y modelo de datos

> Se usa junto con `00_CONTEXTO.md`. **Implementa solo los requisitos de este bloque.** Prerrequisito: Ninguno.

## Valor que entrega

La solución compila con su arquitectura limpia y la base de datos tiene el modelo del enunciado.

## Requisitos del bloque

R13NF, R18NF, R33NF, R35NF, R01I, R02I, R03I, R11I, R17I

## Decisiones ya tomadas

- Crea la solución `Catalog` con los seis proyectos y las referencias de la tabla de arquitectura de `00_CONTEXTO.md`.
- Entidades `Product`, `Category` y `Supplier` en Domain, sin atributos de EF Core; su configuración va con Fluent API en Infrastructure.
- La nulabilidad sigue al modelo (S-19): en la base de datos solo es obligatorio lo que está en negrita. `CategoryId` y `SupplierId` son columnas opcionales.
- Índices (S-16): `ProductName` (I3, más uno de trigramas para la búsqueda parcial, que puede esperar al bloque 05), `CategoryId` (I1 e I2: uno solo), `SupplierId` (I4 e I5: uno solo), `UnitPrice` (agregado para filtrar y ordenar por precio), `CategoryName` único (U1), y en Suppliers `CompanyName` (I1) y `PostalCode` (I2).
- La columna `BulkLoadId` de Product se agrega en el bloque 06, junto con la tabla de cargas.
- Migración inicial con EF Core, guardada en el repositorio. En desarrollo se aplica a mano; aplicarla sola al arrancar es del bloque 09.
- PostgreSQL de desarrollo en Docker (servicio `db` con volumen y puerto publicado solo en `127.0.0.1`). El compose completo es del bloque 09.
- Los valores de la tabla de configuración se leen con el patrón Options (R35NF), aunque los usen bloques posteriores.

## Modelo de datos

### ED-01 — Producto

Artículo del catálogo que se expone a clientes y procesos internos. Existe para poder consultarlo, listarlo, filtrarlo y gestionarlo.

| Atributo | Tipo | Descripción |
|---|---|---|
| ProductId | int | Identificador único, generado por la base de datos. |
| ProductName | string | Nombre del producto; obligatorio, hasta 40 caracteres (índice I3 del modelo). |
| CategoryId | int? | Categoría a la que pertenece; opcional en la base de datos, como en el modelo, y obligatoria en la API (S-15). |
| QuantityPerUnit | string? | Presentación del producto; opcional, hasta 20 caracteres. |
| UnitPrice | decimal? | Precio unitario con dos decimales; opcional, como en el modelo, con 0 por defecto; mayor o igual a 0 cuando tiene valor. |
| UnitsInStock | short? | Unidades disponibles; opcional, como en el modelo, con 0 por defecto; mayor o igual a 0 cuando tiene valor. |
| UnitsOnOrder | short? | Unidades solicitadas al proveedor; opcional, como en el modelo, con 0 por defecto; mayor o igual a 0 cuando tiene valor. |
| ReorderLevel | short? | Existencia mínima para reordenar; opcional, como en el modelo, con 0 por defecto; mayor o igual a 0 cuando tiene valor. |
| Discontinued | bool? | Indica si el producto ya no se vende; opcional, como en el modelo, con falso por defecto. |
| SupplierId | int? | Proveedor del producto; opcional, como en el modelo. En la entrega 1 la columna existe y queda vacía; la API la asigna en la fase 2. |

### ED-02 — Categoría

Agrupación de productos. Existe para clasificar el catálogo y mostrar la imagen de la categoría en el detalle del producto.

| Atributo | Tipo | Descripción |
|---|---|---|
| CategoryId | int | Identificador único, generado por la base de datos. |
| CategoryName | string | Nombre único de la categoría; obligatorio, hasta 15 caracteres (restricción U1 del modelo). |
| Description | string? | Descripción de la categoría; opcional, sin límite de longitud. |
| Picture | string? | Dirección URL de la imagen de la categoría; opcional, hasta 500 caracteres (S-04). |

### ED-07 — Proveedor

Empresa que surte productos a la tienda. Existe para saber quién provee cada producto. La entrega 1 crea la tabla; su gestión es de la fase 2.

| Atributo | Tipo | Descripción |
|---|---|---|
| SupplierId | int | Identificador único, generado por la base de datos. |
| CompanyName | string | Nombre de la empresa; obligatorio, hasta 40 caracteres (índice I1 del modelo). |
| ContactName | string? | Nombre del contacto; hasta 30 caracteres. |
| ContactTitle | string? | Cargo del contacto; hasta 30 caracteres. |
| Address | string? | Dirección; hasta 60 caracteres. |
| City | string? | Ciudad; hasta 15 caracteres. |
| Region | string? | Región o departamento; hasta 15 caracteres. |
| PostalCode | string? | Código postal; hasta 10 caracteres (índice I2 del modelo). |
| Country | string? | País; hasta 15 caracteres. |
| Phone | string? | Teléfono; hasta 24 caracteres. |
| Fax | string? | Fax; hasta 24 caracteres. |
| HomePage | string? | Página web. |

## Requisitos

### R13NF — Arquitectura limpia

- **Tipo:** No funcional · **Prioridad:** Alta
- **Descripción:** Las dependencias entre proyectos deben apuntar hacia el dominio: Dominio no depende de ningún otro proyecto y Aplicación depende solo de Dominio.
- **Razón:** La prueba exige arquitectura limpia (§1). ISO/IEC 25010: Mantenibilidad (modularidad).
- **Criterio de aceptación:** La revisión de las referencias de proyecto, o una prueba de arquitectura automatizada, no encuentra dependencias hacia afuera.

### R18NF — Tecnologías obligatorias

- **Tipo:** No funcional · **Prioridad:** Alta
- **Descripción:** El back debe desarrollarse en C# sobre .NET 7 o superior con base de datos relacional (PostgreSQL), y el front como SPA en React.
- **Razón:** La prueba exige .NET 7 o superior (§1), MySQL o PostgreSQL (§2) y React (frontend).
- **Criterio de aceptación:** Los archivos de proyecto declaran un `TargetFramework` net7.0 o superior, la cadena de conexión apunta a PostgreSQL y el front es una aplicación React.

### R33NF — Ejecución completamente local

- **Tipo:** No funcional · **Prioridad:** Alta
- **Descripción:** La solución debe ejecutarse completamente en un equipo local, sin servicios de nube; solo se usa GitHub para el repositorio y el pipeline que exige el enunciado.
- **Razón:** Restricción del entorno del autor (supuesto S-14). La nube solo se describe en el README.
- **Criterio de aceptación:** Con las imágenes ya descargadas y sin conexión a internet, `docker compose up` levanta el sistema y todas sus funciones operan.

### R35NF — Parámetros configurables

- **Tipo:** No funcional · **Prioridad:** Media
- **Descripción:** Los valores supuestos deben leerse de la configuración: tamaño de lote, cantidad máxima por carga, tope de errores, tamaño máximo de página, expiración del token, duración de la caché y límite de tasa.
- **Razón:** Si un supuesto resulta falso (S-09), se cambia una variable de entorno en lugar del código.
- **Criterio de aceptación:** Cambiar el tamaño máximo de página por variable de entorno y reiniciar cambia el límite sin recompilar.

### R01I — Datos del producto

- **Tipo:** Información · **Prioridad:** Alta
- **Descripción:** El sistema debe almacenar de cada producto: identificador, nombre, categoría, cantidad por unidad, precio unitario, unidades en existencia, unidades en pedido, nivel de reorden, indicador de descontinuado, proveedor (opcional) y la carga masiva que lo creó (opcional) (atributos y tipos en la Tabla ED-01).
- **Razón:** Modelo de datos del enunciado (tabla Products de Northwind) con todos sus atributos. SupplierID es una llave foránea opcional (no está en negrita en el modelo); la entrega 1 crea la columna y la deja vacía (S-03). ProductName y CategoryID están indexados en el modelo (I3, I1, I2) (supuesto S-16).
- **Criterio de aceptación:** El esquema de la base de datos contiene las columnas y restricciones del elemento ED-01: nombre obligatorio de hasta 40 caracteres; precio, existencias, pedido, reorden y descontinuado opcionales, como en el modelo, con 0 o falso por defecto, y los valores numéricos mayores o iguales a 0 cuando existen.

### R02I — Datos de la categoría

- **Tipo:** Información · **Prioridad:** Alta
- **Descripción:** El sistema debe almacenar de cada categoría: identificador, nombre único, descripción opcional e imagen como dirección URL (atributos y tipos en la Tabla ED-02).
- **Razón:** Modelo de datos del enunciado (tabla Categories de Northwind), donde CategoryName tiene restricción única (U1); la imagen se guarda como URL para no almacenar binarios (S-04, S-16).
- **Criterio de aceptación:** El esquema contiene las columnas y restricciones del elemento ED-02: nombre único de hasta 15 caracteres, descripción sin límite de longitud y URL de hasta 500.

### R03I — Relación entre producto y categoría

- **Tipo:** Información · **Prioridad:** Alta
- **Descripción:** Cada producto debe referenciar una categoría existente: la base de datos rechaza una categoría inexistente (llave foránea) y la API rechaza un producto sin categoría o con una categoría inexistente.
- **Razón:** Integridad referencial del modelo del enunciado (Products.CategoryID hacia Categories.CategoryID). El modelo permite CategoryID nulo y la columna lo conserva; la obligatoriedad es una regla de la API (S-15, S-19).
- **Criterio de aceptación:** Insertar en la base de datos un producto con una categoría inexistente es rechazado por la llave foránea; crear por la API un producto sin categoría o con una categoría inexistente responde 400.

### R11I — Datos del proveedor

- **Tipo:** Información · **Prioridad:** Media
- **Descripción:** El sistema debe almacenar de cada proveedor: identificador, nombre de la empresa, contacto, cargo del contacto, dirección, ciudad, región, código postal, país, teléfono, fax y página web (atributos en ED-07).
- **Razón:** Tabla Suppliers del modelo del enunciado, con todas sus columnas (S-19), a la que apunta Products.SupplierID. En la entrega 1 se crea la tabla sin endpoints ni pantallas (S-03).
- **Criterio de aceptación:** El esquema contiene las columnas del elemento ED-07, con el nombre de la empresa obligatorio.

### R17I — Relación entre producto y proveedor

- **Tipo:** Información · **Prioridad:** Media
- **Descripción:** Cada producto puede referenciar un proveedor existente; la referencia es opcional y la base de datos garantiza la integridad referencial.
- **Razón:** Products.SupplierID del modelo, que no está en negrita: es opcional.
- **Criterio de aceptación:** Insertar en la base de datos un producto con un proveedor inexistente es rechazado por la llave foránea; un producto sin proveedor se guarda con el campo vacío.

## Supuestos que aplican

- **S-03:** Del modelo del enunciado, la entrega 1 implementa Products y Categories completas, incluida la columna SupplierID y la tabla Suppliers a la que apunta; los endpoints de proveedores y el resto de tablas (ventas) son de la fase 2.
- **S-04:** Las imágenes (Categories.Picture y Employees.Photo) se guardan como dirección URL. En la entrega 1, las imágenes de las categorías son archivos estáticos con licencia libre, incluidos en el repositorio y servidos por Nginx (por ejemplo, /img/categorias/servidores.webp).
- **S-09:** Valores iniciales: lote de 5.000; máximo de 100.000 por carga; tope de 1.000 errores; página máxima de 100; token de 60 min; caché de 30 s.
- **S-14:** Todo se ejecuta en un equipo local; solo GitHub está fuera de él.
- **S-15:** CategoryID es obligatorio en la API al crear o editar un producto; en la base de datos la columna es opcional, como en el modelo.
- **S-16:** Los índices y restricciones salen del modelo del enunciado: ProductName (I3) y CategoryID indexados, CategoryName único (U1) y campos en negrita obligatorios. Donde el modelo repite índices sobre la misma columna (I1 e I2 en CategoryID; I4 e I5 en SupplierID), se crea uno solo.
- **S-19:** El esquema conserva todas las tablas y columnas del modelo del enunciado, y su nulabilidad: solo lo que está en negrita es obligatorio en la base de datos (en Products, solo ProductName; las demás columnas son opcionales, con 0 o falso por defecto). Las reglas más estrictas se aplican en la API y se documentan como supuestos (S-15, S-23). Solo se agregan columnas que una función exige (S-24, auditoría y cargas). Los tipos y longitudes, que el modelo no define, toman como referencia el Northwind original con su equivalente en PostgreSQL y .NET (money como decimal con dos decimales, smallint como short), salvo CustomerID (S-22) y las imágenes, que se guardan como URL (S-04).

## Terminado cuando

1. Se cumple el criterio de aceptación de cada requisito de este bloque.
2. El código nuevo tiene sus pruebas unitarias, con dobles de prueba en lugar de dependencias externas.
3. Se cumple la definición de terminado de `00_CONTEXTO.md`.
