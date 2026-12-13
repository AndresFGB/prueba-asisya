# spa-ordenes Specification

## Purpose

Registro y gestión de las órdenes de compra desde la aplicación web.

## Requirements

### Requirement: Registrar una orden (R75F)
La SPA SHALL ofrecer un formulario con cliente, vendedor, líneas de producto con cantidad y total calculado.

#### Scenario: Cantidad inválida
- **WHEN** una cantidad no es un entero mayor que cero
- **THEN** no se envía y se muestra el mensaje

#### Scenario: Sin existencias
- **WHEN** la API rechaza la orden
- **THEN** se muestra su error y la orden no se da por creada

#### Scenario: Orden creada
- **WHEN** la API la acepta
- **THEN** se muestra su detalle

### Requirement: Consultar y gestionar órdenes (R76F)
La SPA SHALL listar las órdenes con filtros, mostrar su detalle y ofrecer despachar y cancelar según su estado.

#### Scenario: Pendiente
- **WHEN** se abre una orden pendiente
- **THEN** muestra «Despachar» y «Cancelar»

#### Scenario: Cerrada
- **WHEN** está despachada o cancelada
- **THEN** no muestra ninguna de las dos
