# Spec Delta

## ADDED Requirements

### Requirement: Importar un CSV desde la SPA
La pantalla de cargas SHALL permitir elegir un archivo CSV, subirlo y seguir la carga resultante (R52F).

#### Scenario: CSV válido
- **WHEN** se sube un archivo `.csv` válido
- **THEN** aparece la carga nueva y se muestra su avance

#### Scenario: Otra extensión
- **WHEN** se elige un archivo que no es `.csv`
- **THEN** no se envía y se explica por qué
