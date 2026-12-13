# ventas-en-masa Specification

## Purpose

Genera en segundo plano órdenes aleatorias en masa para dar volumen a los reportes, registrando las que no se pueden crear.

## Requirements

### Requirement: Registrar una generación de órdenes (R71F)
`POST /orders/bulk-loads/generate`, con token y `{ "count": N }`, SHALL registrar una carga Pendiente de destino `Ordenes` y responder 202 con `Location` hacia su consulta. N SHALL estar entre 1 y el máximo configurado.

#### Scenario: Registro
- **WHEN** hay al menos un cliente, un vendedor y un producto a la venta
- **THEN** responde 202 con la carga y `Location` igual a `/api/products/bulk-loads/{id}`

#### Scenario: Faltan datos
- **WHEN** no hay clientes o no hay productos sin descontinuar
- **THEN** responde 409 con Problem Details y no registra la carga

#### Scenario: Cantidad inválida
- **WHEN** N es menor que 1, supera el máximo o falta
- **THEN** responde 400

### Requirement: Procesar las órdenes por lotes (R71F, R23NF, R43NF)
Cada lote SHALL confirmar en una sola transacción sus órdenes, el descuento de existencias, sus errores y el avance. Una orden sin existencias suficientes MUST NOT guardarse ni descontar nada, y SHALL registrarse con su posición, lote, campo, código y motivo, hasta el tope configurado.

#### Scenario: Mil órdenes
- **GIVEN** existencias que no alcanzan para todas
- **WHEN** termina una carga de 1.000 órdenes
- **THEN** `inserted` + `failed` = 1.000, hay un error por cada fallida y ninguna existencia es negativa

#### Scenario: Tope de errores
- **WHEN** fallan más registros que el tope
- **THEN** se guardan tantos errores como el tope y `failed` cuenta todos
