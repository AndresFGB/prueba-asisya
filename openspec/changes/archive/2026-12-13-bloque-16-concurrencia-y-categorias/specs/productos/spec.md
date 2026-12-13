## MODIFIED Requirements

### Requirement: Actualizar un producto (R12F)
El sistema SHALL reemplazar los datos editables de un producto, incluido el proveedor, mediante `PUT /products/{id}` con token, con las mismas reglas de la creación y la `version` leída (R39F). Si el registro cambió desde esa versión MUST responder 409 con `type` `urn:catalog:stale-data` sin aplicar nada.

#### Scenario: Datos válidos
- **WHEN** se actualiza un producto existente con la versión vigente
- **THEN** responde 200 y la consulta posterior refleja los cambios

#### Scenario: Dos ediciones con la misma versión
- **WHEN** se envían dos actualizaciones con la misma versión
- **THEN** la primera responde 200 y la segunda 409 y no se aplica

#### Scenario: Inexistente
- **WHEN** el identificador no existe
- **THEN** responde 404

#### Scenario: Datos inválidos
- **WHEN** falta la versión, los datos incumplen una regla o la categoría o el proveedor no existen
- **THEN** responde 400 y el producto no cambia

#### Scenario: Sin token
- **WHEN** se envía sin token
- **THEN** responde 401 y el producto no cambia
