# entorno-local Specification

## Purpose

Garantiza que la solución se desarrolla y ejecuta por completo en un equipo local, sin servicios de nube, empezando por la base de datos de desarrollo.

## Requirements

### Requirement: Ejecución sin servicios de nube (R33NF)
La solución MUST NOT depender de servicios de nube en tiempo de ejecución; solo GitHub se usa, para el repositorio y el pipeline (S-14).

#### Scenario: Sin dependencias externas
- **WHEN** se revisan la configuración y las dependencias de ejecución
- **THEN** ninguna apunta a un servicio de nube

#### Scenario: Base de datos sin conexión a internet
- **GIVEN** la imagen de PostgreSQL ya descargada y el equipo sin conexión a internet
- **WHEN** se levanta el servicio de base de datos de desarrollo y se aplica la migración
- **THEN** la base queda disponible con el esquema creado

### Requirement: Base de datos de desarrollo aislada
El servicio de base de datos SHALL persistir sus datos en un volumen. Su puerto MUST publicarse solo con el archivo de desarrollo, y solo en la interfaz local `127.0.0.1`.

#### Scenario: Puerto solo local
- **WHEN** la base se levanta con el archivo de desarrollo
- **THEN** su puerto está publicado en `127.0.0.1` y no en todas las interfaces

#### Scenario: Sistema completo
- **WHEN** se levanta el sistema sin el archivo de desarrollo
- **THEN** la base no publica ningún puerto

#### Scenario: Datos persistentes
- **GIVEN** datos insertados en la base de desarrollo
- **WHEN** se detiene y se vuelve a levantar el servicio
- **THEN** los datos siguen presentes

#### Scenario: Servicio sano
- **WHEN** el servicio de base de datos termina de arrancar
- **THEN** su verificación de salud reporta que acepta conexiones
