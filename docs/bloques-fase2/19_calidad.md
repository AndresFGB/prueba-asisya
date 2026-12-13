# Bloque 19 — Cobertura mínima de pruebas

> Se usa junto con `00_CONTEXTO.md`. El código de `main` (entrega 1) es la base: respeta sus patrones. El back está en `backend/` y la SPA en `frontend/`. `docs/SRS.md` es la fuente de verdad. **Implementa solo los requisitos de este bloque.**

## Valor que entrega

Se garantiza en el CI la cobertura mínima de las capas de negocio.

## Requisitos del bloque

R41NF

## Decisiones ya tomadas

- Incluir las mejoras pendientes de docs/pruebas (prueba del hash con sal, caché con reloj falso).

## Requisitos

### R41NF — Cobertura mínima de pruebas unitarias

- **Tipo:** No funcional · **Prioridad:** Media
- **Descripción:** Las pruebas unitarias deben cubrir al menos el 70 % de las líneas de Dominio y Aplicación.
- **Razón:** El enunciado no fija una cobertura; el 70 % es una meta del equipo (S-08). ISO/IEC 25010: Mantenibilidad (capacidad de ser probado).
- **Criterio de aceptación:** El reporte de cobertura del pipeline muestra 70 % o más en Dominio y Aplicación.

## Supuestos que aplican

- **S-08:** Cobertura mínima de pruebas unitarias: 70 % en Dominio y Aplicación.

## Terminado cuando

1. Se cumple el criterio de aceptación de cada requisito del bloque.
2. El código nuevo tiene sus pruebas.
3. Build, pruebas y formato en verde, back y SPA.
