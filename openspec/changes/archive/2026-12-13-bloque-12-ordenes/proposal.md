# Proposal

## Why

El bloque 12 (`docs/bloques-fase2/12_ordenes.md`) registra ventas completas con existencias consistentes, aun con compras simultáneas.

## What Changes

- `POST /orders`, `GET /orders`, `GET /orders/{id}`, `POST /orders/{id}/ship` y `/cancel` (R64F–R68F).
- Registrar y cancelar son una transacción; el descuento de existencias es condicional (R42NF, R43NF).
- Tablas `Orders` y `OrderDetails` (R15I, R16I).
- `DELETE /products/{id}` responde 409 si el producto tiene ventas (R72F).

Fuera de alcance: pantallas de ventas (bloque 13), reportes y ventas en masa (bloque 14).

## Capabilities

### New Capabilities

- `ordenes`: registrar, listar, consultar, despachar y cancelar órdenes.

### Modified Capabilities

- `productos`: no se elimina un producto con ventas.
- `modelo-datos-catalogo`: tablas de órdenes y detalle.

## Impact

API, Aplicación, Dominio e Infraestructura (una migración).
