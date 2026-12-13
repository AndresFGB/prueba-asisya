# Design

## Context

Se siguen los patrones de `frontend/`: axios, React Hook Form, Zod, `useResource` y rutas protegidas.

## Decisions

- **D1 — Proveedores y clientes comparten pantalla** (`CompaniesPage`): mismo contrato. El formulario crea o edita la fila elegida en el listado, porque la API no tiene `GET` por identificador.
- **D2 — Selector con búsqueda** (`Picker`) para proveedor, cliente y producto: la API pagina (máximo 100), así que se busca por nombre y la opción elegida se conserva aunque salga de los resultados.
- **D3 — Detalle del producto:** la SPA no tiene una pantalla de solo lectura; el detalle es la de edición, que muestra el proveedor elegido con su nombre (`supplierName`).
- **D4 — Orden:** cliente, vendedor y líneas con cantidad, como pide R75F. Sin descuento ni datos de envío (opcionales en la API). El total se calcula con el precio actual; el definitivo lo devuelve la API.
- **D5 — Errores de la API** (existencias, estado) se muestran con `toApiError`; la SPA no navega si falla.

## Risks / Trade-offs

- El total del formulario puede diferir si el precio cambia antes de guardar → el detalle muestra el guardado.
