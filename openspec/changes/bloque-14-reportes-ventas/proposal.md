# Proposal

## Why

Las ventas ya se registran (bloques 11–13), pero no se pueden resumir. Faltan los reportes de productos más vendidos y ventas por vendedor, y volumen de datos con que probarlos.

## What Changes

- `POST /orders/bulk-loads/generate`: generación asíncrona de órdenes aleatorias con la cola y los lotes de las cargas masivas (R71F).
- Las cargas guardan qué generan, cuántos registros fallaron y el motivo de cada fallo; `GET /products/bulk-loads/{id}` los devuelve (lo mínimo de R30F que exige R71F).
- `GET /reports/top-products` y `GET /reports/sales-by-employee` (R69F, R70F, R44NF).
- Pantalla de reportes en la SPA (R77F).

Fuera de alcance: cancelar, reintentar, deshacer o listar cargas, y el estado Parcial (bloque 17).

## Capabilities

### New Capabilities
- `reportes-ventas`: consultas agregadas de ventas y su tiempo de respuesta.
- `ventas-en-masa`: generación de órdenes aleatorias en segundo plano.
- `spa-reportes`: pantalla de reportes del administrador.

### Modified Capabilities
- `carga-masiva`: la carga informa su destino, los registros fallidos y sus errores.
- `modelo-datos-catalogo`: columnas nuevas de la carga y tabla de errores.

## Impact

API, Aplicación, Dominio, Infraestructura (migración `AddOrderBulkLoads`), SPA, `docs/SRS.md` (ED-05 gana el atributo Target), `docs/ARQUITECTURA.md` y `README.md`. Sin dependencias nuevas.
