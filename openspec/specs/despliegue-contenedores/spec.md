# despliegue-contenedores Specification

## Purpose

Levantar la base de datos, la API y la SPA con Docker Compose desde un clon limpio, con el esquema y el administrador creados sin intervención.

## Requirements

### Requirement: Arranque con un comando
Tras copiar `.env.example` a `.env`, `docker compose up` SHALL levantar la base de datos, la API y la SPA sin más pasos, publicando solo el puerto web (R14NF).

#### Scenario: Clon limpio
- **WHEN** se copia `.env.example` a `.env` y se ejecuta `docker compose up --build`
- **THEN** la SPA carga y la documentación de la API responde 200 por el mismo puerto

### Requirement: Inicialización de la base
El sistema SHALL crear el esquema y el administrador en el primer arranque, una sola vez y antes de que la API atienda (R15NF).

#### Scenario: Volumen vacío
- **WHEN** se arranca con un volumen de datos vacío
- **THEN** existen las tablas y el administrador puede iniciar sesión

#### Scenario: Volumen ya inicializado
- **WHEN** se vuelve a arrancar
- **THEN** la inicialización termina bien sin duplicar el administrador ni perder datos

### Requirement: Usuario de base de datos de la API (R28NF)
Las réplicas SHALL conectarse con un usuario distinto del dueño del esquema, que crea el servicio `migrate` a partir de `POSTGRES_APP_PASSWORD`.

#### Scenario: Falta la contraseña
- **WHEN** `.env` no define `POSTGRES_APP_PASSWORD`
- **THEN** Compose se detiene con un mensaje que la nombra
