# ordenes Specification

## Purpose

Registro y seguimiento de las órdenes de compra, con existencias consistentes.

## Requirements

### Requirement: Registrar una orden (R64F, R42NF, R16I)
El sistema SHALL registrar mediante `POST /orders` con token una orden con cliente, vendedor y una o más líneas, guardando el precio actual de cada producto y descontando existencias en una sola transacción.

#### Scenario: Orden válida
- **WHEN** hay existencias para todas las líneas
- **THEN** responde 201 y las existencias bajan en la cantidad vendida

#### Scenario: Una línea no se puede vender
- **WHEN** a la última de tres líneas no le alcanzan las existencias o su producto está descontinuado
- **THEN** responde 409, no queda la orden y ninguna existencia cambia

#### Scenario: Datos inválidos
- **WHEN** falta cliente, vendedor o líneas, se repite un producto o una referencia no existe
- **THEN** responde 400 y no se guarda nada

#### Scenario: Precio histórico
- **WHEN** se cambia después el precio de un producto
- **THEN** el total de la orden no cambia

### Requirement: Existencias nunca negativas (R43NF)
El sistema MUST NOT vender más unidades de las que hay, aun con órdenes simultáneas.

#### Scenario: Última unidad
- **WHEN** llegan 20 órdenes simultáneas por la única unidad
- **THEN** exactamente una responde 201, las demás 409 y las existencias quedan en 0

### Requirement: Listar órdenes (R65F)
El sistema SHALL listar mediante `GET /orders` con token, paginado y con filtros por cliente, vendedor, estado y rango de fechas.

#### Scenario: Vendedor y mes
- **WHEN** se filtra por un vendedor y un mes
- **THEN** todas las órdenes devueltas son de ese vendedor y ese mes

### Requirement: Detalle de una orden (R66F)
El sistema SHALL devolver mediante `GET /orders/{id}` con token la orden con cliente, vendedor, transportadora, líneas y total.

#### Scenario: Total
- **WHEN** se consulta una orden
- **THEN** el total es la suma de cantidad × precio × (1 − descuento) de sus líneas

#### Scenario: Inexistente
- **WHEN** el identificador no existe
- **THEN** responde 404

### Requirement: Despachar una orden (R67F)
El sistema SHALL despachar mediante `POST /orders/{id}/ship` una orden pendiente, asignando transportadora y fecha.

#### Scenario: Pendiente
- **WHEN** se despacha una orden pendiente
- **THEN** queda Despachada con transportadora y fecha

#### Scenario: Ya cerrada
- **WHEN** está despachada o cancelada
- **THEN** responde 409

### Requirement: Cancelar una orden (R68F, R42NF)
El sistema SHALL cancelar mediante `POST /orders/{id}/cancel` una orden pendiente y devolver sus existencias en una sola transacción.

#### Scenario: Pendiente
- **WHEN** se cancela una orden pendiente
- **THEN** queda Cancelada y las existencias vuelven a su valor

#### Scenario: Despachada
- **WHEN** está despachada
- **THEN** responde 409 y las existencias no cambian
