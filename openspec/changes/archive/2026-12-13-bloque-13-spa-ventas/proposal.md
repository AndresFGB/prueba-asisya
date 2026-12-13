# Proposal

## Why

El bloque 13 (`docs/bloques-fase2/13_spa_ventas.md`) permite vender desde el navegador con la API de los bloques 11 y 12.

## What Changes

- Pantallas de proveedores y clientes: crear, listar, buscar y editar (R74F).
- Selector de proveedor en el formulario de producto (R74F).
- Registrar una orden con cliente, vendedor, líneas y total (R75F).
- Listado de órdenes con filtros, detalle, despachar y cancelar (R76F).
- `ProductResponse` gana `supplierName`, para mostrar el proveedor en el detalle del producto.

## Capabilities

### New Capabilities

- `spa-terceros`: proveedores y clientes en la SPA.
- `spa-ordenes`: ventas en la SPA.

### Modified Capabilities

- `spa-productos`: selector de proveedor.
- `productos`: nombre del proveedor en la respuesta.

## Impact

SPA; en el back solo la respuesta de producto. Sin migraciones ni dependencias nuevas.
