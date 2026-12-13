# Proposal

## Why

El bloque 10 (`docs/bloques/10_readme.md`) exige que una persona ajena ejecute el sistema siguiendo solo el README (R19NF), y el autor pide documentar las pruebas de la entrega 1 según ISO/IEC/IEEE 29119-3.

## What Changes

- README completo: alcance, requisitos previos, arranque, variables, réplicas, rutas del enunciado (R40F), decisiones, escalado en la nube, desarrollo y pruebas.
- `docs/pruebas/`: plan, especificación del diseño (29119-4), casos por requisito e informe de finalización.
- Scripts que hacen repetibles las pruebas de sistema: `frontend/e2e/recorrido.mjs` y `docker/pruebas/verificar-despliegue.sh`.
- Comando `npm run coverage` en la SPA.

Fuera de alcance: corregir los pendientes del informe y publicar el repositorio (lo hace el autor).

## Capabilities

### New Capabilities

- `documentacion-proyecto`: README y documentación de pruebas (R19NF).

### Modified Capabilities

Ninguna.
