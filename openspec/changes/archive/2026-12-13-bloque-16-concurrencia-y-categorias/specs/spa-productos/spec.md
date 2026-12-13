## ADDED Requirements

### Requirement: Aviso de conflicto de edición (R51F)
Si al guardar la API responde 409 por datos desactualizados, la SPA SHALL avisarlo y ofrecer recargar los datos actuales.

#### Scenario: Modificado en otra pestaña
- **WHEN** se guarda un producto que cambió desde que se abrió
- **THEN** se muestra el aviso, no se sobrescribe y «Recargar datos» llena el formulario con lo actual
