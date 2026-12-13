# escalado-horizontal Specification

## Purpose

Permitir que la API se ejecute en varias réplicas detrás de un balanceador local, sin cambios de código ni estado compartido en memoria.

## Requirements

### Requirement: Réplicas detrás de Nginx
La API SHALL ejecutarse en varias réplicas detrás de Nginx, y cada respuesta MUST identificar en `X-Upstream` la réplica que la atendió (R03NF).

#### Scenario: Tres réplicas
- **WHEN** se escala a 3 réplicas y se envían 100 peticiones
- **THEN** todas responden sin errores y las tres réplicas aparecen en los registros

### Requirement: Autenticación sin estado
Cualquier réplica SHALL aceptar un token emitido por otra (R04NF).

#### Scenario: Token de otra réplica
- **WHEN** se inicia sesión en una réplica y se usa el token en peticiones repartidas
- **THEN** ninguna responde 401
