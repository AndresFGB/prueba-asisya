# Proposal

## Why

El catálogo del bloque 04 solo se consulta producto por producto: no hay listado, y con los 100.000 productos del bloque 06 hará falta paginar, filtrar, buscar y ordenar sin recorrer la tabla entera. El bloque 05 (docs/bloques/05_listado.md) entrega ese listado público y la caché de las consultas frecuentes, que usará la SPA (bloque 08).

## What Changes

- `GET /products` público con paginación (número y tamaño de página, total de registros), filtro por categoría y por rango de precio, búsqueda parcial por nombre sin distinguir mayúsculas y orden por nombre o precio, ascendente o descendente, con el identificador como desempate (R07F, R08F, R09F, R10F, R36F).
- Parámetros inválidos (tamaño mayor que el máximo configurado, página o tamaño menores que 1, precio negativo, mínimo mayor que máximo, campo de orden fuera de la lista permitida, búsqueda demasiado larga o con el carácter nulo) responden 400 con Problem Details, nunca 500.
- Búsqueda y filtros siempre como parámetros; los comodines del texto buscado se tratan como literales (R06NF).
- Migración con la extensión `pg_trgm` y un índice de trigramas sobre `ProductName` (S-16, AD-03).
- Caché en memoria de 30 s (configurable) para `GET /categories` y `GET /products/{id}`, invalidada en la réplica que escribe (R36NF, AD-08).
- R02NF y R39NF: el diseño (índices, consultas) se hace ahora; la medición con k6 sobre 100.000 productos queda pendiente para después del bloque 06.

Fuera de alcance: paginación por cursor y exportación (fase 2, R35F); caché compartida con Redis (AA-04); filtros por proveedor u otros campos; la pantalla del listado (bloque 08).

## Capabilities

### New Capabilities
- `listado-productos`: consulta paginada de productos con filtros, búsqueda, orden y sus metas de tiempo.
- `cache-consultas`: caché en memoria de categorías y detalle de producto, con su expiración e invalidación.

### Modified Capabilities
- `modelo-datos-catalogo`: «Índices del modelo (S-16)» precisa que cuenta solo los B-tree, y se agrega el requisito del índice de trigramas sobre el nombre del producto.

## Impact

- Código nuevo en `Catalog.Application/Products` (consulta, resultado paginado, validación de parámetros) y en `Catalog.Application` (abstracción de caché); `Catalog.Infrastructure` (consulta del repositorio, implementación de la caché, migración); `Catalog.Api` (acción `GET /products`).
- `ProductService` y `CategoryService` pasan a usar la caché.
- Sin paquetes nuevos: `IMemoryCache` (`Microsoft.Extensions.Caching.Memory` 10.x) ya llega a Infrastructure como dependencia de EF Core; si hiciera falta referenciarlo, va en `Directory.Packages.props` en 10.x.
- Migración nueva: `CREATE EXTENSION pg_trgm` y un índice GIN; la base de desarrollo debe migrarse.
