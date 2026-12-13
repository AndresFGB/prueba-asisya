# transportadoras Specification

## Purpose

Consulta de las transportadoras sembradas que despachan las órdenes.

## Requirements

### Requirement: Listar transportadoras (R63F, S-20)
El sistema SHALL listar las transportadoras mediante `GET /shippers` con token, con nombre y teléfono.

#### Scenario: Sembradas
- **WHEN** se consulta tras el primer arranque
- **THEN** devuelve al menos tres transportadoras con nombre y teléfono

#### Scenario: Sin token
- **WHEN** se consulta sin token
- **THEN** responde 401
