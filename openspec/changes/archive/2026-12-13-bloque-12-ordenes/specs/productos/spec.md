## MODIFIED Requirements

### Requirement: Eliminar un producto (R13F)
El sistema SHALL eliminar un producto mediante `DELETE /products/{id}` con token, sin pedir motivo (R25F es de la fase 2). Un producto que aparece en alguna orden MUST NOT eliminarse (R72F).

#### Scenario: Eliminación
- **WHEN** se elimina un producto existente sin ventas
- **THEN** responde 204 y una consulta posterior responde 404

#### Scenario: Producto con ventas
- **WHEN** el producto aparece en alguna orden
- **THEN** responde 409 indicando que se marque como descontinuado, y el producto y sus ventas siguen intactos

#### Scenario: Inexistente
- **WHEN** el identificador no existe
- **THEN** responde 404

#### Scenario: Sin token
- **WHEN** se envía sin token
- **THEN** responde 401 y el producto no se elimina
