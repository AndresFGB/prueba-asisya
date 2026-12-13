## ADDED Requirements

### Requirement: La edición conserva el proveedor (R57F)
La SPA SHALL enviar al guardar un producto el proveedor que ya tenía.

#### Scenario: Editar un producto con proveedor
- **WHEN** se edita y guarda un producto que tiene proveedor
- **THEN** el producto conserva el mismo proveedor
