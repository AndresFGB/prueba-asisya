# Proposal

## Why

El bloque 09 (`docs/bloques/09_contenedores_y_escalado.md`) exige levantar todo con un comando desde un clon limpio y demostrar que la API escala en varias réplicas. Hoy el compose solo tiene la base de desarrollo.

## What Changes

- `docker-compose.yml` con `db`, `migrate`, `api` y `web` (ARQUITECTURA §4.5); `web` es el único puerto publicado.
- **BREAKING** (desarrollo): el puerto de la base se publica solo con `docker-compose.dev.yml`.
- Imágenes de la API y de la SPA; Nginx con `upstream`, límite de tasa (429) y cabeceras `X-Forwarded-For`, `X-Request-ID`, `X-Upstream`.
- Modo `migrate` de la API: aplica migraciones, crea el administrador y termina.
- La API responde 503 cuando no alcanza la base (R32NF).
- El pipeline construye las imágenes (R21NF).
- `README.md` con el arranque; `docs/` deja explícito el paso de copiar `.env.example` (R14NF).

Fuera de alcance: el README completo (bloque 10), TLS y despliegue en la nube.

## Capabilities

### New Capabilities

- `despliegue-contenedores`: arranque completo con Docker Compose e inicialización automática (R14NF, R15NF).
- `escalado-horizontal`: varias réplicas sin estado detrás de Nginx (R03NF, R04NF).
- `limite-tasa`: límite de peticiones por cliente (R40NF).

### Modified Capabilities

- `robustez-api`: 503 ante caída de la base (R32NF).
- `entorno-local`: la base de desarrollo se publica con el archivo de desarrollo.
- `integracion-continua`: construcción de imágenes (R21NF).

## Impact

`docker-compose.yml`, `docker-compose.dev.yml`, `docker/`, `.dockerignore`, `.env.example`, `Catalog.Api`, `Catalog.Infrastructure`, pruebas, CI, `README.md`, `docs/`.
