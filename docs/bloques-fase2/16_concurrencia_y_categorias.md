# Bloque 16 — Concurrencia optimista y gestión de categorías

> Se usa junto con `00_CONTEXTO.md`. El código de `main` (entrega 1) es la base: respeta sus patrones. El back está en `backend/` y la SPA en `frontend/`. `docs/SRS.md` es la fuente de verdad. **Implementa solo los requisitos de este bloque.**

## Valor que entrega

Dos personas editando lo mismo no se pisan, y las categorías se pueden corregir o retirar.

## Requisitos del bloque

R39F, R51F, R37F, R38F, R79F

## Decisiones ya tomadas

- Versión con la columna de sistema xmin de PostgreSQL; un dato desactualizado responde 409.

## Endpoints

Base: `/api`.

| Método | Ruta | Acceso | Requisitos |
|---|---|---|---|
| PUT | /categories/{id} | Token | R37F, R39F |
| DELETE | /categories/{id} | Token | R38F, R25F |
| PUT | /products/{id} | Token | R12F, R39F |

## Requisitos

### R39F — Rechazar ediciones sobre datos desactualizados

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** Al actualizar un producto o una categoría, el sistema debe rechazar la solicitud si el registro cambió desde que el cliente lo leyó (concurrencia optimista).
- **Razón:** Evita que una edición borre sin aviso la de otra pestaña, otro proceso o una carga.
- **Criterio de aceptación:** Dos actualizaciones del mismo producto enviadas con la misma versión: la primera responde 200 y la segunda 409 y no se aplica.

### R51F — SPA: avisar de un conflicto de edición

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** Si al guardar una edición la API responde 409 por datos desactualizados, la SPA debe avisarlo y ofrecer recargar los datos actuales.
- **Razón:** Aplica R39F en la interfaz.
- **Criterio de aceptación:** Con el producto modificado en otra pestaña, guardar muestra el aviso y no sobrescribe el cambio ajeno.

### R37F — Editar una categoría

- **Tipo:** Funcional · **Prioridad:** Baja
- **Descripción:** El sistema debe permitir actualizar el nombre, la descripción y la imagen de una categoría mediante `PUT /categories/{id}`.
- **Razón:** Completa las operaciones CRUD básicas del enunciado para las categorías.
- **Criterio de aceptación:** Con datos válidos responde 200 y la consulta refleja el cambio; un nombre repetido responde 409; un identificador inexistente responde 404.

### R38F — Eliminar una categoría

- **Tipo:** Funcional · **Prioridad:** Baja
- **Descripción:** El sistema debe permitir eliminar una categoría sin productos mediante `DELETE /categories/{id}`.
- **Razón:** Completa las operaciones CRUD básicas. Eliminar una categoría con productos los dejaría sin categoría, lo que viola R03I.
- **Criterio de aceptación:** Una categoría sin productos se elimina (204); una con productos responde 409 y no se elimina.

### R79F — SPA: editar y eliminar categorías

- **Tipo:** Funcional · **Prioridad:** Baja
- **Descripción:** La pantalla de categorías debe permitir editar y eliminar una categoría; la eliminación pide motivo.
- **Razón:** Completa la gestión de categorías desde la interfaz sobre los endpoints de edición y eliminación (R37F, R38F).
- **Criterio de aceptación:** Editar una categoría se refleja en el listado y en el selector del formulario de producto; si la API rechaza una eliminación, la pantalla muestra su motivo.

## Terminado cuando

1. Se cumple el criterio de aceptación de cada requisito del bloque.
2. El código nuevo tiene sus pruebas.
3. Build, pruebas y formato en verde, back y SPA.
