# limite-tasa Specification

## Purpose

Evitar que un cliente agote los recursos o pruebe contraseñas por fuerza bruta, con un único límite aunque haya varias réplicas.

## Requirements

### Requirement: Límite de peticiones por cliente
La entrada única SHALL limitar las peticiones a la API por cliente, con un límite más estricto para el inicio de sesión, y responder 429 en formato Problem Details al superarlo. Ambos límites MUST ser configurables (R40NF).

#### Scenario: Fuerza bruta en el inicio de sesión
- **WHEN** un cliente supera el límite del inicio de sesión, con cualquier combinación de mayúsculas o barra final en la ruta
- **THEN** responde 429 hasta que termina el intervalo

#### Scenario: Ráfaga general
- **WHEN** un cliente supera la ráfaga permitida a la API
- **THEN** las peticiones sobrantes responden 429
