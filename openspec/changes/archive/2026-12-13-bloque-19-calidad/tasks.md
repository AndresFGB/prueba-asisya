# Tasks

## 1. Cobertura (R41NF)

- [x] 1.1 Crear `.github/scripts/check_coverage.py`: líneas de `Catalog.Domain` y `Catalog.Application` del XML Cobertura, tabla en consola y en `GITHUB_STEP_SUMMARY`, error bajo el mínimo o si falta un ensamblado
- [x] 1.2 Agregar en `ci.yml` el paso que ejecuta las unitarias con cobertura y llama al script con 70
- [x] 1.3 Comprobar en local que el script pasa con 70 y falla con un mínimo de 99

## 2. Hash (R09NF)

- [x] 2.1 Crear `Security/PasswordHasherTests.cs`: sal (dos hashes distintos), verificación correcta e incorrecta, formato de Identity sin la contraseña dentro
- [x] 2.2 En `LoginTests.Admin_is_seeded_once_and_only_its_hash_is_stored`, verificar el hash guardado

## 3. Caché (R36NF)

- [x] 3.1 Crear `Infrastructure/FakeClock.cs` y permitir pasarlo a `ApiFactory`
- [x] 3.2 Reescribir `Product_detail_is_read_again_after_the_configured_expiration` sin `Task.Delay`

## 4. Documentos

- [x] 4.1 Actualizar `docs/pruebas` (CP-R09NF, CP-R36NF, riesgo del tiempo real y pendientes 4, 5 y 7)
- [x] 4.2 Indicar en el README el mínimo que exige el CI

## 5. Verificación

- [x] 5.1 Back: `dotnet build`, `dotnet test`, `dotnet format --verify-no-changes`
- [x] 5.2 SPA: `npm run lint`, `format:check`, `test`, `build`
