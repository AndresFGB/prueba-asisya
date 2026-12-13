## ADDED Requirements

### Requirement: Proveedor del producto (R57F)
Al crear o editar un producto, el sistema SHALL aceptar `supplierId` opcional, que debe existir.

#### Scenario: Proveedor existente
- **WHEN** se crea o edita con un proveedor existente
- **THEN** el producto queda con ese proveedor

#### Scenario: Proveedor inexistente
- **WHEN** el proveedor no existe
- **THEN** responde 400 sobre `SupplierId` y no se guarda

#### Scenario: Sin proveedor
- **WHEN** se omite el proveedor
- **THEN** el producto queda sin proveedor

## MODIFIED Requirements

### Requirement: Actualizar un producto (R12F)
El sistema SHALL reemplazar los datos editables de un producto, incluido el proveedor, mediante `PUT /products/{id}` con token, con las mismas reglas de la creación. No se comprueba concurrencia (R39F es de la fase 2).

#### Scenario: Datos válidos
- **WHEN** se actualiza un producto existente
- **THEN** responde 200 y la consulta posterior refleja los cambios

#### Scenario: Inexistente
- **WHEN** el identificador no existe
- **THEN** responde 404

#### Scenario: Datos inválidos
- **WHEN** los datos incumplen una regla o la categoría o el proveedor no existen
- **THEN** responde 400 y el producto no cambia

#### Scenario: Sin token
- **WHEN** se envía sin token
- **THEN** responde 401 y el producto no cambia
