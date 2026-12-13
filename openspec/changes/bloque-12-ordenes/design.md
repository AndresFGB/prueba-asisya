# Design

## Context

Se repiten los patrones de la entrega 1 y del bloque 11. La novedad es la transacción de varias tablas.

## Decisions

- **D1 — La transacción vive en el repositorio de órdenes**, como en el escritor de cargas. El servicio valida cliente y vendedor; el repositorio descuenta, toma el precio e inserta, y devuelve qué línea falló.
- **D2 — Descuento condicional** (R43NF): un `UPDATE` por línea con `UnitsInStock >= n` y no descontinuado. Las líneas se recorren por `ProductId` para que dos órdenes no se bloqueen entre sí. El precio se lee después, con la fila ya bloqueada.
- **D3 — Cambios de estado condicionados** a `Status = 'Pendiente'`: despachar y cancelar compiten sobre la fila de la orden y solo uno gana.
- **D4 — Devolver existencias que pasen de 32.767** responde 409 y no cancela: la columna es `smallint`.
- **D5 — R72F se apoya en la llave foránea** `OrderDetails → Products`: el borrado falla y se traduce a 409, sin carrera entre comprobar y borrar.
- **D6 — Errores de la orden:** referencia inexistente (cliente, vendedor, producto, transportadora) → 400; producto descontinuado, sin existencias o estado incorrecto → 409.
- **D7 — Contrato:** filtros `customerId`, `employeeId`, `status`, `from` y `to` (fechas en UTC, ambas incluidas). El total no incluye el flete (R66F). El descuento es opcional (0) con dos decimales.
- **D8 — Índices de Orders:** cliente, vendedor, fecha de orden, fecha de envío, transportadora y código postal de envío; en el detalle, la llave compuesta y el producto (S-16). `ShipName` hasta 40, como el Northwind original (S-19).
- **D9 — Caché:** registrar y cancelar invalidan el detalle de cada producto afectado.

## Risks / Trade-offs

- Editar las existencias de un producto mientras se vende puede pisar el descuento → la concurrencia optimista es del bloque 16.
