# Design

## Context

ARQUITECTURA §4.5 fija los servicios, el orden de arranque y Nginx. La API ya usa `UsePathBase("/api")` y `UseForwardedHeaders`, pero solo confía en proxies de loopback y siembra el administrador al arrancar sin migrar.

## Goals / Non-Goals

**Goals:** arranque completo y escalado demostrables en local.
**Non-Goals:** TLS, orquestadores, README completo.

## Decisions

- **`migrate`** es la imagen de la API con el argumento `migrate`: migra, siembra y sale, sin abrir puertos. Alternativa: paquete de migraciones de EF, que no crea el administrador. La siembra al arrancar la API se conserva para desarrollo.
- **503**: un `IExceptionHandler` reconoce fallos de conexión (Npgsql transitorio, `SocketException`, estados 08, 57P y 53300). Un error de datos sigue siendo 500.
- **Proxy de confianza**: `ForwardedHeaders:TrustAllProxies=true` solo en compose, donde la API no publica puerto. Nginx sobrescribe `X-Forwarded-For`.
- **Límite de tasa**: plantilla de Nginx con `RATE_LIMIT_GENERAL` (20r/s) y `RATE_LIMIT_LOGIN` (5r/m). General `burst=40 delay=20`: un uso normal se frena antes de rechazarse; el login, `burst=4 nodelay`. La ruta del login se compara sin distinguir mayúsculas y con barra final, como la enruta ASP.NET Core.
- **Puertos**: solo `web`, en `127.0.0.1:${WEB_PORT:-8080}`. El de la base pasa a `docker-compose.dev.yml`.
- **Secretos**: el compose los toma de `.env` y falla con un mensaje si faltan (R08NF).
- **Salud**: `api` tiene healthcheck sobre `/api/health` para que `web` arranque con las réplicas ya atendiendo y Nginx resuelva todas.

## Risks / Trade-offs

- [Caché por réplica: tras un cambio, otra réplica puede servir el dato anterior hasta 30 s] → aceptado en AD-08.
- [Nginx resuelve `api` al arrancar] → reiniciar `web` tras escalar.
- [Los valores de ejemplo de `.env` permiten arrancar] → el README indica cambiar los tres secretos.
