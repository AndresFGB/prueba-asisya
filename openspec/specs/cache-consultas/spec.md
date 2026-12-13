# cache-consultas Specification

## Purpose

Reduce las consultas a la base de datos sirviendo desde memoria las lecturas frecuentes (categorías y detalle de producto), con una expiración corta y sin mostrar datos viejos en la réplica que escribe.

## Requirements

### Requirement: Detalle de producto en caché (R36NF, AD-08)
El sistema SHALL servir `GET /products/{id}` desde una caché en memoria de la réplica durante la duración configurada (30 s por defecto). Un producto inexistente MUST NOT guardarse en la caché.

#### Scenario: Segunda consulta sin ir a la base
- **GIVEN** un producto consultado una vez por su identificador
- **WHEN** se consulta de nuevo antes de que expire la caché
- **THEN** la respuesta se sirve sin consultar la base de datos y queda constancia en los registros

#### Scenario: Expiración
- **GIVEN** un producto en caché y la duración configurada
- **WHEN** pasa ese tiempo y se consulta de nuevo
- **THEN** la respuesta se lee de la base de datos

#### Scenario: Inexistente que se crea después
- **GIVEN** una consulta a un identificador inexistente que respondió 404
- **WHEN** se inserta en la base un producto con ese identificador y se consulta de nuevo antes de la expiración
- **THEN** responde 200 con el producto

### Requirement: Listado de categorías en caché (R36NF, AD-08)
El sistema SHALL servir `GET /categories` desde una caché en memoria de la réplica durante la duración configurada.

#### Scenario: Segunda consulta sin ir a la base
- **GIVEN** el listado de categorías consultado una vez
- **WHEN** se consulta de nuevo antes de que expire la caché
- **THEN** la respuesta se sirve sin consultar la base de datos

### Requirement: Invalidación en la réplica que escribe (R36NF)
Una escritura SHALL quitar de la caché de su réplica los datos que cambia: actualizar o eliminar un producto quita su detalle, y crear una categoría quita el listado de categorías. Otras réplicas pueden devolver el dato anterior hasta que su caché expire (AA-04).

#### Scenario: Actualización
- **GIVEN** un producto en caché
- **WHEN** se actualiza por la API en la misma réplica y se consulta su detalle
- **THEN** la consulta devuelve el dato nuevo

#### Scenario: Eliminación
- **GIVEN** un producto en caché
- **WHEN** se elimina por la API en la misma réplica y se consulta su detalle
- **THEN** responde 404

#### Scenario: Categoría nueva
- **GIVEN** el listado de categorías en caché
- **WHEN** se crea una categoría en la misma réplica y se listan las categorías
- **THEN** el listado incluye la categoría nueva

### Requirement: Listado de productos sin caché
El listado paginado de productos MUST NOT servirse desde la caché: sus combinaciones de parámetros son demasiadas y su rapidez depende de los índices (R39NF).

#### Scenario: Producto nuevo en el listado
- **WHEN** se crea un producto y a continuación se pide el listado en la misma réplica
- **THEN** el listado incluye el producto nuevo
