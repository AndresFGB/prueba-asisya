## Why

Una carga solo se puede lanzar y consultar: si la réplica cae queda En proceso, un fallo pierde el resto y no se puede cancelar ni deshacer (bloque 17: R29F–R33F, R24NF, R25NF, R45NF, R46NF, R10I, R46F–R48F, R73F).

## What Changes

- Listar, cancelar, reintentar y deshacer cargas; estados Parcial, Cancelada y Deshecha.
- Arrendamiento, semilla y lotes confirmados para retomar sin duplicar.
- **BREAKING**: un lote fallido ya no detiene la carga; los demás se procesan y termina Parcial.
- Aislamiento de filas malas dentro del lote; evento de auditoría «Reanudar».
- SPA: pantalla de cargas con lista, avance, errores y acciones.

## Capabilities

### New Capabilities

Ninguna.

### Modified Capabilities

- `carga-masiva`: control completo y recuperación.
- `auditoria`: eventos de cancelar, reintentar, deshacer y reanudar.
- `spa-carga-masiva`: lista, seguimiento y control.

## Impact

Domain, Application, Infrastructure (migración, cola, escritor), Api, SPA, `docs/SRS.md` 1.3 y `docs/ARQUITECTURA.md`.
