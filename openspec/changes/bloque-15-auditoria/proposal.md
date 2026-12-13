# Proposal

## Why

Las operaciones no dejan rastro: no se sabe quién hizo qué, cuándo, desde dónde ni por qué.

## What Changes

- Un evento por cada escritura de productos, categorías y cargas, y por cada inicio de sesión, en la misma transacción que la operación (R22F–R24F, R29NF).
- `GET /audit` con paginación y filtros, y su pantalla en la SPA (R27F, R50F).
- **BREAKING** `DELETE /products/{id}` exige `reason`; `PUT` lo acepta opcional (R25F, R26F). La SPA elimina desde el listado con confirmación y motivo (R49F).
- La API se conecta con un usuario de base de datos que no puede modificar ni borrar la auditoría (R28NF). Compose pide `POSTGRES_APP_PASSWORD` en `.env`.
- Cada producto guarda autoría, fechas, posición en la carga y versión (R08I).

Fuera de alcance: eliminar categorías y deshacer, cancelar o reintentar cargas (bloques 16 y 17); cuando existan, usarán este registro.

## Capabilities

### New Capabilities
- `auditoria`: registro, consulta e inmutabilidad de los eventos.
- `spa-auditoria`: pantalla de auditoría.

### Modified Capabilities
- `productos`: motivo al eliminar y al actualizar.
- `spa-productos`: eliminar desde el listado.
- `modelo-datos-catalogo`: tabla de auditoría y autoría del producto.
- `despliegue-contenedores`: usuario de base de datos restringido.

## Impact

API, Aplicación, Dominio, Infraestructura (migración `AddAudit`), SPA, Compose, `.env.example`, `docs/` y `README.md`. Sin dependencias nuevas.
