# proveedores Specification

## Purpose

Gestión de los proveedores que surten los productos.

## Requirements

### Requirement: Crear un proveedor (R54F)
El sistema SHALL crear un proveedor mediante `POST /suppliers` con token, con nombre de la empresa obligatorio y los demás datos del modelo opcionales, respetando sus longitudes.

#### Scenario: Datos válidos
- **WHEN** se envían datos válidos
- **THEN** responde 201 con el proveedor creado

#### Scenario: Datos inválidos
- **WHEN** falta el nombre de la empresa o un texto supera su longitud
- **THEN** responde 400 y no se crea

#### Scenario: Sin token
- **WHEN** se envía sin token
- **THEN** responde 401

### Requirement: Listar proveedores (R55F)
El sistema SHALL listar los proveedores mediante `GET /suppliers` con token, con paginación y búsqueda parcial por nombre sin distinguir mayúsculas.

#### Scenario: Búsqueda
- **WHEN** se busca «tec»
- **THEN** devuelve solo los proveedores cuyo nombre contiene esa cadena

#### Scenario: Página inválida
- **WHEN** el tamaño de página supera el máximo
- **THEN** responde 400

### Requirement: Editar un proveedor (R56F)
El sistema SHALL actualizar un proveedor mediante `PUT /suppliers/{id}` con token.

#### Scenario: Datos válidos
- **WHEN** se actualiza un proveedor existente
- **THEN** responde 200 y la consulta refleja el cambio

#### Scenario: Inexistente
- **WHEN** el identificador no existe
- **THEN** responde 404
