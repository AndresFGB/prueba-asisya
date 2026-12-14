# carga-masiva Specification

## Purpose

Permite generar en segundo plano grandes cantidades de productos aleatorios asociados a SERVIDORES y CLOUD, insertándolos por lotes, y seguir el avance de cada carga hasta que termina.

## Requirements

### Requirement: Contrato de las cargas masivas (SRS 0.7)
`POST /products/bulk-loads/generate` SHALL recibir `{ "count": N }`. La carga SHALL representarse con `bulkLoadId`, `status`, `source`, `target`, `requested`, `batchSize`, `totalBatches`, `confirmedBatches`, `inserted`, `failed`, `processedBy`, `requestedBy`, `requestedAt`, `startedAt`, `finishedAt` y `errors`, en camelCase. `status` SHALL tomar solo `Pendiente`, `EnProceso`, `Completada` o `Fallida`.

#### Scenario: Forma de la respuesta
- **WHEN** se registra o se consulta una carga
- **THEN** la respuesta tiene exactamente esas propiedades y `status` es uno de los cuatro valores

#### Scenario: Documentación
- **WHEN** se consulta la especificación OpenAPI
- **THEN** documenta los dos endpoints con su cuerpo, sus respuestas 202, 400, 401, 404 y 409, y la marca de token

#### Scenario: Errores por registro
- **WHEN** se consulta una carga con registros fallidos
- **THEN** `errors` trae de cada uno `position`, `batchNumber`, `field`, `code` y `message`, por posición

### Requirement: Registrar una carga de productos aleatorios (R05F, R40F)
El sistema SHALL registrar mediante `POST /products/bulk-loads/generate` (alias `POST /Product`), con token, una carga de N productos y responder 202 de inmediato con la carga en estado Pendiente y la cabecera `Location` hacia su consulta. N SHALL estar entre 1 y el máximo configurado (100.000 por defecto).

#### Scenario: Cien mil productos
- **GIVEN** las categorías SERVIDORES y CLOUD
- **WHEN** se solicita N = 100.000
- **THEN** responde 202 en menos de 1 s con el identificador de la carga, `status` Pendiente y `Location` igual a `/api/products/bulk-loads/{id}`

#### Scenario: Cantidad inválida
- **WHEN** N es 0, negativo, mayor que el máximo configurado, no es entero o falta
- **THEN** responde 400 con Problem Details y no registra ninguna carga

#### Scenario: Alias del enunciado
- **WHEN** la misma solicitud se envía a `POST /Product`
- **THEN** el resultado es el mismo que en `POST /products/bulk-loads/generate`

#### Scenario: Sin token
- **WHEN** se solicita sin token
- **THEN** responde 401 y no registra ninguna carga

### Requirement: Categorías obligatorias (R06F)
El sistema SHALL exigir que existan las categorías SERVIDORES y CLOUD antes de registrar una carga, y SHALL asociar cada producto generado a una de las dos.

#### Scenario: Falta una categoría
- **GIVEN** existe SERVIDORES pero no CLOUD
- **WHEN** se solicita una carga
- **THEN** responde 409 con Problem Details y la tabla de cargas no cambia

#### Scenario: Reparto entre las dos categorías
- **WHEN** termina una carga de N productos
- **THEN** los productos de esa carga en SERVIDORES más los de CLOUD suman N y ninguno queda sin categoría

### Requirement: Procesamiento en segundo plano por lotes (R05F, S-18)
Un proceso de fondo en cada réplica SHALL tomar las cargas Pendientes en orden de llegada, pasarlas a EnProceso con su réplica y fecha de inicio, e insertar sus productos en lotes del tamaño configurado (5.000 por defecto). Al confirmar todos los lotes, la carga SHALL quedar Completada con su fecha de fin.

#### Scenario: Carga completa
- **GIVEN** una carga de N = 100.000 registrada
- **WHEN** se consulta hasta que termina
- **THEN** su estado final es Completada, `confirmedBatches` = `totalBatches`, `inserted` = 100.000 y el conteo de productos aumentó exactamente en 100.000

#### Scenario: Último lote incompleto
- **GIVEN** un tamaño de lote de 5.000
- **WHEN** se procesa una carga de 10.001 productos
- **THEN** `totalBatches` es 3 y se insertan exactamente 10.001 productos

#### Scenario: Valores explícitos
- **WHEN** el proceso inserta un lote
- **THEN** cada producto lleva valor en precio, existencias, pedido, reorden y descontinuado, sin depender de los valores por defecto de la tabla

### Requirement: Transacción por lote (R23NF)
Cada lote SHALL confirmarse en una sola transacción que incluya sus productos y el avance de la carga. Si un lote falla, sus filas MUST NOT quedar guardadas, la carga SHALL quedar Fallida con su fecha de fin y los lotes ya confirmados SHALL conservarse.

#### Scenario: Interrupción en un lote
- **GIVEN** una carga en la que falla el tercer lote
- **WHEN** termina el procesamiento
- **THEN** el estado es Fallida, `confirmedBatches` es 2 y el número de productos de la carga es exactamente lotes confirmados × tamaño de lote

#### Scenario: Caída de la réplica
- **WHEN** la API se detiene en medio de una carga
- **THEN** los lotes confirmados se conservan y la carga queda EnProceso (retomarla es de la fase 2)

### Requirement: Estados de la carga en la entrega 1 (R09I, S-18)
El estado de una carga SHALL cambiar solo por las transiciones Pendiente → EnProceso, EnProceso → Completada y EnProceso → Fallida. En la entrega 1, Fallida incluye el caso en que algunos lotes se confirmaron antes del error; el estado Parcial es de la fase 2.

#### Scenario: Secuencia observada
- **WHEN** se consulta una carga repetidamente desde que se registra hasta que termina
- **THEN** los estados observados siguen el orden Pendiente, EnProceso y Completada, sin retroceder

#### Scenario: Valor fuera de la lista
- **WHEN** se intenta guardar en la base una carga con un estado distinto de los cuatro
- **THEN** la base de datos rechaza la fila

### Requirement: Consultar el estado de una carga (R28F)
El sistema SHALL devolver mediante `GET /products/bulk-loads/{id}`, con token, el estado de la carga, sus lotes confirmados sobre el total, los productos insertados, la réplica que la procesa y sus fechas de inicio y fin.

#### Scenario: Avance creciente
- **WHEN** se consulta una carga en curso varias veces
- **THEN** `confirmedBatches` e `inserted` nunca disminuyen entre una consulta y la siguiente, y al terminar se muestra el estado final

#### Scenario: Inexistente
- **WHEN** se consulta un identificador que no existe
- **THEN** responde 404 con Problem Details

#### Scenario: Sin token
- **WHEN** se consulta sin token
- **THEN** responde 401

### Requirement: Valores verosímiles de los productos generados (R05I)
Cada producto generado SHALL tener un nombre del tipo de su categoría (equipos para SERVIDORES, servicios mensuales para CLOUD) de hasta 40 caracteres, precio en pesos colombianos, sin centavos, entre 100.000 y 99.999.999, existencias entre 0 y 1.000, unidades en pedido entre 0 y 100, nivel de reorden entre 0 y 50, y descontinuado falso en al menos el 90 % de los casos.

#### Scenario: Agregados en rango
- **WHEN** termina una carga
- **THEN** el mínimo y el máximo de cada campo de sus productos están dentro de los rangos y la proporción de descontinuados es como máximo 10 %

#### Scenario: Nombres por categoría
- **WHEN** se toma una muestra de 20 productos de cada categoría de la carga
- **THEN** los de SERVIDORES tienen nombres de equipos y los de CLOUD nombres de servicios

### Requirement: Eficiencia de la carga masiva (R01NF)
La inserción por lotes SHALL ser al menos 5 veces más rápida que insertar los productos uno por uno, en una transacción por producto.

#### Scenario: Diez mil productos
- **WHEN** se insertan 10.000 productos por lotes y otros 10.000 uno por uno en el mismo entorno
- **THEN** el tiempo por lotes es como máximo la quinta parte del tiempo uno por uno, y se reporta además el tiempo de 100.000 sin meta

### Requirement: Exclusión entre réplicas (R26NF)
Con varias réplicas, cada carga SHALL ser tomada y procesada por una sola réplica.

#### Scenario: Tres réplicas y tres cargas
- **GIVEN** 3 réplicas sobre la misma base y 3 cargas registradas a la vez
- **WHEN** todas terminan
- **THEN** cada carga muestra una sola réplica en `processedBy` y su conteo de productos es exactamente el solicitado

#### Scenario: Toma concurrente
- **GIVEN** 10 cargas Pendientes
- **WHEN** 10 tomas concurrentes se ejecutan a la vez
- **THEN** cada toma obtiene una carga distinta

### Requirement: Volumen de datos (R04I)
El sistema SHALL almacenar y consultar al menos 100.000 productos.

#### Scenario: Conteo total
- **GIVEN** una base sin productos
- **WHEN** termina una carga de 100.000
- **THEN** el conteo total de productos es 100.000 (el tiempo de consulta se mide con R02NF)

### Requirement: Listar cargas (R29F)
`GET /products/bulk-loads` con token SHALL devolver las cargas paginadas, de la más reciente a la más antigua, con estado y avance.

#### Scenario: Dos cargas
- **WHEN** se lanzan dos cargas
- **THEN** la lista muestra ambas, la más reciente primero

### Requirement: Errores por registro y aislamiento (R30F, R10I, R45NF)
El sistema SHALL guardar posición, lote, campo, código y mensaje de cada registro fallido, hasta el tope configurado, y el conteo total; una fila rechazada MUST NOT descartar las demás.

#### Scenario: Una fila inválida
- **WHEN** la fila 7.342 de 10.000 es inválida
- **THEN** se guardan 9.999 y un único error en la posición 7.342

#### Scenario: Más errores que el tope
- **WHEN** fallan más registros que el tope
- **THEN** se guardan hasta el tope y el conteo es el total

### Requirement: Cancelar (R31F)
`POST /products/bulk-loads/{id}/cancel` SHALL cancelar una carga Pendiente o En proceso, que se detiene entre lotes y conserva los confirmados.

#### Scenario: A mitad
- **WHEN** se cancela durante el procesamiento
- **THEN** termina Cancelada con lotes confirmados × tamaño productos

#### Scenario: Terminada o inexistente
- **WHEN** la carga está terminada o no existe
- **THEN** responde 409 o 404

### Requirement: Reintentar (R32F, R25NF)
`POST /products/bulk-loads/{id}/retry` SHALL procesar solo los lotes no confirmados de una carga Parcial o Fallida, sin duplicar.

#### Scenario: Un lote fallido
- **WHEN** se reintenta
- **THEN** queda Completada con exactamente N productos; en otro estado responde 409

### Requirement: Deshacer (R33F, R73F, R25F)
`DELETE /products/bulk-loads/{id}?reason=` SHALL eliminar los productos de una carga terminada, descontinuar los que tienen ventas e informar ambos conteos.

#### Scenario: Con ventas
- **WHEN** 3 productos de la carga se vendieron
- **THEN** quedan descontinuados, el resto se elimina y la carga queda Deshecha

#### Scenario: En proceso o sin motivo
- **WHEN** la carga no ha terminado o falta el motivo
- **THEN** responde 409 o 400

### Requirement: Recuperación tras una caída (R24NF, R25NF, R46NF)
Una carga interrumpida SHALL retomarse desde los lotes sin confirmar, contando la reanudación y auditando lote y rango de filas. Reprocesar un lote confirmado MUST NOT aumentar el conteo.

#### Scenario: Caída en el lote 5
- **WHEN** la réplica cae y vence su arrendamiento
- **THEN** la carga termina Completada con N productos, `resumeCount` 1 y un evento «lote 5, filas 20.001 a 25.000»
