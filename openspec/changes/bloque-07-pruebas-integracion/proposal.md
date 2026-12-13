# Proposal

## Why

El enunciado exige pruebas unitarias con dobles y al menos una prueba de integración del flujo principal (§6). El flujo está cubierto por partes en varias clases, pero ninguna prueba lo recorre entero, y nada impide agregar un servicio de Aplicación sin pruebas. El bloque 07 (docs/bloques/07_pruebas_integracion.md) cierra ambos huecos.

## What Changes

- Una prueba de integración que recorre iniciar sesión, crear categoría, crear producto y consultarlo sobre PostgreSQL en contenedor (R16NF).
- Una prueba que falla si un servicio de Aplicación no tiene clase de pruebas con al menos un caso (R12NF).
- R20NF ya está especificado y vigilado (`arquitectura-solucion`); aquí solo se verifica que las unitarias corren sin Docker.

Sin cambios en el código de producción ni en el pipeline: `.github/workflows/ci.yml` ya ejecuta toda la solución en cada push y pull request.

## Capabilities

### New Capabilities
- `pruebas-automatizadas`: la prueba del flujo principal y la presencia de pruebas unitarias por servicio.

### Modified Capabilities

Ninguna.

## Impact

Solo proyectos de prueba: `Catalog.IntegrationTests` y `Catalog.UnitTests`. Sin paquetes nuevos.
