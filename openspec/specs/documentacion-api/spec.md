# documentacion-api Specification

## Purpose

Publica el contrato de la API para que clientes y procesos internos sepan cómo consumirla.

## Requirements

### Requirement: Documentación OpenAPI (R41F)
La API SHALL publicar, sin token y en cualquier entorno, su especificación en `/api/openapi/v1.json` y una interfaz Swagger en `/api/swagger`, con cada ruta implementada, sus parámetros, sus respuestas y cuáles exigen token.

#### Scenario: Especificación
- **WHEN** se consulta la especificación
- **THEN** responde 200 con las rutas implementadas y sus códigos de respuesta

#### Scenario: Rutas con token
- **WHEN** se revisa una operación protegida y una pública
- **THEN** solo la protegida declara el esquema de seguridad y la respuesta 401

#### Scenario: Interfaz interactiva
- **WHEN** se abre `/api/swagger/index.html`
- **THEN** responde 200
