# Spec Delta

## ADDED Requirements

### Requirement: Usuario de base de datos de la API (R28NF)
Las réplicas SHALL conectarse con un usuario distinto del dueño del esquema, que crea el servicio `migrate` a partir de `POSTGRES_APP_PASSWORD`.

#### Scenario: Falta la contraseña
- **WHEN** `.env` no define `POSTGRES_APP_PASSWORD`
- **THEN** Compose se detiene con un mensaje que la nombra
