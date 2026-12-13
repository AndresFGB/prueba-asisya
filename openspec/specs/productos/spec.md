# productos Specification

## Purpose

Permite gestionar un producto del catálogo: crearlo, consultarlo con la imagen de su categoría, actualizarlo y eliminarlo.

## Requirements

### Requirement: Crear un producto (R04F, S-15)
El sistema SHALL crear un producto mediante `POST /products` con token. Solo el nombre (hasta 40 caracteres) y una categoría existente son obligatorios; los números omitidos toman 0 y `discontinued` toma falso.

#### Scenario: Solo lo obligatorio
- **WHEN** se envían nombre y categoría existente
- **THEN** responde 201 con la ubicación del producto, precio y existencias en 0 y `discontinued` falso

#### Scenario: Datos inválidos
- **WHEN** falta la categoría o no existe, o el precio o una cantidad es negativo
- **THEN** responde 400 con el detalle del campo y no se crea

#### Scenario: Precio fuera del formato
- **WHEN** el precio tiene más de dos decimales o pasa de 99999999.99
- **THEN** responde 400

#### Scenario: Sin token
- **WHEN** se envía sin token
- **THEN** responde 401 y no se crea

### Requirement: Detalle con la imagen de la categoría (R11F)
El sistema SHALL devolver, sin exigir token, todos los datos de un producto junto con el nombre y la imagen de su categoría mediante `GET /products/{id}`.

#### Scenario: Producto existente
- **WHEN** se consulta un identificador existente
- **THEN** responde 200 con sus datos, el nombre y la imagen de la categoría

#### Scenario: Producto inexistente
- **WHEN** se consulta un identificador que no existe
- **THEN** responde 404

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

### Requirement: Nombre del proveedor en el producto (R74F)
Las respuestas de producto SHALL incluir `supplierName` junto a `supplierId`.

#### Scenario: Con proveedor
- **WHEN** se consulta un producto con proveedor
- **THEN** la respuesta trae su nombre

### Requirement: Motivo de la eliminación y la actualización (R25F, R26F)
`DELETE /products/{id}` SHALL exigir `reason` (no vacío, hasta 200 caracteres) y `PUT /products/{id}` SHALL aceptarlo opcional.

#### Scenario: Eliminar sin motivo
- **WHEN** falta `reason` o está en blanco
- **THEN** responde 400 y el producto sigue

#### Scenario: Documentación
- **WHEN** se consulta OpenAPI
- **THEN** `reason` es obligatorio en la eliminación y opcional en la actualización
