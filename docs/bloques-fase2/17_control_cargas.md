# Bloque 17 — Control completo de las cargas masivas

> Se usa junto con `00_CONTEXTO.md`. El código de `main` (entrega 1) es la base: respeta sus patrones. El back está en `backend/` y la SPA en `frontend/`. `docs/SRS.md` es la fuente de verdad. **Implementa solo los requisitos de este bloque.**

## Valor que entrega

Una carga se puede seguir, cancelar, reintentar, deshacer y retomar tras una caída, sin duplicar ni perder datos.

## Requisitos del bloque

R29F, R30F, R31F, R32F, R33F, R24NF, R25NF, R45NF, R46NF, R10I, R46F, R47F, R48F, R73F

## Decisiones ya tomadas

- Arrendamiento (LeaseUntil) y semilla (Seed) para retomar una carga de una réplica caída (R24NF).
- Unicidad (BulkLoadId, LoadPosition) para que reintentar o reanudar no duplique (R25NF).
- Si un lote falla por datos, se divide hasta aislar la fila mala (R45NF). Errores por registro con tope de 1.000.
- Cancelar detiene entre lotes; deshacer compensa eliminando lo creado, y descontinúa lo que ya tiene ventas (R73F).

## Modelo de datos

### ED-05 — Carga masiva

Proceso que genera o importa productos por lotes en segundo plano. Existe para seguir su avance y, en la fase 2, cancelarla, reintentarla, deshacerla y reanudarla.

| Atributo | Tipo | Descripción |
|---|---|---|
| BulkLoadId | int | Identificador único, generado por la base de datos. |
| RequestedBy | int | Usuario que la solicitó. |
| RequestedAt | datetime | Fecha y hora de la solicitud, en UTC. |
| SourceIp | string | IP desde la que se solicitó (fase 2). |
| Source | string | Origen de los datos: Generador; en la fase 2, también CSV. |
| FilePath | string? | Ruta del archivo en el volumen local; solo para CSV (fase 2). |
| Requested | int | Cantidad de productos solicitada (en la fase 2, también filas del archivo). |
| BatchSize | int | Tamaño de lote usado. |
| Seed | int? | Semilla del generador, para regenerar un lote igual al reanudar (fase 2). |
| TotalBatches | int | Cantidad total de lotes. |
| ConfirmedBatches | int | Lotes confirmados. |
| Inserted | int | Productos insertados. |
| Failed | int | Registros fallidos (fase 2). |
| Status | string | Estado según la figura de estados de la carga; en la entrega 1: Pendiente, En proceso, Completada o Fallida. |
| CancelRequested | bool | Indica que se pidió cancelar (fase 2). |
| ProcessedBy | string? | Réplica que la procesa. |
| LeaseUntil | datetime? | Hasta cuándo la réplica tiene asignada la carga (fase 2). |
| StartedAt | datetime? | Inicio del procesamiento, en UTC. |
| FinishedAt | datetime? | Fin del procesamiento, en UTC. |
| ResumeCount | int | Veces que la carga se reanudó tras una caída; cada reanudación queda en la auditoría con el lote interrumpido y su rango de filas (fase 2). |

### ED-06 — Error de carga

Registro que falló dentro de una carga. Existe para saber cuál falló y por qué.

| Atributo | Tipo | Descripción |
|---|---|---|
| ErrorId | long | Identificador único, generado por la base de datos. |
| BulkLoadId | int | Carga a la que pertenece. |
| Position | int | Posición absoluta del registro en la carga; en un CSV, el número de línea del archivo. |
| BatchNumber | int | Lote al que pertenece el registro. |
| Field | string? | Campo con el error; vacío si el error es del lote completo. |
| Code | string | Código del error. |
| Message | string | Descripción del error. |

## Endpoints

Base: `/api`.

| Método | Ruta | Acceso | Requisitos |
|---|---|---|---|
| GET | /products/bulk-loads | Token | R29F |
| POST | /products/bulk-loads/{id}/cancel | Token | R31F |
| POST | /products/bulk-loads/{id}/retry | Token | R32F |
| DELETE | /products/bulk-loads/{id} | Token | R33F, R25F |

## Requisitos

### R29F — Listar las cargas

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** El sistema debe listar las cargas, de la más reciente a la más antigua, con su estado y avance, mediante `GET /products/bulk-loads`.
- **Razón:** La pantalla de cargas de la SPA (R47F) necesita la lista.
- **Criterio de aceptación:** Tras lanzar dos cargas, la lista muestra ambas con la más reciente primero.

### R30F — Registrar los errores por registro de una carga

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** Por cada registro que falle en una carga, el sistema debe guardar su posición, su lote, el campo y el motivo del error, hasta un tope configurable (por defecto 1.000), además del conteo total de fallos. Los errores se devuelven en la consulta de la carga (R28F).
- **Razón:** Responde cuál registro falló y por qué. El tope evita que una falla general llene la base de datos (supuesto S-09).
- **Criterio de aceptación:** Una importación con 3 filas inválidas registra 3 errores con su posición y motivo; una con 5.000 filas inválidas registra 1.000 errores y un conteo de 5.000.

### R31F — Cancelar una carga

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** El sistema debe permitir cancelar una carga Pendiente o En proceso mediante `POST /products/bulk-loads/{id}/cancel`. La carga se detiene al terminar el lote en curso y conserva los lotes ya confirmados.
- **Razón:** Una carga puede lanzarse por error o necesitar detenerse. Cancelar frena la carga; retirar lo ya cargado es deshacer (R33F).
- **Criterio de aceptación:** Al cancelar a mitad de una carga, termina Cancelada con exactamente lotes confirmados × tamaño de lote productos; cancelar una carga Completada responde 409.

### R32F — Reintentar una carga

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** El sistema debe permitir reintentar una carga Parcial o Fallida mediante `POST /products/bulk-loads/{id}/retry`, procesando solo los lotes que no se confirmaron.
- **Razón:** Con volúmenes grandes no conviene repetir lo que ya entró.
- **Criterio de aceptación:** Tras reintentar una carga con un lote fallido, la carga queda Completada con exactamente N productos y sin duplicados.

### R33F — Deshacer una carga

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** El sistema debe permitir deshacer una carga terminada (Completada, Parcial, Fallida o Cancelada) mediante `DELETE /products/bulk-loads/{id}`, eliminando todos los productos que esa carga creó.
- **Razón:** Da el efecto «todo o nada» cuando se necesita, sin una única transacción gigante. Exige motivo (R25F).
- **Criterio de aceptación:** Tras deshacer, no queda ningún producto de esa carga y su estado es Deshecha; deshacer una carga En proceso responde 409 (primero se cancela).

### R24NF — Recuperación tras una caída

- **Tipo:** No funcional · **Prioridad:** Media
- **Descripción:** Si la API se detiene durante una carga, al reiniciarse debe retomarla desde el lote siguiente al último confirmado.
- **Razón:** Las transacciones protegen los datos, pero no el trabajo pendiente; la tabla de cargas actúa como cola durable. ISO/IEC 25010: Fiabilidad (recuperabilidad).
- **Criterio de aceptación:** Durante una carga de 100.000 se ejecuta `docker kill` sobre la API y luego se reinicia: la carga termina Completada con exactamente 100.000 productos y sin duplicados.

### R25NF — Sin duplicados al reintentar o reanudar

- **Tipo:** No funcional · **Prioridad:** Media
- **Descripción:** Reintentar o reanudar una carga nunca debe crear productos duplicados: la base de datos debe rechazar dos productos con la misma carga y la misma posición.
- **Razón:** Es la defensa final si fallan las demás protecciones (idempotencia).
- **Criterio de aceptación:** Forzar el reproceso de un lote ya confirmado no aumenta el conteo de la carga.

### R45NF — Aislamiento de registros fallidos dentro de un lote

- **Tipo:** No funcional · **Prioridad:** Baja
- **Descripción:** Si la base de datos rechaza un lote por los datos de alguno de sus registros, el sistema debe reprocesar ese lote en partes más pequeñas hasta aislar los registros que fallan, guardar los válidos y registrar los inválidos con su posición exacta.
- **Razón:** Una fila mala no debe descartar las otras 4.999 del lote, y el error debe decir exactamente en qué fila está (R30F).
- **Criterio de aceptación:** Un CSV de 10.000 filas con una fila inválida en la posición 7.342 termina con 9.999 productos guardados y un único error registrado en la posición 7.342.

### R46NF — Trazabilidad de las interrupciones

- **Tipo:** No funcional · **Prioridad:** Baja
- **Descripción:** Cada vez que una carga se reanuda tras una caída, el sistema debe registrar un evento con el lote interrumpido y su rango de filas, y aumentar el contador de reanudaciones.
- **Razón:** Una caída no la causa una fila: lo que hay que saber es qué lote se revirtió y desde dónde se siguió.
- **Criterio de aceptación:** Tras un `docker kill` durante el lote 5 con lotes de 5.000, existe un evento que indica «lote 5, filas 20.001 a 25.000» y el contador de reanudaciones vale 1.

### R10I — Datos de los errores de carga

- **Tipo:** Información · **Prioridad:** Media
- **Descripción:** De cada error de carga se debe guardar la carga, la posición del registro, el lote, el campo, un código y el mensaje (atributos en ED-06).
- **Razón:** Responde cuál registro falló y por qué (R30F).
- **Criterio de aceptación:** El esquema contiene las columnas del elemento ED-06 y cada error referencia una carga existente.

### R46F — SPA: lanzar una generación masiva

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** La SPA debe permitir lanzar una generación indicando la cantidad de productos, validada entre 1 y el máximo configurado.
- **Razón:** Todo lo que hace la API se opera desde la interfaz.
- **Criterio de aceptación:** Lanzar 100.000 muestra la nueva carga en la pantalla de cargas; una cantidad fuera de rango no se envía y muestra el error.

### R47F — SPA: seguir las cargas

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** La SPA debe mostrar las cargas con su estado y avance, actualizándolos cada pocos segundos mientras haya cargas en curso, y el detalle de errores de cada una.
- **Razón:** El avance de una carga en segundo plano solo se conoce consultándolo; la consulta periódica es lo más simple (el tiempo real queda como requisito futuro).
- **Criterio de aceptación:** Durante una carga, el avance aumenta sin recargar la página; al terminar, la consulta periódica se detiene.

### R48F — SPA: controlar una carga

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** La SPA debe permitir cancelar, reintentar y deshacer una carga, mostrando solo las acciones válidas según su estado; deshacer pide confirmación y motivo.
- **Razón:** Evita acciones inválidas y errores por un clic accidental.
- **Criterio de aceptación:** Una carga Completada muestra solo «Deshacer»; una En proceso, solo «Cancelar»; deshacer sin motivo no se envía.

### R73F — Deshacer una carga con productos vendidos

- **Tipo:** Funcional · **Prioridad:** Baja
- **Descripción:** Al deshacer una carga, los productos de esa carga que ya tienen ventas deben marcarse como descontinuados en lugar de eliminarse.
- **Razón:** Mantiene el historial de ventas sin bloquear la reversión del resto de la carga (R33F).
- **Criterio de aceptación:** Tras deshacer una carga con 3 productos vendidos, esos 3 quedan descontinuados, el resto se elimina y el resultado informa ambos conteos.

## Supuestos que aplican

- **S-09:** Valores iniciales: lote de 5.000; máximo de 100.000 por carga; tope de 1.000 errores; página máxima de 100; token de 60 min; caché de 30 s.

## Terminado cuando

1. Se cumple el criterio de aceptación de cada requisito del bloque.
2. El código nuevo tiene sus pruebas.
3. Build, pruebas y formato en verde, back y SPA.
