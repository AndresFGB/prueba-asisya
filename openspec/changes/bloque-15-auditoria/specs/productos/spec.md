# Spec Delta

## ADDED Requirements

### Requirement: Motivo de la eliminación y la actualización (R25F, R26F)
`DELETE /products/{id}` SHALL exigir `reason` (no vacío, hasta 200 caracteres) y `PUT /products/{id}` SHALL aceptarlo opcional.

#### Scenario: Eliminar sin motivo
- **WHEN** falta `reason` o está en blanco
- **THEN** responde 400 y el producto sigue

#### Scenario: Documentación
- **WHEN** se consulta OpenAPI
- **THEN** `reason` es obligatorio en la eliminación y opcional en la actualización
