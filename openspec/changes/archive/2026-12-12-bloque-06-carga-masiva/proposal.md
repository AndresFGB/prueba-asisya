# Proposal

## Why

El catálogo solo se llena producto por producto; el enunciado exige generar 100.000 productos aleatorios desde la API y soportar cargas altas. El bloque 06 (docs/bloques/06_carga_masiva.md) entrega la generación masiva asíncrona: la solicitud responde de inmediato y un proceso de fondo inserta por lotes, con avance consultable. Además deja los 100.000 productos que necesitan las mediciones pendientes del bloque 05.

## What Changes

- `POST /products/bulk-loads/generate` (alias `POST /Product`, R40F) con token: valida la cantidad (1 a 100.000 configurable) y que existan SERVIDORES y CLOUD (si no, 409 sin registrar nada); guarda la carga como Pendiente y responde 202 con la carga y su ruta (R05F, R06F).
- `GET /products/bulk-loads/{id}` con token: estado, lotes confirmados sobre el total, insertados, réplica y fechas (R28F).
- Tabla `BulkLoads` (ED-05, solo atributos de la entrega 1) y columna `Products.BulkLoadId` opcional (R09I, R01I).
- Proceso de fondo en cada réplica que toma una carga Pendiente con `FOR UPDATE SKIP LOCKED` (R26NF) e inserta cada lote con COPY binario en una transacción que también actualiza el avance (R23NF, R01NF).
- Generador de productos verosímiles por categoría, con aleatorio y reloj inyectados (R05I, R20NF). Siempre envía valores explícitos: las columnas que se listan en COPY no toman su DEFAULT.
- Contrato de los dos endpoints y valores de estado anotados en `docs/SRS.md` (versión 0.7).

Fuera de alcance (fase 2, S-18): cancelar, reintentar, deshacer, retomar tras una caída, importar CSV, listado de cargas, estado Parcial, conteo de fallidos. Las mediciones con k6 (R02NF, R39NF y la parte de tiempo de R04I) siguen pendientes.

## Capabilities

### New Capabilities
- `carga-masiva`: solicitud, procesamiento en segundo plano por lotes, consulta del avance, valores generados y exclusión entre réplicas.

### Modified Capabilities
- `modelo-datos-catalogo`: «Datos del producto (R01I)» agrega `BulkLoadId`; «Índices del modelo (S-16)» agrega su índice; se agrega el requisito de los datos de la carga (R09I).

## Impact

- Domain: `BulkLoad`, `BulkLoadStatus`; `Product.BulkLoadId`.
- Application: `BulkLoads/` (DTOs, mapeo, servicio, generador, procesador e interfaces de cola, escritura y aleatorio); `ICategoryRepository.FindByNameAsync`; `BulkLoadOptions` con intervalo de sondeo y nombre de réplica.
- Infrastructure: configuración Fluent API, migración `AddBulkLoads`, repositorio, cola con `SKIP LOCKED`, escritor con COPY binario, aleatorio real.
- Api: `BulkLoadsController`, `BulkLoadWorker` (`BackgroundService`), registro en `Program.cs`.
- Sin paquetes nuevos (Npgsql ya está; `BackgroundService` viene con ASP.NET Core).
- `docs/SRS.md` pasa a la versión 0.7.
