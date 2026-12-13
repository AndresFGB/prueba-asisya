## ADDED Requirements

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
