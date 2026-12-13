# Tasks

Cada grupo termina con `dotnet build` (0 advertencias), `dotnet test` y `dotnet format --verify-no-changes` en verde.

## 1. API

- [x] 1.1 `backend/src/Catalog.Infrastructure/Persistence/DatabaseFailures.cs`, `backend/src/Catalog.Api/Errors/DatabaseUnavailableHandler.cs`, `Program.cs`. Criterio: con la base detenida, listado, login y salud responden 503. Requisito: R32NF.
- [x] 1.2 `backend/tests/Catalog.IntegrationTests/Catalog/DatabaseOutageTests.cs`: contenedor propio que se detiene. Criterio: comprueba los tres 503 como Problem Details. Requisito: R32NF.
- [x] 1.3 `backend/src/Catalog.Api/Database/DatabaseInitializer.cs`, `Program.cs`: argumento `migrate`. Criterio: migra, siembra y termina con código 0. Requisito: R15NF.
- [x] 1.4 `backend/tests/Catalog.IntegrationTests/Schema/DatabaseInitializerTests.cs`. Criterio: sobre una base vacía crea las tablas y un solo administrador aunque se ejecute dos veces. Requisito: R15NF.
- [x] 1.5 `Program.cs`, `ForwardedHeadersTests.cs`: `ForwardedHeaders:TrustAllProxies`. Criterio: activado vacía las listas de proxies conocidos; por defecto no. Requisito: R03NF.

## 2. Contenedores

- [x] 2.1 `docker/api.Dockerfile`, `.dockerignore`. Criterio: la imagen se construye, corre sin root y no contiene `.env`. Requisito: R14NF.
- [x] 2.2 `docker/web.Dockerfile`, `docker/nginx/default.conf.template`: SPA, `upstream`, cabeceras, límites y 429. Criterio: `nginx -t` correcto. Requisito: R14NF, R40NF, R03NF.
- [x] 2.3 `docker-compose.yml`, `docker-compose.dev.yml`, `.env.example`. Criterio: `docker compose config` publica solo el puerto web, y el archivo de desarrollo añade el de la base. Requisito: R14NF, R15NF.
- [x] 2.4 `.github/workflows/ci.yml`: trabajo que construye las imágenes. Criterio: copia `.env.example` y ejecuta `docker compose build`. Requisito: R21NF.

## 3. Documentación

- [x] 3.1 `README.md`: arranque con `cp` y `Copy-Item`, los tres valores que cambiar, escalado y desarrollo. Criterio: los comandos funcionan tal como están escritos. Requisito: R14NF.
- [x] 3.2 `docs/SRS.md` (0.8), `docs/ARQUITECTURA.md` §4.5: paso de `.env` y archivo de desarrollo. Criterio: coinciden con lo implementado. Requisito: R14NF.

## 4. Prueba desde cero

- [x] 4.1 En un proyecto de compose aparte, `up --build` con volumen vacío. Criterio: SPA y Swagger 200 y login correcto. Requisito: R14NF, R15NF.
- [x] 4.2 Escalar a 3 réplicas y reiniciar `web`. Criterio: 100 peticiones sin errores repartidas en 3 `X-Upstream`, con un mismo token. Requisito: R03NF, R04NF.
- [x] 4.3 Superar los límites. Criterio: 429 en login y en una ráfaga general. Requisito: R40NF.
- [x] 4.4 Detener y levantar `db`. Criterio: 503 y luego 200 sin reiniciar `api`. Requisito: R32NF.
- [x] 4.5 SPA en el navegador a través de Nginx. Criterio: login, categorías, producto y generación masiva completados. Requisito: R14NF.

## Workflow follow-up

- Comprobar en GitHub Actions que las imágenes se construyen (R21NF).
