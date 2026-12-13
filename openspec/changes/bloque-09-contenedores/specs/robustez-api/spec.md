# Spec Delta

## ADDED Requirements

### Requirement: Caída de la base de datos (R32NF)
Si la base de datos no está disponible, la API SHALL responder 503 con Problem Details, sin caerse, y MUST volver a responder sin reiniciarse cuando la base regrese.

#### Scenario: Base detenida
- **WHEN** se consulta `GET /health` o el listado con la base detenida
- **THEN** responden 503

#### Scenario: Base recuperada
- **WHEN** la base vuelve a estar disponible
- **THEN** responden 200 sin reiniciar la API
