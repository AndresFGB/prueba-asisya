# Diseño: bloque 02, integración continua

## Context

Ver `proposal.md` (Why). La solución (`Catalog.sln`) usa .NET 10 fijado en `global.json` (10.0.405, `rollForward: latestFeature`), versiones centralizadas en `Directory.Packages.props` y `TreatWarningsAsErrors` con `EnforceCodeStyleInBuild` en `Directory.Build.props`. Las pruebas de integración usan Testcontainers.PostgreSql, que necesita Docker. El repositorio aún no tiene remoto configurado.

## Goals / Non-Goals

**Goals:**
- Un solo workflow (`ci.yml`) que falle ante cualquier error de compilación, prueba, estilo o dependencia vulnerable grave del back.
- Comandos idénticos a los que el autor corre en local (definición de terminado).

**Non-Goals:**
- SPA (compilación, ESLint, `npm audit`): bloque 08. Imágenes Docker: bloque 09. Umbral de cobertura (R41NF, S-08): no pertenece a este bloque.
- Publicación de artefactos, despliegues o caché de imágenes.

## Decisions

- **D1. Un trabajo `backend` en `ubuntu-latest`.** Los runners Linux traen Docker, que Testcontainers usa sin configuración extra. Alternativa: servicio `postgres` del workflow; se descarta porque las pruebas ya gestionan su contenedor y así el pipeline corre igual que en local. El bloque 08 agregará un trabajo `frontend` en paralelo.
- **D2. SDK desde `global.json`.** `actions/setup-dotnet` con `global-json-file: global.json`, para que local y CI usen la misma versión (AD-02). Alternativa: fijar `dotnet-version` en el YAML; duplicaría la versión.
- **D3. Pasos separados y en orden:** `restore` → `build --no-restore -c Release` → `test --no-build -c Release` → `format --verify-no-changes --no-restore` → dependencias vulnerables. Pasos separados para que la pestaña Actions muestre cuál falló. Estilo y dependencias llevan `if: !cancelled() && steps.restore.outcome == 'success'` para ejecutarse aunque fallen la compilación o las pruebas, siempre que la restauración haya funcionado.
- **D4. Dependencias con salida JSON y un script Python.** `dotnet list package --vulnerable` termina con código 0 aunque encuentre vulnerabilidades, así que se pide `--format json` y `.github/scripts/check_vulnerable.py` recorre paquetes directos y transitivos; si hay alguno con severidad `High` o `Critical`, lo anota como error y termina con código 1. Las moderadas y bajas no fallan (R10NF solo exige altas y críticas). Python viene en los runners Ubuntu y en la máquina del autor, lo que permite probar el filtro en local. Alternativas: `jq` (no está en la máquina del autor) o buscar texto en la salida legible (frágil ante cambios de formato).
- **D5. Disparadores `push` y `pull_request` sin filtro de ramas**, como pide R17NF, más `concurrency` por rama para cancelar ejecuciones viejas y `permissions: contents: read` (mínimo privilegio).
- **D6. Variables `DOTNET_NOLOGO` y `DOTNET_CLI_TELEMETRY_OPTOUT`** para una salida limpia. Sin caché de NuGet: la caché de `actions/setup-dotnet` exige `packages.lock.json`, que el proyecto no usa, y agregarlo queda fuera de alcance.

## Risks / Trade-offs

- [Sin remoto todavía, el criterio de R17NF (ejecución verde en Actions) no se puede comprobar en local] → se validan en local los mismos comandos del workflow y la sintaxis del YAML; la ejecución verde se confirma con el primer push.
- [Una vulnerabilidad nueva publicada en NuGet puede poner rojo un commit sin cambios] → es el comportamiento buscado (R10NF); se corrige subiendo la versión en `Directory.Packages.props`.
- [Testcontainers descarga la imagen de PostgreSQL en cada ejecución, unos segundos más] → aceptado para la entrega 1.
