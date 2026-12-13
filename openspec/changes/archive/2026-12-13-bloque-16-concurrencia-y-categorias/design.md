## Context

`Products.Version` ya está mapeado a `xmin`, sin ser token de concurrencia. El detalle de producto y las categorías se sirven de una caché por réplica de 30 s (R36NF).

## Goals / Non-Goals

**Goals:** R39F, R51F, R37F, R38F, R79F.
**Non-Goals:** versión en proveedores y clientes; caché compartida.

## Decisions

- **D1 — La versión viaja en el cuerpo (`version`), obligatoria en el PUT.** Opcional permitiría pisar cambios sin aviso. Alternativa: `If-Match`/412; el bloque pide 409.
- **D2 — Token de concurrencia de EF (`IsConcurrencyToken`) más comparación previa.** La comparación cubre la versión vieja; el `WHERE xmin` del UPDATE cubre la carrera entre leer y guardar.
- **D3 — El 409 por versión lleva `type: urn:catalog:stale-data`,** para distinguirlo del 409 por nombre repetido.
- **D4 — `Cache-Control: no-cache` salta la caché solo con token.** Sin esto, «Recargar» podría traer durante 30 s la misma versión vieja desde otra réplica. Un anónimo no puede saltarla.
- **D5 — Eliminar categoría se apoya en la llave foránea RESTRICT,** igual que productos: sin carrera entre comprobar y borrar.

## Risks / Trade-offs

- Un cliente que hacía PUT sin `version` recibe 400 → documentado en SRS y OpenAPI.
- Una venta cambia `xmin` del producto y la edición abierta recibe 409 → es el comportamiento buscado (R39F).
- El nombre de categoría en el detalle de productos en caché puede durar 30 s → aceptado por R36NF.
