## ADDED Requirements

### Requirement: Editar una categoría (R37F, R39F)
El sistema SHALL reemplazar nombre, descripción e imagen mediante `PUT /categories/{id}` con token y la `version` leída, y registrar el evento en la auditoría con el motivo opcional.

#### Scenario: Datos válidos
- **WHEN** se envía con la versión vigente
- **THEN** responde 200 con la versión nueva y el listado refleja el cambio

#### Scenario: Nombre repetido
- **WHEN** el nombre es el de otra categoría
- **THEN** responde 409 y no cambia

#### Scenario: Versión desactualizada
- **WHEN** la categoría cambió desde la versión enviada
- **THEN** responde 409 con `type` `urn:catalog:stale-data` y no se aplica

#### Scenario: Inexistente o inválida
- **WHEN** el identificador no existe, o falta la versión o un campo es inválido
- **THEN** responde 404 o 400 respectivamente

### Requirement: Eliminar una categoría (R38F, R25F)
El sistema SHALL eliminar una categoría sin productos mediante `DELETE /categories/{id}?reason=` con token y auditarlo.

#### Scenario: Sin productos
- **WHEN** se elimina con motivo
- **THEN** responde 204 y deja de listarse

#### Scenario: Con productos
- **WHEN** la categoría tiene productos
- **THEN** responde 409 y no se elimina

#### Scenario: Sin motivo, inexistente o sin token
- **WHEN** falta el motivo, el identificador no existe o no hay token
- **THEN** responde 400, 404 o 401 respectivamente
