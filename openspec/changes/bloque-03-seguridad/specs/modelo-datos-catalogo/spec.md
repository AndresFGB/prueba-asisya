# Spec Delta

## MODIFIED Requirements

### Requirement: Esquema versionado
El esquema SHALL crearse a partir de las migraciones guardadas en el repositorio y aplicables a una base PostgreSQL vacía.

#### Scenario: Base vacía
- **GIVEN** una base de datos PostgreSQL vacía
- **WHEN** se aplican las migraciones del repositorio
- **THEN** se crean las tres tablas del catálogo y la de usuarios, con sus restricciones e índices sin errores
