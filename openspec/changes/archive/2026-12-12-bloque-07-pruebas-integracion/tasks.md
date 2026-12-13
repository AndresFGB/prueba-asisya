# Tasks

Comandos de .NET desde `backend/`. Cada grupo termina con `dotnet build` (0 advertencias), `dotnet test` y `dotnet format --verify-no-changes` en verde.

## 1. Flujo principal

- [x] 1.1 Crear `backend/tests/Catalog.IntegrationTests/Catalog/MainFlowTests.cs`: clase que hereda de `ApiTest`, con una sola prueba que, por HTTP, inicia sesión, crea una categoría con imagen, crea un producto en ella y lo consulta sin token por su `Location`. Criterio: comprueba 201, 201 y 200, y que la consulta devuelve nombre, precio, existencias, nombre e imagen de la categoría; pasa con solo Docker (R16NF).

## 2. Pruebas unitarias por servicio

- [x] 2.1 Crear `backend/tests/Catalog.UnitTests/Architecture/ApplicationServiceCoverageTests.cs`: `[Theory]` con un caso por cada clase pública no abstracta de `Catalog.Application` terminada en `Service`, `Seeder`, `Processor` o `Generator`, que exige la clase `<Nombre>Tests` con al menos un `[Fact]` o `[Theory]`. Criterio: pasa con los servicios actuales y falla si falta la clase de pruebas de uno (R12NF).

## 3. Cierre

- [x] 3.1 Ejecutar `dotnet test tests/Catalog.UnitTests` con `DOCKER_HOST` apuntando a un puerto cerrado. Criterio: pasa completo, sin Docker ni cadena de conexión (R20NF).
- [x] 3.2 Correr `dotnet build`, `dotnet test`, `dotnet format --verify-no-changes` y `openspec validate bloque-07-pruebas-integracion --strict`. Criterio: los cuatro terminan sin errores (definición de terminado).

## Workflow follow-up

- R16NF y R12NF, parte del pipeline: comprobar en GitHub Actions que la ejecución queda en verde al subir la rama.
