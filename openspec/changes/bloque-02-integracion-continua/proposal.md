# Propuesta: bloque 02, integración continua

## Why

El bloque 01 dejó la solución compilando con su arquitectura y su modelo de datos, pero nada impide que un push la rompa. Un pipeline de GitHub Actions que compile, pruebe, revise el estilo y las dependencias del back protege todo lo que se construye en los bloques siguientes (R17NF, R11NF, R10NF).

## What Changes

- Nuevo workflow `.github/workflows/ci.yml`, disparado en cada push y pull request, con un trabajo para el back en un runner Linux: restaurar, compilar, `dotnet test` (unitarias e integración con Testcontainers sobre el Docker del runner), `dotnet format --verify-no-changes` y `dotnet list package --vulnerable --include-transitive`.
- El paso de dependencias falla si el informe trae algún hallazgo de severidad alta o crítica (el comando por sí solo termina con código 0 aunque encuentre vulnerabilidades).
- Fuera de alcance, según `docs/bloques/02_integracion_continua.md`: compilación, ESLint (R22NF) y `npm audit` de la SPA (bloque 08) y construcción de imágenes Docker (R21NF, bloque 09). R17NF y R10NF quedan cubiertos en su parte del back; la parte de la SPA llega en el bloque 08.

## Capabilities

### New Capabilities

- `integracion-continua`: verificación automática de cada push y pull request (compilación, pruebas, estilo y dependencias vulnerables del back).

### Modified Capabilities

(ninguna)

## Impact

- Archivos nuevos: `.github/workflows/ci.yml`.
- Sin cambios en los proyectos de `src/` ni `tests/`, ni dependencias nuevas.
- Depende de GitHub Actions (D-02) y del SDK fijado en `global.json` (AD-02).
