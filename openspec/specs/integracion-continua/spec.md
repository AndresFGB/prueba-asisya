# integracion-continua Specification

## Purpose

Verificar automáticamente, en cada push y pull request, que el back compila, pasa sus pruebas, cumple el estilo y no arrastra dependencias con vulnerabilidades altas o críticas.

## Requirements

### Requirement: Pipeline en cada push y pull request
El repositorio SHALL tener un pipeline en `.github/workflows` que se ejecute en cada push y en cada pull request, y que restaure, compile y pruebe el back con el SDK fijado en `global.json` (R17NF).

#### Scenario: Push con el back sano
- **WHEN** se hace push de un commit que compila y cuyas pruebas pasan
- **THEN** la ejecución del pipeline para ese commit termina en verde en la pestaña Actions

#### Scenario: Pull request
- **WHEN** se abre o actualiza un pull request
- **THEN** el pipeline se ejecuta sobre el pull request

#### Scenario: Prueba fallida
- **WHEN** un commit hace fallar cualquier prueba unitaria o de integración
- **THEN** la ejecución del pipeline termina en rojo

### Requirement: Pruebas de integración en el pipeline
El pipeline SHALL ejecutar las pruebas de integración contra un PostgreSQL real levantado con contenedores, sin depender de una base de datos instalada en el runner.

#### Scenario: Integración con Docker del runner
- **WHEN** el pipeline ejecuta `dotnet test`
- **THEN** las pruebas de integración levantan su PostgreSQL en contenedor y se ejecutan junto con las unitarias

### Requirement: Estilo del back verificado
El pipeline SHALL ejecutar `dotnet format --verify-no-changes` y fallar si el código no cumple las reglas de formato del proyecto (R11NF).

#### Scenario: Código con formato correcto
- **WHEN** el código cumple las reglas de `.editorconfig`
- **THEN** el paso de estilo termina sin diferencias

#### Scenario: Código mal formateado
- **WHEN** un commit introduce código que `dotnet format` cambiaría
- **THEN** el paso de estilo falla y la ejecución termina en rojo

### Requirement: Dependencias sin vulnerabilidades altas o críticas
El pipeline SHALL ejecutar `dotnet list package --vulnerable --include-transitive` y fallar si reporta algún paquete, directo o transitivo, con vulnerabilidad de severidad alta o crítica (R10NF).

#### Scenario: Sin hallazgos graves
- **WHEN** el informe no trae vulnerabilidades altas ni críticas
- **THEN** el paso de dependencias termina en verde

#### Scenario: Hallazgo alto o crítico
- **WHEN** el informe trae un paquete con severidad High o Critical
- **THEN** el paso de dependencias lista el hallazgo y la ejecución termina en rojo

### Requirement: SPA verificada en el pipeline
El pipeline SHALL compilar la SPA, verificar su estilo, ejecutar sus pruebas y ejecutar `npm audit`, y fallar si alguno de esos pasos falla o si hay vulnerabilidades altas o críticas (R17NF, R22NF).

#### Scenario: SPA sana
- **WHEN** se hace push de una SPA que compila, pasa sus pruebas y cumple el estilo
- **THEN** el trabajo de la SPA termina en verde

#### Scenario: Error de estilo
- **WHEN** un commit introduce un error de ESLint
- **THEN** la ejecución del pipeline termina en rojo

### Requirement: Imágenes construidas en el pipeline
El pipeline SHALL construir las imágenes Docker de la API y de la SPA y fallar si alguna no se construye (R21NF).

#### Scenario: Dockerfile roto
- **WHEN** un commit rompe la construcción de una imagen
- **THEN** la ejecución del pipeline termina en rojo
