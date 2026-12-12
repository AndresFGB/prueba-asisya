# Proposal

## Why

La API solo permite iniciar sesión: todavía no se pueden crear las categorías SERVIDORES y CLOUD ni gestionar productos. El bloque 04 (docs/bloques/04_catalogo.md) entrega el catálogo básico sobre el que se apoyan el listado (05), la carga masiva (06) y la SPA (08).

## What Changes

- `POST /categories` (alias `POST /Category`) y `GET /categories` (R02F, R03F, R40F).
- `POST /products`, `GET /products/{id}` con nombre e imagen de la categoría, `PUT` y `DELETE /products/{id}` en su versión simple (R04F, R11F, R12F, R13F).
- DTOs con mapeo explícito a mano (R07NF); entradas inválidas con 4xx y Problem Details, nunca 500 (R31NF, R38NF), incluido el inicio de sesión existente.
- `GET /health` con comprobación de la base de datos (R42F).
- Documentación OpenAPI publicada en todos los entornos, con Swagger UI y la marca de qué rutas exigen token (R41F).

Fuera de alcance: `POST /products/bulk-loads/generate` y su alias `POST /Product` (bloque 06); R39F y R25F (fase 2); listado de productos y caché (bloque 05); tabla de equivalencias del README (bloque 10).

## Capabilities

### New Capabilities
- `categorias`: crear y listar categorías.
- `productos`: crear, consultar, actualizar y eliminar un producto.
- `robustez-api`: respuestas ante entradas inválidas y formato de los errores.
- `documentacion-api`: especificación OpenAPI e interfaz interactiva.
- `salud-api`: estado de salud de la API y de la base de datos.

### Modified Capabilities

Ninguna: `proteccion-api` ya marca como anónimos la salud, la documentación y la lectura del catálogo.

## Impact

- Código nuevo en `Catalog.Application` (casos de uso, DTOs, mapeos), `Catalog.Infrastructure` (repositorios) y `Catalog.Api` (controladores, OpenAPI).
- Dependencia nueva: `Swashbuckle.AspNetCore.SwaggerUI` (solo la interfaz), en `Catalog.Api`.
- Sin migraciones: el esquema del bloque 01 ya tiene lo necesario.
