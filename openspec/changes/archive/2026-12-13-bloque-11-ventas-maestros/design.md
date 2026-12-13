# Design

## Context

La entrega 1 ya tiene la tabla `Suppliers` y la columna `Products.SupplierId`. Se repiten sus patrones: controlador → servicio de Aplicación → interfaz de repositorio → EF Core, con DTOs y mapeo a mano.

## Decisions

- **D1 — Consulta paginada común.** `page`, `pageSize` y `search` (hasta 40) en un solo DTO para proveedores y clientes; mismos límites que productos y orden por nombre de empresa y luego identificador. Respuesta `PagedResponse<T>` ya existente.
- **D2 — Sin `GET /{id}`** de proveedores ni clientes: la tabla de endpoints del bloque no lo incluye. `POST` responde 201 con el recurso, sin `Location`.
- **D3 — Semilla en la migración**, con `INSERT` sin identificadores explícitos: corre una sola vez y deja las secuencias de identidad al día. Se descarta `HasData`, que fija identificadores y desfasa la secuencia.
- **D4 — Proveedor del producto:** se comprueba su existencia en el servicio (400 sobre `SupplierId`), como la categoría. `PUT` reemplaza: sin proveedor queda vacío (R57F). No hay borrado de proveedores, así que no hay carrera.
- **D5 — SPA:** el formulario lleva `supplierId` sin campo visible y lo devuelve al guardar; el selector es del bloque 13 (R74F).
- **D6 — Longitudes de transportadoras:** el modelo no las define; se toman del Northwind original (S-19): nombre 40, teléfono 24.
- **D7 — Empleados:** la respuesta lleva solo identificación, cargo, tratamiento, extensión y jefe; dirección, nacimiento y teléfono personal no se publican.

## Risks / Trade-offs

- Un cliente de la API que haga `PUT` sin `supplierId` borra el proveedor → es lo que pide R57F; la SPA lo conserva (D5).
