## Context

`BulkLoads` es la cola (`SKIP LOCKED`) y cada lote es una transacción. `ConfirmedBatches` es un contador: supone lotes consecutivos.

## Goals / Non-Goals

**Goals:** los 14 requisitos del bloque. **Non-Goals:** CSV (bloque 18).

## Decisions

- **D1 — `DoneBatches int[]`** con los números confirmados; los pendientes son el resto. Un contador no sirve cuando falla un lote intermedio. Alternativa: tabla de lotes (innecesaria: ~20 por carga).
- **D2 — Arrendamiento renovado antes de cada lote** (`BulkLoad:LeaseSeconds`, 30). Se toma una Pendiente o una En proceso vencida; con `ProcessedBy` es reanudación (cuenta y audita en la misma transacción). El lote bloquea la fila de la carga, así que no se la pueden quitar a mitad.
- **D3 — Reintentar deja En proceso sin dueño** (diagrama del SRS) y borra errores y fallidos de los lotes pendientes.
- **D4 — Aislamiento con `SAVEPOINT` y mitades** dentro de la transacción del lote, solo para errores de datos. Un lote sin ninguna fila válida no se confirma.
- **D5 — Estado final en una sola sentencia:** todos confirmados → Completada; cancelada → Cancelada; alguno → Parcial; ninguno → Fallida.
- **D6 — Deshacer bloquea los productos por identificador** (mismo orden que las ventas), descontinúa los vendidos y borra el resto, en la transacción de la auditoría. Solo cargas de productos.
- **D7 — La lista de cargas informa `maxProducts`** para que la SPA valide el rango sin duplicar la configuración (R46F).

## Risks / Trade-offs

- Tras una caída la carga espera hasta 30 s → aceptado.
- Deshacer 100.000 es una petición larga (segundos) → dentro del tiempo del proxy.
