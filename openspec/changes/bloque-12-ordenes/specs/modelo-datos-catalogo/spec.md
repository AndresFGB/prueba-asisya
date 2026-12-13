## ADDED Requirements

### Requirement: Datos de la orden y su detalle (R15I, R16I, S-24)
La base de datos SHALL tener la tabla de órdenes con las columnas de ED-11 y la de detalle con las de ED-12 y llave compuesta (orden, producto). El estado SHALL ser Pendiente, Despachada o Cancelada, la cantidad mayor que 0 y el descuento entre 0 y 1.

#### Scenario: Valores fuera de rango
- **WHEN** se inserta un estado desconocido, una cantidad 0 o un descuento mayor que 1
- **THEN** la base de datos rechaza la fila
