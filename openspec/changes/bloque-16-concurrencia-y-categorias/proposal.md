## Why

Dos ediciones sobre el mismo registro se pisan sin aviso, y una categoría mal creada no se puede corregir ni retirar (bloque 16: R39F, R51F, R37F, R38F, R79F).

## What Changes

- **BREAKING**: `PUT /products/{id}` exige `version` en el cuerpo; si el registro cambió desde esa versión responde 409 y no se aplica.
- Productos y categorías devuelven `version` (columna de sistema `xmin`).
- Nuevos `PUT /categories/{id}` (200/404/409) y `DELETE /categories/{id}?reason=` (204/404/409), auditados.
- `Cache-Control: no-cache` con token salta la caché de categorías y de detalle de producto, para recargar datos actuales.
- SPA: aviso de conflicto con «Recargar datos» y edición y eliminación de categorías.

## Capabilities

### New Capabilities

Ninguna.

### Modified Capabilities

- `categorias`: editar y eliminar, con versión.
- `productos`: la actualización comprueba la versión.
- `spa-categorias`: editar y eliminar con motivo, aviso de conflicto.
- `spa-productos`: aviso de conflicto de edición.

## Impact

Application (categorías y productos), Infrastructure (repositorios, configuraciones, migración), Api (dos endpoints), SPA, y `docs/SRS.md` 1.2 (contrato de la versión; no cambia ningún requisito).
