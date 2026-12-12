# Tareas — Bloque 01: Base del sistema y modelo de datos

Cada tarea indica **Archivos**, **Criterio de aceptación** y **Respaldo** (requisito o supuesto del SRS y decisión de diseño). Además del criterio propio, toda tarea cumple la definición de terminado de `docs/bloques/00_CONTEXTO.md`.

> **Docker:** el `dotnet test` completo requiere **Docker Desktop encendido**, porque `Catalog.IntegrationTests` usa Testcontainers (tareas 3.7 a 3.9). `Catalog.UnitTests` corre sin Docker (R20NF): `dotnet test tests/Catalog.UnitTests`.

## 0. Documentación (hecha durante la planificación)

- [x] 0.1 Corregir `docs/` para que coincida con las decisiones de este cambio, con su anotación en la fila 0.5 del historial del SRS
  - **Archivos:** `docs/SRS.md` (ED-01, diagrama de clases, R01I y R04F en versión 0.5, R08NF en 0.5, S-19, historial 0.5), `docs/ARQUITECTURA.md` (diagrama ER y vista de seguridad), `docs/bloques/00_CONTEXTO.md`, `01_base_y_datos.md`, `03_seguridad.md`, `04_catalogo.md`.
  - **Criterio de aceptación:** ninguna aparición de `UnitPrice`, `UnitsInStock`, `UnitsOnOrder`, `ReorderLevel` o `Discontinued` de Products en `docs/` los presenta como obligatorios en la base de datos; R08NF admite User Secrets en desarrollo en todos los documentos que lo citan.
  - **Respaldo:** S-19, R01I, R04F, R08NF; regla "docs/ es la fuente de verdad" de `openspec/config.yaml`.

## 1. Solución y capas

- [x] 1.1 Crear la solución .NET 10 con los seis proyectos, o reutilizar la existente, y verificar que compila con el SDK 10
  - **Paso previo:** buscar `Catalog.sln` o `Catalog.slnx` en el repositorio (por ejemplo, una creada con Visual Studio). Si existe, se reutiliza en su formato y solo se agregan los proyectos que falten. Si no existe, se crea con `dotnet new sln --name Catalog --format sln`.
  - **Archivos:** `Catalog.sln` (o la solución existente), `Directory.Build.props` (`net10.0`, `Nullable`, `ImplicitUsings`, `TreatWarningsAsErrors`, `EnforceCodeStyleInBuild`), `src/Catalog.Domain/Catalog.Domain.csproj`, `src/Catalog.Application/Catalog.Application.csproj`, `src/Catalog.Infrastructure/Catalog.Infrastructure.csproj` (classlib), `src/Catalog.Api/Catalog.Api.csproj` (`webapi --use-controllers`, sin el controlador de ejemplo), `tests/Catalog.UnitTests/Catalog.UnitTests.csproj`, `tests/Catalog.IntegrationTests/Catalog.IntegrationTests.csproj` (xunit). Se eliminan los `Class1.cs`/`UnitTest1.cs` de plantilla.
  - **Criterio de aceptación:** hay exactamente una solución `Catalog` en el repositorio; desde la raíz, `dotnet --version` devuelve 10.0.x pese a estar instalado el SDK 11; `dotnet sln list` muestra los seis proyectos; `dotnet build` termina con 0 errores y 0 advertencias; ningún `.csproj` declara un `TargetFramework` distinto de `net10.0` (lo hereda de `Directory.Build.props`).
  - **Respaldo:** R18NF, R13NF; AD-01, AD-02; diseño D1, D2.

- [x] 1.2 Agregar las referencias entre proyectos según la tabla de capas y verificar que no hay otras
  - **Archivos:** los seis `.csproj` (solo elementos `ProjectReference`).
  - **Criterio de aceptación:** Domain no tiene referencias; Application → Domain; Infrastructure → Application, Domain; Api → Application, Infrastructure; UnitTests → Application, Domain; IntegrationTests → Api. `dotnet list <proyecto> reference` lo confirma para cada uno y `dotnet build` pasa.
  - **Respaldo:** R13NF; AD-01.

- [x] 1.3 Centralizar versiones de paquetes y reglas de estilo, y verificar que `dotnet format` no reporta cambios
  - **Archivos:** `Directory.Packages.props` (`ManagePackageVersionsCentrally=true`; xUnit, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`, Moq, `coverlet.collector`), `.editorconfig`, `.csproj` de prueba sin atributo `Version` en sus `PackageReference`.
  - **Criterio de aceptación:** ningún `.csproj` lleva versiones de paquetes; todo paquete de Microsoft o Npgsql en `Directory.Packages.props` es 10.x; `dotnet restore`, `dotnet build` y `dotnet format --verify-no-changes` terminan con éxito.
  - **Respaldo:** R18NF (stack fijo en 10.x); definición de terminado; diseño D2.

- [x] 1.4 Escribir la prueba de arquitectura y verificar que falla ante una referencia prohibida
  - **Archivos:** `tests/Catalog.UnitTests/Architecture/LayerDependencyTests.cs`, `tests/Catalog.UnitTests/Architecture/SolutionPaths.cs` (localiza la raíz buscando `Catalog.sln` o `Catalog.slnx`).
  - **Criterio de aceptación:** (a) por reflexión, Domain no referencia ningún ensamblado `Catalog.*` ni `Microsoft.EntityFrameworkCore*`, y Application solo referencia `Catalog.Domain` entre los `Catalog.*` y ningún `Microsoft.EntityFrameworkCore*`; (b) los `ProjectReference` de los seis `.csproj` coinciden exactamente con la tabla de capas; (c) `Catalog.UnitTests.csproj` no referencia `Testcontainers*` ni `Npgsql*`. `dotnet test tests/Catalog.UnitTests` pasa con Docker detenido; al agregar temporalmente una referencia prohibida la prueba falla nombrando la dependencia (se revierte después). *Nota de implementación:* Domain → Application crea un ciclo y falla ya al compilar, así que la verificación se hizo con Api → Domain: «Catalog.Api referencia proyectos no permitidos: Catalog.Domain».
  - **Respaldo:** R13NF (criterio: "prueba de arquitectura automatizada"), R20NF; diseño D3.

## 2. Entorno local

- [x] 2.1 Crear el servicio `db` de PostgreSQL para desarrollo y verificar puerto local, salud y persistencia
  - **Archivos:** `docker-compose.yml` (solo servicio `db`, `postgres:18-alpine`, volumen `pgdata` en `/var/lib/postgresql`, puerto `127.0.0.1:${POSTGRES_PORT:-5432}:5432`, healthcheck `pg_isready`), `.env.example` (`POSTGRES_USER`, `POSTGRES_PASSWORD`, `POSTGRES_DB`, `POSTGRES_PORT`, `ConnectionStrings__Catalog`, todos con valores de ejemplo no reales).
  - **Criterio de aceptación:** con `.env` copiado del ejemplo, `docker compose up -d db` deja el servicio en estado `healthy`; `docker compose port db 5432` muestra `127.0.0.1:...`; una tabla de prueba creada con `psql` sigue existiendo tras `docker compose down` y `up` (sin `-v`); `.env` no aparece en `git status`.
  - **Respaldo:** R33NF, S-14; R08NF (secretos fuera del repo, citado por la arquitectura); diseño D10.

- [x] 2.2 Agregar la herramienta local `dotnet-ef` 10.x y verificar que se restaura
  - **Archivos:** `.config/dotnet-tools.json`.
  - **Criterio de aceptación:** `dotnet tool restore` instala `dotnet-ef` y `dotnet ef --version` devuelve 10.x.
  - **Respaldo:** R18NF; diseño D11.

## 3. Modelo de datos

- [x] 3.1 Crear las entidades `Product`, `Category` y `Supplier` en Domain y verificar que no dependen de EF Core
  - **Archivos:** `src/Catalog.Domain/Entities/Product.cs`, `Category.cs`, `Supplier.cs`.
  - **Criterio de aceptación:** propiedades y tipos de las tablas ED-01, ED-02 y ED-07 (sin `BulkLoadId`, que es del bloque 06); navegaciones `Product.Category`, `Product.Supplier`, `Category.Products`, `Supplier.Products`; en `Product`, solo `ProductName` es no anulable (`string`); `UnitPrice` es `decimal?`, `UnitsInStock`, `UnitsOnOrder` y `ReorderLevel` son `short?`, y `Discontinued` es `bool?`, sin inicializar en la entidad (el valor por defecto lo pone la base); ningún atributo de datos. La prueba de arquitectura de 1.4 sigue pasando.
  - **Respaldo:** R01I, R02I, R11I; S-19; diseño D7.

- [x] 3.2 Crear `CatalogDbContext` con Npgsql, su registro, User Secrets y la fábrica de diseño, y verificar las fuentes de la cadena de conexión
  - **Archivos:** `Directory.Packages.props` (`Microsoft.EntityFrameworkCore` 10.x, `Microsoft.EntityFrameworkCore.Design` 10.x, `Npgsql.EntityFrameworkCore.PostgreSQL` 10.x, `Microsoft.Extensions.Configuration.UserSecrets` 10.x para la fábrica), `Directory.Build.props` (`UserSecretsId` compartido por `Catalog.Api` y `Catalog.Infrastructure`), `src/Catalog.Infrastructure/Persistence/CatalogDbContext.cs`, `src/Catalog.Infrastructure/Persistence/CatalogDbContextFactory.cs` (`IDesignTimeDbContextFactory`: variable de entorno y User Secrets con el mismo `UserSecretsId`), `src/Catalog.Infrastructure/DependencyInjection.cs` (`AddInfrastructure`), `src/Catalog.Api/Program.cs` (llama a `AddInfrastructure`).
  - **Criterio de aceptación:** el contexto aplica las configuraciones con `ApplyConfigurationsFromAssembly`; la cadena se lee de `ConnectionStrings:Catalog`, desde la variable `ConnectionStrings__Catalog` o, en `Development`, desde User Secrets; ningún `appsettings*.json` la contiene y el archivo `secrets.json` queda en el perfil del usuario, fuera del repositorio; con `dotnet user-secrets set "ConnectionStrings:Catalog" ... --project src/Catalog.Api` y sin la variable, `dotnet ef dbcontext info -p src/Catalog.Infrastructure -s src/Catalog.Api` se conecta; si existen ambas, prevalece la variable; sin ninguna, `dotnet run --project src/Catalog.Api` termina con un mensaje que nombra `ConnectionStrings__Catalog` y el comando de User Secrets; el proveedor registrado es Npgsql.
  - **Nota de implementación:** el `UserSecretsId` no se generó con `dotnet user-secrets init` en `Catalog.Api.csproj`. Se declaró en `Directory.Build.props` para que la fábrica de diseño de Infrastructure lea el mismo almacén que la API. `dotnet ef` usa esa fábrica antes que el host: lee User Secrets y después la variable de entorno, que prevalece, y no depende del entorno del host. La falta de cadena tiene una prueba automática, `OptionsBindingTests.Missing_connection_string_prevents_startup_naming_the_variable` (host en `Production`, sin variable). El arranque de la API solo con User Secrets en `Development` se comprobó a mano el 12/12/2026: «Now listening on: http://localhost:5092».
  - **Respaldo:** R18NF (cadena apunta a PostgreSQL), R08NF (corregido en SRS 0.5), R33NF; diseño D9.

- [x] 3.3 Configurar `Category` con Fluent API y verificar el modelo generado
  - **Archivos:** `src/Catalog.Infrastructure/Persistence/Configurations/CategoryConfiguration.cs`.
  - **Criterio de aceptación:** tabla `Categories`; `CategoryId` identidad; `CategoryName` `varchar(15)` no nulo con índice único; `Description` `text` nulo; `Picture` `varchar(500)` nulo. `dotnet ef dbcontext info` funciona y el script de 3.6 lo refleja.
  - **Respaldo:** R02I; S-04, S-16; diseño D4, D5.

- [x] 3.4 Configurar `Supplier` con Fluent API y verificar el modelo generado
  - **Archivos:** `src/Catalog.Infrastructure/Persistence/Configurations/SupplierConfiguration.cs`.
  - **Criterio de aceptación:** tabla `Suppliers`; `CompanyName` `varchar(40)` no nulo; `ContactName`, `ContactTitle` (30), `Address` (60), `City`, `Region`, `Country` (15), `PostalCode` (10), `Phone`, `Fax` (24) nulos; `HomePage` `text` nulo; índices sobre `CompanyName` y `PostalCode`.
  - **Respaldo:** R11I; S-16, S-19; diseño D5.

- [x] 3.5 Configurar `Product` con Fluent API (restricciones, llaves e índices) y verificar el modelo generado
  - **Archivos:** `src/Catalog.Infrastructure/Persistence/Configurations/ProductConfiguration.cs`.
  - **Criterio de aceptación:** tabla `Products`; `ProductName` `varchar(40)` no nulo; `QuantityPerUnit` `varchar(20)` nulo; `UnitPrice` `numeric(10,2)` nulo; `UnitsInStock`, `UnitsOnOrder`, `ReorderLevel` `smallint` nulos; los cuatro con `HasDefaultValue(0)` y `CHECK ("Col" >= 0)` nombrados `CK_Products_*`, que aceptan `NULL`; `Discontinued` `boolean` nulo con `HasDefaultValue(false)`; ninguna columna de Products es `NOT NULL` salvo `ProductId` y `ProductName`; `CategoryId` y `SupplierId` nulos, con llave foránea y borrado `Restrict`; un índice por `ProductName`, `CategoryId`, `SupplierId` y `UnitPrice`, sin duplicados.
  - **Respaldo:** R01I, R03I (parte de base de datos), R17I; S-15, S-16, S-19; diseño D5, D6.

- [x] 3.6 Generar la migración inicial y aplicarla a la base de desarrollo
  - **Archivos:** `src/Catalog.Infrastructure/Persistence/Migrations/*_InitialCreate.cs`, `*_InitialCreate.Designer.cs`, `CatalogDbContextModelSnapshot.cs`.
  - **Criterio de aceptación:** `dotnet ef migrations add InitialCreate -p src/Catalog.Infrastructure -s src/Catalog.Api -o Persistence/Migrations` genera la migración; `dotnet ef migrations script` muestra las tres tablas, cuatro `CHECK`, dos llaves foráneas y siete índices, y en `Products` solo `ProductId` y `ProductName` como `NOT NULL`, con `DEFAULT 0` en precio y cantidades y `DEFAULT FALSE` en `Discontinued`; la migración se genera con la cadena tomada de User Secrets; `dotnet ef database update` contra el servicio `db` termina sin errores; `dotnet ef migrations has-pending-model-changes` no reporta cambios.
  - **Respaldo:** R01I, R02I, R03I, R11I, R17I (esquema versionado); "Plan de migración" del diseño.

- [x] 3.7 Crear el fixture de PostgreSQL con Testcontainers y verificar que aplica la migración
  - **Archivos:** `Directory.Packages.props` (`Testcontainers.PostgreSql`, `Npgsql` 10.x), `tests/Catalog.IntegrationTests/Infrastructure/PostgresFixture.cs`, `tests/Catalog.IntegrationTests/Infrastructure/PostgresCollection.cs`.
  - **Criterio de aceptación:** el fixture levanta `postgres:18-alpine`, aplica `Database.MigrateAsync()` una vez por colección y expone una conexión abierta; sin Docker, falla con un mensaje explícito; una prueba de humo que consulta `__EFMigrationsHistory` encuentra `InitialCreate`.
  - **Nota:** requiere Docker Desktop encendido; ningún paquete de este paso se agrega a `Catalog.UnitTests`.
  - **Nota de implementación:** Testcontainers ignora un `DOCKER_HOST` o un `docker.host` que no responde y vuelve al pipe de Docker Desktop, así que el mensaje solo puede comprobarse con Docker Desktop apagado. Se verificó así el 12/12/2026: las 47 pruebas que usan PostgreSQL fallan con «Las pruebas de integración necesitan Docker Desktop encendido (Testcontainers)…», y las 3 de opciones, que no usan la base, pasan.
  - **Respaldo:** AD-10 (Testcontainers, sin InMemory), R16NF (la infraestructura de pruebas que reutilizará el bloque 07), R20NF (las unitarias quedan sin Docker); diseño D12.

- [x] 3.8 Probar columnas e índices del esquema contra PostgreSQL y verificar que pasan
  - **Archivos:** `tests/Catalog.IntegrationTests/Schema/SchemaColumnsTests.cs`, `tests/Catalog.IntegrationTests/Schema/SchemaIndexesTests.cs`.
  - **Criterio de aceptación:** consultas a `information_schema.columns` comprueban tipo, longitud, nulabilidad y valor por defecto de cada columna de ED-01, ED-02 y ED-07 (en Products, `is_nullable = 'NO'` solo en `ProductId` y `ProductName`); consultas a `pg_indexes` comprueban exactamente un índice por `ProductName`, `CategoryId`, `SupplierId`, `UnitPrice`, `CompanyName`, `PostalCode` y el único de `CategoryName`. `dotnet test` pasa.
  - **Respaldo:** R01I, R02I, R11I (criterios "el esquema contiene las columnas..."); S-16.

- [x] 3.9 Probar restricciones, unicidad y llaves foráneas contra PostgreSQL y verificar que pasan
  - **Archivos:** `tests/Catalog.IntegrationTests/Schema/SchemaConstraintsTests.cs`.
  - **Criterio de aceptación:** con SQL parametrizado: producto sin nombre o de 41 caracteres → SQLSTATE `23502`/`22001`; precio −0.01 o cantidades −1 → `23514`; precio y cantidades en 0 → se guarda; insertar solo el nombre deja precio, existencias, pedido y reorden en 0 y `Discontinued = false`; `NULL` explícito en esas cinco columnas → se guarda (el `CHECK` no rechaza `NULL`); un producto creado con EF Core solo con el nombre recibe los valores por defecto; categoría duplicada → `23505`; `CategoryId` o `SupplierId` inexistente → `23503`; producto sin proveedor → se guarda con `SupplierId` nulo; proveedor sin `CompanyName` → `23502`. `dotnet test` pasa.
  - **Respaldo:** R01I, R02I, R03I, R11I, R17I (criterios de aceptación de cada uno).

## 4. Configuración

- [x] 4.1 Crear las clases de opciones con sus valores por defecto y verificar que `appsettings.json` las refleja
  - **Archivos:** `src/Catalog.Application/Options/PaginationOptions.cs`, `BulkLoadOptions.cs`, `JwtOptions.cs` (solo `ExpirationMinutes`), `CacheOptions.cs`, `src/Catalog.Api/appsettings.json` (secciones `Pagination`, `BulkLoad`, `Jwt`, `Cache`; sin cadena de conexión ni secretos).
  - **Criterio de aceptación:** valores por defecto 20/100, 100000/5000/1000, 60, 30 en código y en `appsettings.json`; `dotnet build` pasa.
  - **Respaldo:** R35NF; S-09; diseño D8.

- [x] 4.2 Implementar los validadores de opciones con sus pruebas unitarias y verificar que pasan
  - **Archivos:** `Directory.Packages.props` (`Microsoft.Extensions.Options` 10.x), `src/Catalog.Application/Options/*OptionsValidator.cs`, `tests/Catalog.UnitTests/Options/OptionsValidatorTests.cs`.
  - **Criterio de aceptación:** valores ≤ 0 en cualquier parámetro y `DefaultPageSize > MaxPageSize` devuelven fallo con el nombre del parámetro; los valores por defecto validan bien. Pruebas con xUnit sin host ni base de datos; `dotnet test` pasa; la prueba de arquitectura sigue pasando (Application no referencia EF Core).
  - **Respaldo:** R35NF; diseño D8.

- [x] 4.3 Registrar las opciones con validación al arrancar y verificar el cambio por variable de entorno
  - **Archivos:** `src/Catalog.Api/Program.cs` (o `src/Catalog.Api/Configuration/OptionsRegistration.cs`), `tests/Catalog.IntegrationTests/Configuration/OptionsBindingTests.cs` (`WebApplicationFactory`, sin contenedor).
  - **Criterio de aceptación:** `BindConfiguration` + `ValidateOnStart` para las cuatro opciones; con `Pagination__MaxPageSize=50` la opción resuelta vale 50 sin recompilar; con `BulkLoad__BatchSize=0` el host no arranca y la excepción nombra `BatchSize`. `dotnet test` pasa.
  - **Respaldo:** R35NF (criterio: "cambiar el tamaño máximo de página por variable de entorno y reiniciar cambia el límite sin recompilar").

## 5. Verificación integral

- [x] 5.1 Recorrer el bloque desde un clon limpio y verificar la definición de terminado completa
  - **Archivos:** ninguno nuevo (se corrige lo que falle).
  - **Criterio de aceptación:** en un clon limpio: `cp .env.example .env`, `docker compose up -d db`, `dotnet tool restore`, guardar la cadena en User Secrets (y repetir una vez solo con `ConnectionStrings__Catalog`), `dotnet ef database update -p src/Catalog.Infrastructure -s src/Catalog.Api`, `dotnet build` (0 advertencias), `dotnet test tests/Catalog.UnitTests` con Docker detenido (verde), `dotnet test` completo con Docker Desktop encendido (verde) y `dotnet format --verify-no-changes` terminan bien; con la imagen ya descargada y sin red, `docker compose up -d db` y la migración siguen funcionando; `git grep` no encuentra contraseñas reales ni cadenas de conexión en archivos versionados.
  - **Nota de implementación (12/12/2026):** se simuló el clon limpio clonando el repositorio y copiando encima los archivos nuevos no ignorados, en un directorio temporal. La base se levantó como proyecto `catalog-verify` en el puerto 5434 y con un volumen nuevo.
    - **Verificado:** la base queda `healthy` en `127.0.0.1:5434`; la migración se aplica con `ConnectionStrings__Catalog` y también con User Secrets; `dotnet build` termina con 0 advertencias; pasan las 21 unitarias y las 50 de integración; `dotnet format` no reporta cambios; no hay secretos reales en los archivos que se versionarían; `docker compose up --pull never` arranca con la imagen local.
    - **Hallazgo:** en un clon nuevo, `dotnet ef` falla con NETSDK1004 si antes no se ejecutó `dotnet restore` o `dotnet build`. El orden correcto es compilar antes de migrar; queda corregido en el "Plan de migración" del diseño.
    - **Verificado con Docker Desktop apagado:** pasan las 21 unitarias (R20NF), y el fixture da su mensaje explícito (3.7).
    - **Arranque sin internet (aceptado por el autor el 12/12/2026, sin desconectar la red):** queda cubierto por dos hechos. Primero, `docker compose up --pull never` arranca la base con la imagen local, sin descargar nada. Segundo, la migración solo usa la conexión local a `localhost` (variable de entorno o User Secrets) y ninguna dependencia de ejecución apunta a un servicio externo. La prueba con la red desconectada no se hizo.
  - **Respaldo:** R13NF, R18NF, R20NF, R33NF, R35NF, R08NF, R01I, R02I, R03I, R11I, R17I; "Terminado cuando" de `docs/bloques/01_base_y_datos.md`.

## Workflow follow-up

- Cerrar en el bloque 04 la parte de R03I que exige 400 desde la API, y en el bloque 09 el criterio de R33NF con `docker compose up` del sistema completo.
- Verificar el cambio con `/openspec-verify-change` y archivarlo con `/openspec-archive-change` tras la revisión.
