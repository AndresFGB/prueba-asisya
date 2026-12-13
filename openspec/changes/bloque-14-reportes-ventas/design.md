# Design

## Context

La tabla `BulkLoads` es la cola (`SKIP LOCKED`) y cada lote es una transacción (AD-05). Las órdenes descuentan existencias recorriendo `Products` por identificador (`OrderRepository`). Los índices de `Orders.OrderDate` y `OrderDetails.ProductId` ya existen.

## Goals / Non-Goals

**Goals:** reutilizar cola, lotes y seguimiento; existencias consistentes; reportes agregados en la base.

**Non-Goals:** lo del bloque 17; botón en la SPA para generar ventas (R77F no lo pide).

## Decisions

- **D1. Destino de la carga:** columna `Target` (`Productos`, `Ordenes`) en `BulkLoads`. Sobrecargar `Source` cambiaría su significado en ED-05 (origen: Generador o CSV).
- **D2. Seguimiento:** se reutiliza `GET /products/bulk-loads/{id}`; el bloque no lista otro endpoint.
- **D3. Errores:** tabla `BulkLoadErrors` con las columnas de ED-06 y tope `BulkLoad:MaxErrors`; `Failed` cuenta todos.
- **D4. Lote de órdenes:** una transacción que bloquea los productos del lote con `FOR UPDATE` en orden de identificador, reparte las existencias en memoria en orden de posición (`OrderAllocation`, lógica pura de Aplicación), descuenta con un solo `UPDATE`, escribe órdenes y líneas con `COPY` y guarda errores y avance. Alternativa descartada: llamar `TryPlaceAsync` por orden (miles de transacciones, y el lote dejaría de ser atómico, R23NF).
- **D5. Datos aleatorios:** cliente y vendedor al azar, de 1 a 5 productos no descontinuados distintos, cantidad de 1 a 10, sin descuento ni flete, fecha dentro de los 365 días anteriores para que los filtros por fecha sirvan; estado Pendiente.
- **D6. Máximo:** el mismo de la generación de productos (S-09: máximo por carga).
- **D7. Estado final:** Completada aunque haya registros fallidos (`Failed` > 0); Parcial es del bloque 17 y se refiere a lotes.
- **D8. Reportes:** agregación en SQL con LINQ, sin traer líneas a memoria. El total es la suma de las líneas sin flete, como en R66F. Las fechas son días UTC inclusivos, como en `GET /orders`. `top` por defecto 10, máximo el de página.

## Risks / Trade-offs

- [El lote bloquea filas de productos mientras dura] → lotes cortos; mismo orden de bloqueo que las órdenes individuales, sin interbloqueos.
- [La caché de detalle queda vieja en otras réplicas] → expira en 30 s (AD-08); la réplica que procesa la invalida.

## Migration Plan

Migración `AddOrderBulkLoads`: `Target` con valor por defecto `Productos` para las filas existentes, `Failed` en 0 y la tabla nueva.
