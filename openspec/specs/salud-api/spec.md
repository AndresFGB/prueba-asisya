# salud-api Specification

## Purpose

Permite saber si la API está operativa y alcanza la base de datos, para el balanceador y la supervisión.

## Requirements

### Requirement: Estado de salud (R42F)
La API SHALL exponer `GET /health` sin token, que indica si está operativa y alcanza la base de datos.

#### Scenario: Base de datos disponible
- **WHEN** se consulta con la base de datos disponible
- **THEN** responde 200

#### Scenario: Base de datos no disponible
- **WHEN** la base de datos no se puede alcanzar
- **THEN** responde 503 con Problem Details, sin datos de la conexión
