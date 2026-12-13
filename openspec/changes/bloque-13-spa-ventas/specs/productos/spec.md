## ADDED Requirements

### Requirement: Nombre del proveedor en el producto (R74F)
Las respuestas de producto SHALL incluir `supplierName` junto a `supplierId`.

#### Scenario: Con proveedor
- **WHEN** se consulta un producto con proveedor
- **THEN** la respuesta trae su nombre
