# Tareas: bloque 02, integración continua

## 1. Workflow de integración continua

- [x] 1.1 Crear `.github/workflows/ci.yml` con disparadores `push` y `pull_request`, `permissions: contents: read`, `concurrency` por rama y un trabajo `backend` en `ubuntu-latest` que use `actions/checkout` y `actions/setup-dotnet` con `global-json-file` (D1, D2, D5); verificar que el YAML parsea sin errores
- [x] 1.2 Agregar los pasos `dotnet restore`, `dotnet build --no-restore -c Release` y `dotnet test --no-build -c Release` sobre `Catalog.sln` (R17NF, D3); verificar en local que los tres comandos terminan con código 0 y que las pruebas de integración corren con Docker
- [x] 1.3 Agregar el paso `dotnet format Catalog.sln --verify-no-changes --no-restore` (R11NF); verificar en local que termina sin diferencias
- [x] 1.4 Agregar el paso de dependencias con `dotnet list package --vulnerable --include-transitive --format json` y el script `.github/scripts/check_vulnerable.py`, que falla ante severidad High o Critical (R10NF, D4); verificar en local el comando y el filtro con el informe real (0 hallazgos) y con un informe de ejemplo que trae un hallazgo High (debe fallar)

## 2. Verificación final

- [x] 2.1 Correr la definición de terminado completa (`dotnet build`, `dotnet test`, `dotnet format --verify-no-changes`) y `openspec validate bloque-02-integracion-continua`; verificar que todo termina sin errores

## Workflow follow-up

- Hacer push al remoto y confirmar en la pestaña Actions la ejecución en verde del último commit (criterio de aceptación de R17NF).
- Archivar el cambio.
