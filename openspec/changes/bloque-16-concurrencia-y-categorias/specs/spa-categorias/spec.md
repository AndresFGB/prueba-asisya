## ADDED Requirements

### Requirement: Editar y eliminar categorías (R79F, R51F)
La pantalla de categorías SHALL permitir editar y eliminar; la eliminación pide motivo.

#### Scenario: Edición
- **WHEN** se guarda una categoría editada
- **THEN** el listado y el selector del formulario de producto muestran el cambio

#### Scenario: Eliminación rechazada
- **WHEN** la API rechaza la eliminación
- **THEN** la pantalla muestra su motivo

#### Scenario: Conflicto de edición
- **WHEN** la API responde 409 por datos desactualizados
- **THEN** se avisa y «Recargar datos» trae los actuales sin sobrescribir
