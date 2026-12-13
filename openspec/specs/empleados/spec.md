# empleados Specification

## Purpose

Consulta de los empleados sembrados y su jerarquía.

## Requirements

### Requirement: Listar empleados (R62F, S-20)
El sistema SHALL listar los empleados mediante `GET /employees` con token, con su cargo y su jefe.

#### Scenario: Jerarquía sembrada
- **WHEN** se consulta tras el primer arranque
- **THEN** aparecen un jefe y al menos tres vendedores, y cada vendedor indica a quién reporta

#### Scenario: Sin token
- **WHEN** se consulta sin token
- **THEN** responde 401
