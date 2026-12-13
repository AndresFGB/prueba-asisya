# spa-terceros Specification

## Purpose

Gestión de proveedores y clientes desde la aplicación web.

## Requirements

### Requirement: Pantallas de proveedores y clientes (R74F)
La SPA SHALL permitir crear, listar, buscar por nombre y editar proveedores y clientes.

#### Scenario: Crear
- **WHEN** se envía el formulario con nombre
- **THEN** aparece en el listado

#### Scenario: Editar
- **WHEN** se elige uno del listado, se cambia y se guarda
- **THEN** el listado refleja el cambio

#### Scenario: Sin nombre
- **WHEN** falta el nombre
- **THEN** no se envía y se muestra el mensaje junto al campo
