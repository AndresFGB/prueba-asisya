# Spec Delta

## ADDED Requirements

### Requirement: Destino, fallidos y errores de la carga (R10I, R71F)
La carga SHALL guardar su destino (`Productos` u `Ordenes`) y su conteo de fallidos. Cada error SHALL guardar carga, posición, lote, campo opcional, código y mensaje, y referenciar una carga existente.

#### Scenario: Error sin carga
- **WHEN** se intenta guardar un error de una carga que no existe
- **THEN** la base de datos rechaza la fila

#### Scenario: Cargas anteriores
- **WHEN** se aplica la migración sobre cargas existentes
- **THEN** quedan con destino `Productos` y cero fallidos
