# Proposal

## Why

El bloque 11 (`docs/bloques-fase2/11_ventas_maestros.md`) conecta el catálogo con el resto del modelo Northwind: quién surte, quién compra, quién vende y quién envía. Es la base de las órdenes del bloque 12.

## What Changes

- `POST`, `GET` y `PUT` de `/suppliers` y `/customers` (R54F–R56F, R59F–R61F).
- `GET /employees` y `GET /shippers` sobre datos sembrados (R62F, R63F, R14I, S-20).
- Tablas `Customers`, `Employees` y `Shippers` con todas las columnas del modelo (R12I, R13I, R14I).
- El producto acepta un proveedor opcional y el listado filtra por proveedor (R57F, R58F). `PUT /products/{id}` pasa a reemplazar el proveedor: omitirlo lo vacía.
- La SPA conserva el proveedor al editar un producto, para no borrarlo sin querer.

Fuera de alcance: pantallas de proveedores y clientes y selector de proveedor (bloque 13), órdenes (bloque 12).

## Capabilities

### New Capabilities

- `proveedores`: crear, listar y editar proveedores.
- `clientes`: crear, listar y editar clientes.
- `empleados`: consulta de los empleados sembrados.
- `transportadoras`: consulta de las transportadoras sembradas.

### Modified Capabilities

- `productos`: proveedor opcional al crear y editar.
- `listado-productos`: filtro `supplierId`.
- `modelo-datos-catalogo`: tablas de clientes, empleados y transportadoras.
- `spa-productos`: la edición conserva el proveedor.

## Impact

API, Aplicación, Dominio, Infraestructura (una migración) y el formulario de producto de la SPA.
