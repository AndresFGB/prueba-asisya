# Bloque 06 — Carga masiva asíncrona

> Se usa junto con `00_CONTEXTO.md`. **Implementa solo los requisitos de este bloque.** Prerrequisito: Bloque 04.

## Valor que entrega

Se generan 100.000 productos en segundo plano y se sigue su avance hasta que terminan.

## Requisitos del bloque

R05F, R06F, R28F, R01NF, R23NF, R26NF, R09I, R05I, R04I

## Decisiones ya tomadas

- `POST /products/bulk-loads/generate` valida la cantidad y que existan SERVIDORES y CLOUD (si no, 409 sin registrar nada), guarda la carga como Pendiente y responde 202 con su identificador y la ruta para consultarla.
- Un `BackgroundService` en cada réplica toma una carga pendiente de la tabla de cargas con `FOR UPDATE SKIP LOCKED`, así la tabla funciona como cola y dos réplicas nunca toman la misma carga (R26NF).
- Este bloque crea la tabla de cargas y agrega a Product la columna `BulkLoadId` (llave foránea opcional), para contar los productos de cada carga (R23NF, R26NF).
- Cada lote se inserta con COPY binario de Npgsql y se confirma en una transacción que también actualiza el avance de la carga (R23NF).
- Estados de la entrega 1: Pendiente, En proceso, Completada y Fallida. Cancelar, reintentar, deshacer y retomar tras una caída son de la fase 2 (S-18).
- El generador aleatorio y el reloj se inyectan, para poder reemplazarlos en las pruebas unitarias (R20NF).

## Modelo de datos

### ED-05 — Carga masiva

Proceso que genera o importa productos por lotes en segundo plano. Existe para seguir su avance y, en la fase 2, cancelarla, reintentarla, deshacerla y reanudarla.

| Atributo | Tipo | Descripción |
|---|---|---|
| BulkLoadId | int | Identificador único, generado por la base de datos. |
| RequestedBy | int | Usuario que la solicitó. |
| RequestedAt | datetime | Fecha y hora de la solicitud, en UTC. |
| Source | string | Origen de los datos: Generador; en la fase 2, también CSV. |
| Requested | int | Cantidad de productos solicitada (en la fase 2, también filas del archivo). |
| BatchSize | int | Tamaño de lote usado. |
| TotalBatches | int | Cantidad total de lotes. |
| ConfirmedBatches | int | Lotes confirmados. |
| Inserted | int | Productos insertados. |
| Status | string | Estado según la figura de estados de la carga; en la entrega 1: Pendiente, En proceso, Completada o Fallida. |
| ProcessedBy | string? | Réplica que la procesa. |
| StartedAt | datetime? | Inicio del procesamiento, en UTC. |
| FinishedAt | datetime? | Fin del procesamiento, en UTC. |

### ED-01 — Producto (columnas que agrega este bloque)

| Atributo | Tipo | Descripción |
|---|---|---|
| BulkLoadId | int? | Carga masiva que lo creó; vacío si se creó individualmente. Permite contar los productos de cada carga. |

## Endpoints

Base: `/api`. **Público** = sin token; **Token** = exige JWT.

| Método | Ruta | Acceso | Requisitos |
|---|---|---|---|
| POST | /products/bulk-loads/generate  (alias: POST /Product) | Token | R05F, R06F, R40F |
| GET | /products/bulk-loads/{id} | Token | R28F |

## Requisitos

### R05F — Generar productos aleatorios en forma masiva

- **Tipo:** Funcional · **Prioridad:** Alta
- **Descripción:** El sistema debe registrar una carga de N productos aleatorios mediante `POST /products/bulk-loads/generate` y responder 202 con el identificador de la carga y la ruta para consultarla. La generación ocurre en segundo plano e inserta por lotes. N admite hasta el máximo configurado (por defecto 100.000).
- **Razón:** El enunciado exige cargar 100.000 productos desde la API con `POST /Product`, que debe generar productos aleatorios y soportar carga masiva, y menciona el procesamiento asíncrono entre las estrategias para cargas altas (§2, §3, §4). Responder de inmediato evita que una carga grande supere el tiempo de espera del proxy o del cliente (S-18). La ruta del enunciado se conserva como alias (R40F).
- **Criterio de aceptación:** Con N = 100.000 responde 202 en menos de 1 s con el identificador; al consultar la carga hasta que termine, su estado final es Completada y el conteo de productos aumentó exactamente en 100.000. Un N de 0, negativo o mayor que el máximo responde 400.

### R06F — Asociar los productos generados a SERVIDORES y CLOUD

- **Tipo:** Funcional · **Prioridad:** Alta
- **Descripción:** El sistema debe asociar cada producto generado a una de las categorías SERVIDORES o CLOUD, previamente creadas mediante `POST /categories`.
- **Razón:** La prueba exige asociar los productos a las categorías SERVIDORES y CLOUD (§2).
- **Criterio de aceptación:** Tras la generación, la suma de los productos generados en SERVIDORES y CLOUD es igual a N y ninguno queda sin categoría; si falta alguna de las dos categorías, la solicitud responde 409 y no registra la carga.

### R28F — Consultar el estado de una carga

- **Tipo:** Funcional · **Prioridad:** Alta
- **Descripción:** El sistema debe devolver, mediante `GET /products/bulk-loads/{id}`, el estado de una carga, sus lotes confirmados sobre el total, los productos insertados, la réplica que la procesa y sus fechas de inicio y fin.
- **Razón:** La carga se procesa en segundo plano (R05F); la única forma de saber cómo va es consultarla.
- **Criterio de aceptación:** Durante una carga, consultas sucesivas muestran un avance creciente; al terminar muestran el estado final; un identificador inexistente responde 404.

### R01NF — Eficiencia de la carga masiva

- **Tipo:** No funcional · **Prioridad:** Alta
- **Descripción:** La generación por lotes debe ser al menos 5 veces más rápida que insertar los productos uno por uno.
- **Razón:** El enunciado exige carga eficiente (§2) y sugiere inserciones por lotes (§4), pero no fija un tiempo; por eso se mide contra la alternativa ingenua, y una diferencia de 5 veces ya la hace evidente. La meta es 5 y no 10 porque la ventaja depende de cuánto tarde el disco en confirmar cada transacción: en el runner de GitHub Actions, que confirma rápido, se midió entre 7 y 10 veces; en el equipo de desarrollo, más de 19. ISO/IEC 25010: Eficiencia de desempeño.
- **Criterio de aceptación:** Con 10.000 productos en el mismo entorno, el tiempo por lotes es como máximo la quinta parte del de insertar uno por uno (una transacción por producto). Se reporta además el tiempo de 100.000, sin meta.

### R23NF — Transacción por lote

- **Tipo:** No funcional · **Prioridad:** Alta
- **Descripción:** Cada lote de una carga debe confirmarse en una transacción que incluya sus productos y la actualización del avance de la carga.
- **Razón:** «Lote confirmado» y «filas guardadas» nunca discrepan, y un lote interrumpido no deja filas a medias (atomicidad). Las transacciones cortas, en lugar de una gigante, permiten escalar a millones de registros. ISO/IEC 25010: Fiabilidad.
- **Criterio de aceptación:** Al interrumpir una carga, el número de productos de la carga es exactamente lotes confirmados × tamaño de lote.

### R26NF — Exclusión entre réplicas

- **Tipo:** No funcional · **Prioridad:** Baja
- **Descripción:** Con varias réplicas, cada carga debe ser procesada por una sola réplica a la vez.
- **Razón:** Con la tabla de cargas como cola, `FOR UPDATE SKIP LOCKED` hace que cada réplica tome una carga distinta sin bloquear a las demás (S-18).
- **Criterio de aceptación:** Con 3 réplicas y 3 cargas registradas a la vez, cada carga muestra una sola réplica en ProcessedBy y el conteo final de cada una es exacto.

### R09I — Datos de la carga masiva

- **Tipo:** Información · **Prioridad:** Media
- **Descripción:** El sistema debe guardar de cada carga: quién la solicitó y cuándo, el origen, la cantidad, el tamaño de lote, los lotes totales y confirmados, los productos insertados, el estado, la réplica que la procesa y sus fechas de inicio y fin (atributos en la Tabla ED-05, sin los marcados como fase 2).
- **Razón:** La carga es un proceso con estado propio que se procesa en segundo plano y se consulta (S-18).
- **Criterio de aceptación:** En la entrega 1 el estado solo toma los valores Pendiente, En proceso, Completada o Fallida, y solo cambia por las transiciones de el diagrama de estados de la carga.

### R05I — Valores de los productos generados

- **Tipo:** Información · **Prioridad:** Media
- **Descripción:** Los productos aleatorios deben tener valores verosímiles: nombre coherente con su categoría (equipos para SERVIDORES, como «Servidor rack 2U 64 GB»; servicios mensuales para CLOUD, como «Máquina virtual 4 vCPU»), precio entre 1,00 y 10.000,00 con dos decimales, existencias entre 0 y 1.000, unidades en pedido entre 0 y 100, nivel de reorden entre 0 y 50 y descontinuado falso en al menos el 90 % de los casos.
- **Razón:** La prueba pide generar productos aleatorios (§3); los rangos los define el equipo para que los filtros y las pruebas sean significativos.
- **Criterio de aceptación:** Una consulta de agregados sobre los 100.000 productos generados confirma que todos los valores están dentro de los rangos, y una muestra de 20 productos por categoría tiene nombres del tipo de su categoría.

### R04I — Volumen de datos

- **Tipo:** Información · **Prioridad:** Alta
- **Descripción:** El sistema debe almacenar y consultar al menos 100.000 productos sin superar los tiempos definidos en R02NF.
- **Razón:** La prueba exige cargar 100.000 productos (§2).
- **Criterio de aceptación:** Con 100.000 productos cargados el conteo total es 100.000 y se cumple el criterio de medición de R02NF.

## Supuestos que aplican

- **S-18:** En la entrega 1 la generación masiva es asíncrona en su versión básica: la solicitud registra la carga y responde de inmediato; un proceso de fondo en cada réplica toma las cargas pendientes de la tabla de cargas, que funciona como cola. Cancelar, reintentar, deshacer y retomar una carga tras una caída son de la fase 2: si la API se detiene durante una carga, los lotes confirmados se conservan y la carga queda En proceso.

## Terminado cuando

1. Se cumple el criterio de aceptación de cada requisito de este bloque.
2. El código nuevo tiene sus pruebas unitarias, con dobles de prueba en lugar de dependencias externas.
3. Se cumple la definición de terminado de `00_CONTEXTO.md`.
