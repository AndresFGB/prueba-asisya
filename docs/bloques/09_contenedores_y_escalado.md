# Bloque 09 — Contenedores, Nginx y escalado horizontal

> Se usa junto con `00_CONTEXTO.md`. **Implementa solo los requisitos de este bloque.** Prerrequisito: Bloques 01 a 08.

## Valor que entrega

Todo se levanta con un solo comando desde un clon limpio y la API escala a varias réplicas.

## Requisitos del bloque

R14NF, R15NF, R03NF, R04NF, R40NF, R32NF, R21NF

## Decisiones ya tomadas

- Servicios del compose: `db` (PostgreSQL con volumen y healthcheck `pg_isready`), `migrate` (se ejecuta una vez: aplica las migraciones y crea el administrador si no existe), `api` (arranca cuando `migrate` terminó bien) y `web` (Nginx con la SPA, único puerto publicado).
- Nginx sirve la SPA y reenvía `/api` a `upstream api_backend { server api:8080 max_fails=3 fail_timeout=10s; }`. La API usa `UsePathBase("/api")` y `UseForwardedHeaders`.
- Límite de tasa en Nginx con `limit_req_zone`: uno general y otro más estricto para el inicio de sesión, con respuesta 429 (R40NF). Además `client_max_body_size` y las cabeceras `X-Forwarded-For`, `X-Request-ID` y `X-Upstream`.
- Escalar: `docker compose up -d --scale api=3` y luego `docker compose restart web`, porque Nginx resuelve el nombre `api` al arrancar.
- Si la base de datos cae, `GET /health` y el listado responden 503 y se recuperan solos cuando vuelve (R32NF).
- Agrega al pipeline la construcción de las imágenes de la API y de la SPA (R21NF).

## Requisitos

### R14NF — Despliegue repetible con docker-compose

- **Tipo:** No funcional · **Prioridad:** Alta
- **Descripción:** El comando `docker compose up` debe levantar la base de datos, la API y la SPA sin pasos manuales adicionales.
- **Razón:** La prueba exige Dockerfile y docker-compose.yml (§7). ISO/IEC 25010: Flexibilidad (instalabilidad); ISO/IEC/IEEE 32675.
- **Criterio de aceptación:** Desde un clon limpio, tras ejecutar el comando, la SPA carga en el navegador y la documentación de la API responde 200.

### R15NF — Base de datos creada e inicializada automáticamente

- **Tipo:** No funcional · **Prioridad:** Alta
- **Descripción:** En el primer arranque el sistema debe crear el esquema de la base de datos y el usuario administrador, sin pasos manuales.
- **Razón:** La prueba exige crear e inicializar la base de datos relacional (§2). ISO/IEC 25010: Flexibilidad (instalabilidad).
- **Criterio de aceptación:** Con un volumen de datos vacío, tras el arranque existen las tablas y el administrador puede iniciar sesión.

### R03NF — Escalado horizontal demostrable

- **Tipo:** No funcional · **Prioridad:** Media
- **Descripción:** La API debe poder ejecutarse con varias réplicas detrás de un balanceador local, sin cambios de código.
- **Razón:** El enunciado pide demostrar cómo escalar horizontalmente (§4). Se demuestra en local, porque la solución no usa nube (R33NF), y la estrategia en la nube se describe en el README (R19NF). No se promete un número de usuarios. ISO/IEC 25010: Flexibilidad (escalabilidad).
- **Criterio de aceptación:** Con `docker compose up --scale api=2` y Nginx delante, 100 peticiones alternadas responden sin errores y los registros muestran que ambas réplicas atendieron.

### R04NF — API sin estado

- **Tipo:** No funcional · **Prioridad:** Media
- **Descripción:** Ninguna petición debe depender de la memoria local de una réplica; la autenticación se valida solo con el contenido del token.
- **Razón:** Condición para escalar horizontalmente (§4). ISO/IEC 25010: Flexibilidad (escalabilidad).
- **Criterio de aceptación:** Un token emitido por una réplica es aceptado por otra, y las peticiones alternadas entre 2 réplicas no fallan.

### R40NF — Límite de tasa de peticiones

- **Tipo:** No funcional · **Prioridad:** Media
- **Descripción:** La API debe limitar la cantidad de peticiones por cliente en un intervalo, con un límite más estricto para el inicio de sesión.
- **Razón:** Evita que un cliente agote los recursos o pruebe contraseñas por fuerza bruta. Se aplica en Nginx, para que el límite sea uno solo aunque haya varias réplicas. Base: OWASP API Security Top 10, API4: consumo de recursos sin restricción [16].
- **Criterio de aceptación:** Al superar el límite configurado, las peticiones siguientes responden 429 hasta que termina el intervalo.

### R32NF — Degradación controlada ante caída de la base de datos

- **Tipo:** No funcional · **Prioridad:** Media
- **Descripción:** Si la base de datos deja de estar disponible, la API debe responder 503 sin caerse, y volver a funcionar sin reiniciarse cuando la base de datos regrese.
- **Razón:** Concreta el «robusta» del enunciado. ISO/IEC 25010: Fiabilidad (tolerancia a fallos y recuperabilidad).
- **Criterio de aceptación:** Al detener el contenedor de la base de datos, `GET /health` y el listado responden 503; al levantarlo, responden 200 sin reiniciar la API.

### R21NF — Construcción de las imágenes Docker en el pipeline

- **Tipo:** No funcional · **Prioridad:** Baja
- **Descripción:** El pipeline debe construir las imágenes Docker de la API y de la SPA.
- **Razón:** El enunciado lo menciona como opcional; detecta un Dockerfile roto antes de la entrega. ISO/IEC/IEEE 32675 [8].
- **Criterio de aceptación:** El paso de construcción de imágenes aparece en verde en la pestaña Actions.

## Terminado cuando

1. Se cumple el criterio de aceptación de cada requisito de este bloque.
2. El código nuevo tiene sus pruebas unitarias, con dobles de prueba en lugar de dependencias externas.
3. Se cumple la definición de terminado de `00_CONTEXTO.md`.
