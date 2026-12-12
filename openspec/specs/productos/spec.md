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
El sistema SHALL reemplazar los datos editables de un producto mediante `PUT /products/{id}` con token, con las mismas reglas de la creación. El proveedor MUST conservarse. No se comprueba concurrencia (R39F es de la fase 2).

#### Scenario: Datos válidos
- **WHEN** se actualiza un producto existente
- **THEN** responde 200 y la consulta posterior refleja los cambios

#### Scenario: Inexistente
- **WHEN** el identificador no existe
- **THEN** responde 404

#### Scenario: Datos inválidos
- **WHEN** los datos incumplen una regla o la categoría no existe
- **THEN** responde 400 y el producto no cambia

#### Scenario: Sin token
- **WHEN** se envía sin token
- **THEN** responde 401 y el producto no cambia

### Requirement: Eliminar un producto (R13F)
El sistema SHALL eliminar un producto mediante `DELETE /products/{id}` con token, sin pedir motivo (R25F es de la fase 2).

#### Scenario: Eliminación
- **WHEN** se elimina un producto existente
- **THEN** responde 204 y la consulta posterior responde 404

#### Scenario: Inexistente
- **WHEN** el identificador no existe
- **THEN** responde 404

#### Scenario: Sin token
- **WHEN** se envía sin token
- **THEN** responde 401 y el producto sigue existiendo
