# Proposal

## Why

El bloque 08 (`docs/bloques/08_spa.md`) entrega la SPA desde la que el administrador opera el sistema: hasta ahora todo se hace con Swagger o curl. Además, el pipeline debe empezar a validar el front (R17NF, R22NF).

## What Changes

- Nueva aplicación `frontend/` (Vite + React + TypeScript, React Router, axios, React Hook Form, Zod).
- Inicio y cierre de sesión, token en `localStorage`, interceptor, rutas protegidas y aviso de sesión vencida (R14F–R17F, R43F, R44F).
- Listado de productos con búsqueda, filtros, orden y paginación; formularios de creación y edición validados (R18F–R21F).
- Pantalla de categorías con imagen, con dos imágenes propias incluidas en el repositorio (R45F, S-04).
- Pantalla de generación masiva con barra de avance (R78F).
- El pipeline suma un trabajo para la SPA: instalación, estilo, pruebas, compilación y `npm audit` (R22NF, R17NF).

Fuera de alcance: eliminar productos o editar categorías desde la SPA, pantallas de la fase 2, Nginx e imágenes Docker (bloque 09). El back no cambia.

## Capabilities

### New Capabilities

- `spa-sesion`: acceso del administrador a la SPA, sesión, protección de pantallas y navegación (R14F–R17F, R21F, R43F, R44F).
- `spa-productos`: consulta, creación y edición de productos desde la SPA (R18F–R20F).
- `spa-categorias`: creación y listado de categorías desde la SPA (R45F).
- `spa-carga-masiva`: generación masiva y seguimiento del avance desde la SPA (R78F).

### Modified Capabilities

- `integracion-continua`: el pipeline verifica también la SPA (R17NF, R22NF).

## Impact

Directorio nuevo `frontend/`, `.github/workflows/ci.yml`. Consume la API existente sin cambiar su contrato. Dependencias npm nuevas, solo en `frontend/`.
