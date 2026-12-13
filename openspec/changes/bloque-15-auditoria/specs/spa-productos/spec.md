# Spec Delta

## ADDED Requirements

### Requirement: Eliminar un producto con motivo (R49F)
El listado SHALL permitir eliminar un producto pidiendo confirmación y motivo.

#### Scenario: Sin motivo
- **WHEN** se confirma sin escribir el motivo
- **THEN** no se envía la solicitud y se muestra el error

#### Scenario: Con motivo
- **WHEN** se confirma con motivo
- **THEN** el producto desaparece del listado
