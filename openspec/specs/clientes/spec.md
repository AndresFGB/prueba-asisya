# clientes Specification

## Purpose

Gestión de los clientes que compran, para registrar a quién se le vende.

## Requirements

### Requirement: Crear un cliente (R59F, S-22)
El sistema SHALL crear un cliente mediante `POST /customers` con token, con nombre de la empresa obligatorio, los demás datos del modelo opcionales e identificador generado.

#### Scenario: Datos válidos
- **WHEN** se envían datos válidos
- **THEN** responde 201 con el cliente creado

#### Scenario: Sin nombre
- **WHEN** falta el nombre de la empresa
- **THEN** responde 400

### Requirement: Listar clientes (R60F)
El sistema SHALL listar los clientes mediante `GET /customers` con token, con paginación y búsqueda parcial por nombre sin distinguir mayúsculas.

#### Scenario: Búsqueda
- **WHEN** se busca parte de un nombre
- **THEN** devuelve solo los clientes que lo contienen

### Requirement: Editar un cliente (R61F)
El sistema SHALL actualizar un cliente mediante `PUT /customers/{id}` con token.

#### Scenario: Datos válidos
- **WHEN** se actualiza un cliente existente
- **THEN** responde 200 y la consulta refleja el cambio

#### Scenario: Inexistente
- **WHEN** el identificador no existe
- **THEN** responde 404
