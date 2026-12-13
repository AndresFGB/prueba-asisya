# Tasks

Reglas para quien ejecuta estas tareas:

- Todos los comandos de .NET se ejecutan desde `backend/`. Rutas relativas a la raíz del repositorio.
- Haz las tareas en orden. Marca una casilla solo cuando su criterio de aceptación se cumple.
- Al terminar cada grupo, `dotnet build` (0 advertencias) y `dotnet test` deben pasar. Si algo no pasa, detente y repórtalo; no cambies el diseño por tu cuenta.
- No uses AutoMapper ni el proveedor InMemory de EF Core. No agregues paquetes NuGet. Los paquetes Microsoft y Npgsql siguen en 10.x.
- Las pruebas unitarias no usan base de datos, reloj real ni `Random` real: usa Moq o los dobles que indica la tarea.
- Los nombres de clases, métodos, rutas y valores de estado de estas tareas son el contrato: no los cambies.
- Decisiones: `openspec/changes/bloque-06-carga-masiva/design.md` (D1–D10). Comportamiento: `specs/carga-masiva/spec.md` y `specs/modelo-datos-catalogo/spec.md`.

## 1. Contrato en el SRS

- [x] 1.1 Anotar el contrato en `docs/SRS.md`
  - **Cambio:** justo antes del encabezado `#### R05F`, agregar un bloque «**Contrato de las cargas masivas (entrega 1, versión 0.7).**» con:
    - Una tabla del cuerpo de `POST /products/bulk-loads/generate` (alias `POST /Product`): `count`, entero, obligatorio, de 1 al máximo configurado (100.000).
    - Una tabla de la respuesta: `bulkLoadId`, `status`, `source`, `requested`, `batchSize`, `totalBatches`, `confirmedBatches`, `inserted`, `processedBy`, `requestedBy`, `requestedAt`, `startedAt`, `finishedAt`.
    - Los códigos: 202 con `Location: /api/products/bulk-loads/{id}`; 400; 401; 409 si falta SERVIDORES o CLOUD; 404 en la consulta.
    - Los valores de `status`: `Pendiente`, `EnProceso`, `Completada`, `Fallida`.
    - La aclaración: «En la entrega 1, Fallida incluye el caso con lotes ya confirmados; el estado Parcial es de la fase 2.»
  - **Además:** en la tabla «Historial de cambios», agregar una fila `| 0.7 | 12/12/2026 | Se fija el contrato de las cargas masivas (cuerpo, respuesta, códigos y valores de estado) y se aclara que en la entrega 1 Fallida incluye cargas con lotes confirmados (R05F, R28F, R09I). |` debajo de la fila 0.6, y cambiar `**Versión del documento:** 0.6` por `0.7`.
  - **Criterio de aceptación:** `grep -n "Contrato de las cargas masivas" docs/SRS.md` encuentra una línea, y el encabezado dice 0.7.
  - **Respaldo:** R05F, R28F, R09I, R40F; diseño D1, D6.

## 2. Dominio de la carga

- [x] 2.1 Crear `backend/src/Catalog.Domain/Entities/BulkLoadStatus.cs`
  - **Cambio:** `public enum BulkLoadStatus { Pendiente, EnProceso, Completada, Fallida }`, con un comentario XML que cite R09I y S-18.
  - **Criterio de aceptación:** `dotnet build` compila sin advertencias.
  - **Respaldo:** R09I.

- [x] 2.2 Crear `backend/src/Catalog.Domain/Entities/BulkLoad.cs`
  - **Cambio:** clase `BulkLoad` sin atributos de EF Core, con estas propiedades públicas `get; set;`:
    - `int BulkLoadId`
    - `int RequestedBy`
    - `DateTime RequestedAt`
    - `string Source`
    - `int Requested`
    - `int BatchSize`
    - `int TotalBatches`
    - `int ConfirmedBatches`
    - `int Inserted`
    - `BulkLoadStatus Status`
    - `string? ProcessedBy`
    - `DateTime? StartedAt`
    - `DateTime? FinishedAt`

    Además lleva las constantes `public const string GeneratorSource = "Generador";`, `public const int SourceMaxLength = 20;`, `public const int ProcessedByMaxLength = 100;` y el método `public static BulkLoad Request(int requestedBy, int requested, int batchSize, DateTime requestedAtUtc)`. El método lanza `ArgumentOutOfRangeException` si `requested <= 0` o `batchSize <= 0`, y devuelve una carga con `Status = Pendiente`, `Source = GeneratorSource`, `TotalBatches = (requested + batchSize - 1) / batchSize` y los contadores en 0.
  - **Criterio de aceptación:** compila; la prueba de 2.3 pasa.
  - **Respaldo:** R09I, R05F; diseño D3.

- [x] 2.3 Crear `backend/tests/Catalog.UnitTests/BulkLoads/BulkLoadTests.cs`
  - **Pruebas:**
    - `[Theory]` de `TotalBatches`: (100000, 5000) → 20; (10001, 5000) → 3; (1, 5000) → 1; (5000, 5000) → 1.
    - `Request` deja `Status == Pendiente`, `Source == "Generador"`, `ConfirmedBatches == 0`, `Inserted == 0`, `StartedAt == null` y copia `RequestedBy`, `Requested`, `BatchSize` y `RequestedAt`.
    - `[Theory]` con `requested` 0 y -1, y con `batchSize` 0, que lanzan `ArgumentOutOfRangeException`.
  - **Criterio de aceptación:** `dotnet test tests/Catalog.UnitTests --filter BulkLoadTests` en verde. Con esto, el grupo 2 queda verde.
  - **Respaldo:** R09I, R05F.

## 3. Esquema: tabla de cargas y columna del producto

El grupo 3 queda verde solo al terminar 3.6: desde 3.1 el modelo cambia y las pruebas de integración fallan hasta que existe la migración (3.4).

- [x] 3.1 Modificar `backend/src/Catalog.Domain/Entities/Product.cs`
  - **Cambio:** agregar `public int? BulkLoadId { get; set; }` y `public BulkLoad? BulkLoad { get; set; }`, con el comentario «Carga masiva que lo creó; vacío si se creó individualmente (ED-01, R23NF).»
  - **Criterio de aceptación:** compila.
  - **Respaldo:** R01I (ED-01).

- [x] 3.2 Crear `backend/src/Catalog.Infrastructure/Persistence/Configurations/BulkLoadConfiguration.cs`
  - **Cambio:** `IEntityTypeConfiguration<BulkLoad>`:
    - Tabla `BulkLoads`.
    - Llave `BulkLoadId` con `UseIdentityByDefaultColumn()`.
    - `Source`: `HasMaxLength(BulkLoad.SourceMaxLength)`, obligatorio.
    - `Status`: `HasConversion<string>().HasMaxLength(20)`, obligatorio.
    - `ProcessedBy`: `HasMaxLength(BulkLoad.ProcessedByMaxLength)`.
    - CHECK `CK_BulkLoads_Status`: `"Status" IN ('Pendiente','EnProceso','Completada','Fallida')`.
    - CHECK `CK_BulkLoads_Requested`: `"Requested" > 0`.
    - CHECK `CK_BulkLoads_BatchSize`: `"BatchSize" > 0`.
    - `HasOne<User>().WithMany().HasForeignKey(b => b.RequestedBy).OnDelete(DeleteBehavior.Restrict)`.
  - **Criterio de aceptación:** compila.
  - **Respaldo:** R09I; diseño D3.

- [x] 3.3 Modificar `backend/src/Catalog.Infrastructure/Persistence/CatalogDbContext.cs` y `backend/src/Catalog.Infrastructure/Persistence/Configurations/ProductConfiguration.cs`
  - **Cambio:**
    - En `CatalogDbContext`, agregar `public DbSet<BulkLoad> BulkLoads => Set<BulkLoad>();`.
    - En `ProductConfiguration`, agregar `builder.HasOne(product => product.BulkLoad).WithMany().HasForeignKey(product => product.BulkLoadId).IsRequired(false).OnDelete(DeleteBehavior.Restrict);`.
  - **Criterio de aceptación:** compila.
  - **Respaldo:** R01I, R09I.

- [x] 3.4 Generar la migración `AddBulkLoads`
  - **Comando:** `dotnet ef migrations add AddBulkLoads -p src/Catalog.Infrastructure -s src/Catalog.Api`.
  - **Revisión:** el `Up` solo crea la tabla `BulkLoads` (con sus 3 CHECK, su llave foránea a `Users` y el índice `IX_BulkLoads_RequestedBy`), agrega `Products.BulkLoadId` (integer, nulo), el índice `IX_Products_BulkLoadId` y la llave foránea `FK_Products_BulkLoads_BulkLoadId`. Si aparece cualquier otro cambio, detente y repórtalo.
  - **Criterio de aceptación:** `dotnet ef migrations has-pending-model-changes -p src/Catalog.Infrastructure -s src/Catalog.Api` no reporta cambios.
  - **Respaldo:** R09I, R01I; plan de migración del diseño.

- [x] 3.5 Modificar `backend/tests/Catalog.IntegrationTests/Schema/SchemaColumnsTests.cs` y `SchemaIndexesTests.cs`
  - **Cambio:**
    - En `SchemaColumnsTests.Expected["Products"]`, agregar `new("BulkLoadId", "integer")`.
    - Agregar la entrada `["BulkLoads"]` con:
      - `BulkLoadId`: integer, no nulo, identidad.
      - `RequestedBy`: integer, no nulo.
      - `RequestedAt`: `timestamp with time zone`, no nulo.
      - `Source`: `character varying` 20, no nulo.
      - `Requested`, `BatchSize`, `TotalBatches`, `ConfirmedBatches`, `Inserted`: integer, no nulos.
      - `Status`: `character varying` 20, no nulo.
      - `ProcessedBy`: `character varying` 100, nulo.
      - `StartedAt`, `FinishedAt`: `timestamp with time zone`, nulos.
    - En `SchemaIndexesTests.ExpectedBTree`, agregar `("Products", "BulkLoadId", false)`.
    - Si las consultas filtran por nombre de tabla, agregar `'BulkLoads'` donde haga falta para la prueba de columnas, sin agregarla al filtro de índices.
  - **Criterio de aceptación:** `dotnet test tests/Catalog.IntegrationTests --filter Schema` en verde.
  - **Respaldo:** R01I, R09I, S-16.

- [x] 3.6 Crear `backend/tests/Catalog.IntegrationTests/Schema/BulkLoadConstraintsTests.cs`
  - **Pruebas** (con `[Collection(PostgresCollection.Name)]`, una base propia con `fixture.CreateDatabaseAsync()` y SQL directo con `NpgsqlCommand`):
    - Insertar un usuario (`INSERT INTO "Users" ("UserName","PasswordHash") VALUES ('u','x') RETURNING "UserId"`) y una carga válida: se guarda.
    - Una carga con `"Status" = 'Otro'` falla con SQLSTATE `23514`.
    - Una carga con un `RequestedBy` inexistente falla con `23503`.
    - Un producto con un `BulkLoadId` inexistente falla con `23503`.
  - **Criterio de aceptación:** `dotnet test` completo en verde. Con esto, el grupo 3 queda verde.
  - **Respaldo:** R09I, R01I.

## 4. Generador de productos

- [x] 4.1 Crear `backend/src/Catalog.Application/BulkLoads/IRandomSource.cs` y `backend/src/Catalog.Infrastructure/BulkLoads/SystemRandomSource.cs`
  - **Cambio:**
    - `public interface IRandomSource { int Next(int minInclusive, int maxExclusive); }`.
    - `public sealed class SystemRandomSource : IRandomSource` que delega en `Random.Shared.Next(minInclusive, maxExclusive)`.
  - **Criterio de aceptación:** compila; la prueba de arquitectura (`LayerDependencyTests`) sigue en verde.
  - **Respaldo:** R20NF; diseño D7.

- [x] 4.2 Crear `backend/src/Catalog.Application/BulkLoads/BulkLoadCategories.cs` e `IProductGenerator.cs`
  - **Cambio:**
    - `public sealed record BulkLoadCategories(int ServersId, int CloudId);` con las constantes `public const string ServersName = "SERVIDORES";` y `public const string CloudName = "CLOUD";`.
    - `public interface IProductGenerator { IReadOnlyList<Product> Generate(int count, int bulkLoadId, BulkLoadCategories categories); }`.
  - **Criterio de aceptación:** compila.
  - **Respaldo:** R06F, R05I.

- [x] 4.3 Crear `backend/src/Catalog.Application/BulkLoads/ProductGenerator.cs`
  - **Cambio:** `public sealed class ProductGenerator(IRandomSource random) : IProductGenerator`, con `public sealed record NameTemplate(string Format, string[][] Options)` y el método `IEnumerable<string> AllNames()`, que devuelve todas las combinaciones con `string.Format(Format, ...)`.
  - **Plantillas de SERVIDORES:** `public static readonly NameTemplate[] ServerTemplates`.
    - `"Servidor rack {0} {1} GB"` con `["1U","2U","4U"]` y `["32","64","128","256"]`.
    - `"Servidor torre {0} núcleos {1} GB"` con `["8","16","32"]` y `["64","128"]`.
    - `"Switch {0} puertos {1} GbE"` con `["24","48"]` y `["1","10"]`.
    - `"Almacenamiento NAS {0} TB"` con `["4","8","16","32"]`.
  - **Plantillas de CLOUD:** `public static readonly NameTemplate[] CloudTemplates`.
    - `"Máquina virtual {0} vCPU {1} GB"` con `["2","4","8","16"]` y `["4","8","16","32"]`.
    - `"Almacenamiento en la nube {0} GB"` con `["100","500","1000"]`.
    - `"Base de datos administrada {0}"` con `["S","M","L"]`.
    - `"Respaldo en la nube {0} GB"` con `["100","500","1000"]`.
  - **`Generate`:** crea `count` productos. Por cada producto llama a `random.Next` en este orden exacto:
    1. Categoría: `Next(0, 2)`; 0 es SERVIDORES y 1 es CLOUD.
    2. Plantilla: `Next(0, plantillas.Length)`.
    3. Una llamada `Next(0, opciones.Length)` por cada grupo de opciones, en orden.
    4. Precio: `Next(100, 1_000_001) / 100m`.
    5. Existencias: `(short)Next(0, 1001)`.
    6. En pedido: `(short)Next(0, 101)`.
    7. Reorden: `(short)Next(0, 51)`.
    8. Descontinuado: `Next(0, 20) == 0`.

    Además asigna `CategoryId` de la categoría elegida, `QuantityPerUnit = "1 unidad"` (SERVIDORES) o `"1 mes"` (CLOUD), `BulkLoadId = bulkLoadId` y `SupplierId = null`. Ningún otro campo queda nulo.
  - **Criterio de aceptación:** compila; las pruebas de 4.4 pasan.
  - **Respaldo:** R05I, R06F, R20NF; diseño D5 y D7.

- [x] 4.4 Crear `backend/tests/Catalog.UnitTests/BulkLoads/ProductGeneratorTests.cs`
  - **Dobles:** en el mismo archivo, `sealed class MinRandom : IRandomSource`, que siempre devuelve `minInclusive`, y `sealed class MaxRandom : IRandomSource`, que siempre devuelve `maxExclusive - 1`.
  - **Pruebas:**
    - Con `MinRandom`, `Generate(1, 7, new(10, 20))` da un producto con:
      - `CategoryId` 10 y nombre `"Servidor rack 1U 32 GB"`.
      - `UnitPrice` 1.00m, `UnitsInStock` 0, `UnitsOnOrder` 0, `ReorderLevel` 0, `Discontinued` true.
      - `QuantityPerUnit` "1 unidad" y `BulkLoadId` 7.
    - Con `MaxRandom`, da un producto con:
      - `CategoryId` 20 y nombre `"Respaldo en la nube 1000 GB"`.
      - `UnitPrice` 10000.00m, `UnitsInStock` 1000, `UnitsOnOrder` 100, `ReorderLevel` 50, `Discontinued` false.
      - `QuantityPerUnit` "1 mes".
    - `Generate(5, ...)` devuelve 5 productos.
    - Todos los nombres de `ServerTemplates` y `CloudTemplates` (`AllNames()`) tienen como máximo 40 caracteres.
  - **Criterio de aceptación:** `dotnet test` completo en verde. Con esto, el grupo 4 queda verde.
  - **Respaldo:** R05I, R06F, R20NF.

## 5. Solicitud y consulta en Application

- [x] 5.1 Crear `backend/src/Catalog.Application/BulkLoads/GenerateBulkLoadRequest.cs`, `BulkLoadResponse.cs` y `BulkLoadMappings.cs`
  - **Cambio:**
    - `GenerateBulkLoadRequest` tiene `[Required][Range(1, int.MaxValue)] public int? Count { get; set; }`.
    - `BulkLoadResponse` es `sealed` con propiedades `init` en este orden: `BulkLoadId`, `Status` (string), `Source`, `Requested`, `BatchSize`, `TotalBatches`, `ConfirmedBatches`, `Inserted`, `ProcessedBy`, `RequestedBy`, `RequestedAt`, `StartedAt`, `FinishedAt`.
    - `BulkLoadMappings.ToResponse(this BulkLoad load)` copia cada campo, con `Status = load.Status.ToString()`.
  - **Pruebas:** en `backend/tests/Catalog.UnitTests/BulkLoads/BulkLoadMappingsTests.cs`, el mapeo copia los 13 campos y `Status` es `"EnProceso"` para `BulkLoadStatus.EnProceso`. Con `Validator.TryValidateObject`, `Count` nulo, 0 y -1 no son válidos y 1 sí.
  - **Criterio de aceptación:** las pruebas pasan.
  - **Respaldo:** R05F, R28F; diseño D1 y D2.

- [x] 5.2 Modificar `backend/src/Catalog.Application/Categories/ICategoryRepository.cs` y `backend/src/Catalog.Infrastructure/Persistence/CategoryRepository.cs`
  - **Cambio:** agregar `Task<Category?> FindByNameAsync(string categoryName, CancellationToken cancellationToken);`, implementado con `AsNoTracking().SingleOrDefaultAsync(c => c.CategoryName == categoryName)` (comparación exacta).
  - **Criterio de aceptación:** compila; las pruebas existentes siguen en verde.
  - **Respaldo:** R06F; diseño D2.

- [x] 5.3 Crear `backend/src/Catalog.Application/BulkLoads/IBulkLoadRepository.cs` y `backend/src/Catalog.Infrastructure/Persistence/BulkLoadRepository.cs`
  - **Cambio:**
    - `Task AddAsync(BulkLoad load, CancellationToken ct)`, que agrega y guarda.
    - `Task<BulkLoad?> FindAsync(int bulkLoadId, CancellationToken ct)`, con `AsNoTracking`.
    - En `backend/src/Catalog.Infrastructure/DependencyInjection.cs`, registrar `services.AddScoped<IBulkLoadRepository, BulkLoadRepository>();`.
  - **Criterio de aceptación:** compila.
  - **Respaldo:** R05F, R28F.

- [x] 5.4 Crear `backend/src/Catalog.Application/BulkLoads/BulkLoadRequestResult.cs` y `BulkLoadService.cs`
  - **Cambio:**
    - `public enum BulkLoadRequestStatus { Accepted, CountAboveMaximum, MissingCategories }` y `public sealed record BulkLoadRequestResult(BulkLoadRequestStatus Status, BulkLoadResponse? Load = null);`.
    - `public sealed class BulkLoadService(IBulkLoadRepository loads, ICategoryRepository categories, IOptions<BulkLoadOptions> options, TimeProvider clock)`.
  - **`RequestAsync(GenerateBulkLoadRequest request, int requestedBy, CancellationToken ct)`:**
    1. Si `Count > options.MaxProducts`, devuelve `CountAboveMaximum`.
    2. Si `FindByNameAsync(BulkLoadCategories.ServersName)` o `FindByNameAsync(BulkLoadCategories.CloudName)` es nulo, devuelve `MissingCategories`.
    3. En otro caso crea `BulkLoad.Request(requestedBy, request.Count!.Value, options.BatchSize, clock.GetUtcNow().UtcDateTime)`, llama a `AddAsync` y devuelve `Accepted` con `ToResponse()`.
  - **`GetAsync(int id, CancellationToken ct)`:** devuelve `BulkLoadResponse?`.
  - **Criterio de aceptación:** compila; las pruebas de 5.5 pasan.
  - **Respaldo:** R05F, R06F, R28F, R20NF; diseño D2.

- [x] 5.5 Crear `backend/tests/Catalog.UnitTests/BulkLoads/BulkLoadServiceTests.cs`
  - **Pruebas con Moq** (`Mock<TimeProvider>` con `GetUtcNow()` fijo en 2026-12-12T10:00:00Z):
    - Con `Count` = `MaxProducts` + 1, devuelve `CountAboveMaximum` y `AddAsync` no se llama.
    - Sin CLOUD (`FindByNameAsync("CLOUD")` da null), devuelve `MissingCategories` y `AddAsync` no se llama.
    - Con todo válido (`Count` 10001, `BatchSize` 5000), `AddAsync` recibe una carga con `RequestedBy`, `Requested` 10001, `BatchSize` 5000, `TotalBatches` 3, `RequestedAt` igual al reloj y `Status` Pendiente, y el resultado es `Accepted` con `Status` "Pendiente".
    - `GetAsync` de un id inexistente devuelve null.
  - **Criterio de aceptación:** `dotnet test` completo en verde. Con esto, el grupo 5 queda verde.
  - **Respaldo:** R05F, R06F, R28F.

## 6. Endpoints

- [x] 6.1 Crear `backend/src/Catalog.Api/Controllers/BulkLoadsController.cs` y registrar el servicio
  - **Cambio:** `[ApiController] public class BulkLoadsController(BulkLoadService loads) : ControllerBase`, sin `[Route]` de clase y sin `[AllowAnonymous]`.
  - **`Generate`:** `[HttpPost("products/bulk-loads/generate")]` y `[HttpPost("Product")]`, con `ProducesResponseType` 202 (`BulkLoadResponse`), 400 (`ValidationProblemDetails`) y 409 (`ProblemDetails`).
    - Lee el usuario con `int.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!, CultureInfo.InvariantCulture)`.
    - `CountAboveMaximum` → `ModelState.AddModelError(nameof(GenerateBulkLoadRequest.Count), "La cantidad supera el máximo configurado.")` y `ValidationProblem(ModelState)`.
    - `MissingCategories` → `Problem(statusCode: 409, title: "Deben existir las categorías SERVIDORES y CLOUD.")`.
    - `Accepted` → `AcceptedAtAction(nameof(Get), new { id = load.BulkLoadId }, load)`.
  - **`Get`:** `[HttpGet("products/bulk-loads/{id}")]`, con `ProducesResponseType` 200 y 404. Devuelve `Problem(statusCode: 404, title: "La carga no existe.")` si no existe.
  - **Registro:** en `backend/src/Catalog.Api/Program.cs`, agregar `builder.Services.AddScoped<BulkLoadService>();`.
  - **Criterio de aceptación:** compila; las pruebas existentes siguen en verde.
  - **Respaldo:** R05F, R06F, R28F, R40F; diseño D1 y D2.

- [x] 6.2 Crear `backend/tests/Catalog.IntegrationTests/Catalog/BulkLoadApiTests.cs`
  - **Cambio:** clase que hereda de `CatalogApiTest`, con dos ayudas protegidas:
    - `CreateRequiredCategoriesAsync(client)`, que crea SERVIDORES y CLOUD con `CreateCategoryAsync`.
    - `CountBulkLoadsAsync()`, que hace `SELECT count(*) FROM "BulkLoads"` con `ConnectionString`.
  - **Pruebas:**
    - Con N = 10.001: responde 202 en menos de 1 s (`Stopwatch`), con `Location` que termina en `/api/products/bulk-loads/{bulkLoadId}`, `status` "Pendiente", `requested` 10001, `batchSize` 5000 y `totalBatches` 3. La prueba con N = 100.000 es la 9.6, para no dejar una carga grande procesándose en esta clase.
    - N = 0, -1, 100001, `"abc"` o cuerpo `{}` responden 400 con `application/problem+json`, y `CountBulkLoadsAsync()` sigue en 0.
    - Solo con SERVIDORES responde 409 con `application/problem+json`, y `CountBulkLoadsAsync()` es 0.
    - `POST /api/Product` con N = 10 responde 202 con la misma forma.
    - `GET /api/products/bulk-loads/{id}` de la carga creada responde 200 con el mismo `bulkLoadId`.
    - Un id inexistente responde 404 con `application/problem+json`.
    - Las dos rutas sin token responden 401.
    - Las propiedades del JSON son exactamente las 13 del contrato, en camelCase.
  - **Nota:** no compruebes que la carga sigue Pendiente después de responder; desde el grupo 9 la toma el proceso de fondo.
  - **Criterio de aceptación:** las pruebas pasan.
  - **Respaldo:** R05F, R06F, R28F, R40F; spec «Contrato de las cargas masivas».

- [x] 6.3 Modificar `backend/tests/Catalog.IntegrationTests/Catalog/OpenApiTests.cs`
  - **Cambio:** agregar a la `[Theory]` `Document_lists_each_route_with_its_responses_and_token`:
    - `[InlineData("post", "/products/bulk-loads/generate", true, "202,400,401,409")]`
    - `[InlineData("post", "/Product", true, "202,400,401,409")]`
    - `[InlineData("get", "/products/bulk-loads/{id}", true, "200,400,401,404")]`
  - **Criterio de aceptación:** `dotnet test` completo en verde. Con esto, el grupo 6 queda verde.
  - **Respaldo:** R41F, R40F; spec «Documentación».

## 7. Cola y escritura por lotes

- [x] 7.1 Crear `backend/src/Catalog.Application/BulkLoads/IBulkLoadQueue.cs` y `backend/src/Catalog.Infrastructure/Persistence/BulkLoadQueue.cs`
  - **Cambio:** `Task<BulkLoad?> TryClaimNextAsync(string replicaName, DateTime nowUtc, CancellationToken ct)`. La implementación `BulkLoadQueue(CatalogDbContext context)`:
    1. Abre la conexión con `context.Database.OpenConnectionAsync`.
    2. Ejecuta con `NpgsqlCommand` y los parámetros `@replica` y `@now` la sentencia del diseño D4, con `RETURNING "BulkLoadId"`.
    3. Si `ExecuteScalarAsync` devuelve null, devuelve null.
    4. Si no, devuelve `context.BulkLoads.AsNoTracking().SingleAsync(b => b.BulkLoadId == id)`.
  - **Registro:** en `DependencyInjection.cs`, agregar `services.AddScoped<IBulkLoadQueue, BulkLoadQueue>();`.
  - **Criterio de aceptación:** compila.
  - **Respaldo:** R26NF; diseño D4.

- [x] 7.2 Crear `backend/tests/Catalog.IntegrationTests/Persistence/BulkLoadQueueTests.cs`
  - **Preparación:** `[Collection(PostgresCollection.Name)]`, una base propia, un usuario por SQL y las cargas insertadas por SQL con `"Status"='Pendiente'` y todas las columnas no nulas (`RequestedBy`, `RequestedAt`, `Source`, `Requested`, `BatchSize`, `TotalBatches`, `ConfirmedBatches`, `Inserted`). Los contextos se crean con `PostgresFixture.CreateDbContext(connectionString)`.
  - **Pruebas:**
    - Con dos Pendientes, la toma devuelve la de menor id, con `Status` EnProceso, `ProcessedBy` "r1" y `StartedAt` igual a la fecha enviada.
    - Sin Pendientes devuelve null.
    - Una carga Completada no se toma.
    - Con 10 Pendientes y 10 tomas concurrentes (`Task.WhenAll`, un `CatalogDbContext` por toma), se obtienen 10 ids distintos, ninguno nulo.
  - **Criterio de aceptación:** las pruebas pasan.
  - **Respaldo:** R26NF; spec «Toma concurrente».

- [x] 7.3 Crear `backend/src/Catalog.Application/BulkLoads/IBulkLoadWriter.cs` y `backend/src/Catalog.Infrastructure/Persistence/BulkLoadWriter.cs`, con el método `WriteBatchAsync`
  - **Cambio:** `Task WriteBatchAsync(int bulkLoadId, IReadOnlyList<Product> products, CancellationToken ct)`. La implementación `BulkLoadWriter(CatalogDbContext context)` sigue estos pasos:
    1. Si algún producto tiene nulo en `CategoryId`, `QuantityPerUnit`, `UnitPrice`, `UnitsInStock`, `UnitsOnOrder`, `ReorderLevel` o `Discontinued`, lanza `ArgumentException` antes de tocar la base.
    2. Abre la conexión y `context.Database.BeginTransactionAsync`.
    3. Toma `(NpgsqlConnection)context.Database.GetDbConnection()` y `BeginBinaryImportAsync` con la sentencia COPY de D5.
    4. Por cada producto: `StartRowAsync` y `WriteAsync` de cada valor con `NpgsqlDbType` (Varchar, Integer, Varchar, Numeric, Smallint, Smallint, Smallint, Boolean, Integer), en el orden de las columnas del COPY.
    5. `CompleteAsync` y cierre del importador.
    6. `ExecuteSqlInterpolatedAsync($"UPDATE \"BulkLoads\" SET \"ConfirmedBatches\" = \"ConfirmedBatches\" + 1, \"Inserted\" = \"Inserted\" + {products.Count} WHERE \"BulkLoadId\" = {bulkLoadId} AND \"Status\" = 'EnProceso'")`; si no afecta exactamente 1 fila, lanza `InvalidOperationException`, lo que deshace la transacción.
    7. `CommitAsync`.
  - **Registro:** en `DependencyInjection.cs`, agregar `services.AddScoped<IBulkLoadWriter, BulkLoadWriter>();`.
  - **Criterio de aceptación:** compila.
  - **Respaldo:** R23NF, R01NF; diseño D5.

- [x] 7.4 Agregar `CompleteAsync` y `FailAsync` a `IBulkLoadWriter` y `BulkLoadWriter`
  - **Cambio:** `Task CompleteAsync(int bulkLoadId, DateTime nowUtc, CancellationToken ct)` y `Task FailAsync(int bulkLoadId, DateTime nowUtc, CancellationToken ct)`, con `ExecuteSqlInterpolatedAsync`.
    - `CompleteAsync`: `SET "Status"='Completada', "FinishedAt"=@now WHERE id AND "Status"='EnProceso'`.
    - `FailAsync`: lo mismo con `'Fallida'`.
    - Si la carga no está EnProceso no hacen nada, sin lanzar.
  - **Criterio de aceptación:** compila.
  - **Respaldo:** R09I, R23NF.

- [x] 7.5 Crear `backend/tests/Catalog.IntegrationTests/Persistence/BulkLoadWriterTests.cs`
  - **Preparación:** como 7.2, con una carga EnProceso y dos categorías insertadas por SQL. Los productos se arman a mano con todos sus campos.
  - **Pruebas:**
    - Un lote de 3 productos deja 3 filas con ese `BulkLoadId`, `ConfirmedBatches` 1 e `Inserted` 3.
    - Un lote cuyo segundo producto tiene un nombre de 41 caracteres lanza una excepción; quedan 0 productos de la carga y `ConfirmedBatches` 0.
    - Un lote con un producto con `UnitPrice` nulo lanza `ArgumentException` y no escribe nada.
    - Sobre una carga Pendiente, `WriteBatchAsync` lanza `InvalidOperationException` y no deja productos.
    - `CompleteAsync` deja `Completada` y `FinishedAt`; sobre una carga Pendiente no cambia nada.
    - `FailAsync` deja `Fallida`.
  - **Criterio de aceptación:** `dotnet test` completo en verde. Con esto, el grupo 7 queda verde.
  - **Respaldo:** R23NF, R09I; spec «Valores explícitos».

## 8. Procesador de cargas

- [x] 8.1 Crear `backend/src/Catalog.Application/BulkLoads/BulkLoadProcessor.cs`
  - **Cambio:** `public sealed class BulkLoadProcessor(ICategoryRepository categories, IProductGenerator generator, IBulkLoadWriter writer, TimeProvider clock)` con `public async Task ProcessAsync(BulkLoad load, CancellationToken ct)`:
    1. Busca SERVIDORES y CLOUD con `FindByNameAsync`; si falta alguna, llama a `FailAsync(load.BulkLoadId, clock.GetUtcNow().UtcDateTime, CancellationToken.None)` y termina.
    2. Para `i` desde `load.ConfirmedBatches` hasta `load.TotalBatches - 1`: `size = Math.Min(load.BatchSize, load.Requested - i * load.BatchSize)`, luego `generator.Generate(size, load.BulkLoadId, categorias)` y `writer.WriteBatchAsync(...)`.
    3. Al terminar, `CompleteAsync` con la hora del reloj.
    4. Todo dentro de `try`. `catch (OperationCanceledException) { throw; }` no cambia el estado. `catch (Exception) { await writer.FailAsync(..., CancellationToken.None); throw; }`.
  - **Registro:** en `Program.cs`, agregar `builder.Services.AddScoped<BulkLoadProcessor>();` y `builder.Services.AddScoped<IProductGenerator, ProductGenerator>();`. En `DependencyInjection.cs`, agregar `services.AddSingleton<IRandomSource, SystemRandomSource>();`.
  - **Criterio de aceptación:** compila; las pruebas de 8.2 pasan.
  - **Respaldo:** R05F, R23NF, R09I, S-18; diseño D6.

- [x] 8.2 Crear `backend/tests/Catalog.UnitTests/BulkLoads/BulkLoadProcessorTests.cs`
  - **Pruebas con Moq** (reloj fijo, `IProductGenerator` simulado que devuelve listas del tamaño pedido):
    - Una carga EnProceso de 10001 con lote 5000 llama a `Generate` con 5000, 5000 y 1, llama 3 veces a `WriteBatchAsync` y llama una vez a `CompleteAsync` con la hora del reloj.
    - Si el segundo `WriteBatchAsync` lanza `InvalidOperationException`, `FailAsync` se llama una vez, `CompleteAsync` nunca, no hay tercera escritura y la excepción se propaga.
    - Si `WriteBatchAsync` lanza `OperationCanceledException`, no se llaman `FailAsync` ni `CompleteAsync` y la excepción se propaga.
    - Si falta CLOUD, `FailAsync` se llama y `WriteBatchAsync` nunca.
    - Una carga con `ConfirmedBatches` 2 de `TotalBatches` 3 solo escribe 1 lote.
  - **Criterio de aceptación:** `dotnet test` completo en verde. Con esto, el grupo 8 queda verde.
  - **Respaldo:** R23NF, R09I, S-18, R20NF.

## 9. Opciones, proceso de fondo y pruebas de punta a punta

- [x] 9.1 Modificar `backend/src/Catalog.Application/Options/BulkLoadOptions.cs`, `BulkLoadOptionsValidator.cs`, `backend/src/Catalog.Api/appsettings.json` y `backend/tests/Catalog.UnitTests/Options/OptionsValidatorTests.cs`
  - **Cambio:**
    - En `BulkLoadOptions`, agregar `public int PollIntervalMilliseconds { get; set; } = 2_000;` y `public string ReplicaName { get; set; } = string.Empty;`.
    - En el validador, agregar `PollIntervalMilliseconds` a `PositiveValues.Check`.
    - En `appsettings.json`, agregar `"PollIntervalMilliseconds": 2000` y `"ReplicaName": ""` en `BulkLoad`.
    - En la prueba, extender la `[Theory]` `Bulk_load_rejects_non_positive_values` (o agregar otra) con `PollIntervalMilliseconds = 0`, que falla nombrando `BulkLoad:PollIntervalMilliseconds`.
  - **Criterio de aceptación:** `dotnet test tests/Catalog.UnitTests --filter Options` en verde.
  - **Respaldo:** R35NF; diseño D8.

- [x] 9.2 Crear `backend/src/Catalog.Api/BulkLoads/BulkLoadWorker.cs` y registrarlo
  - **Cambio:** `public sealed class BulkLoadWorker(IServiceScopeFactory scopes, IOptions<BulkLoadOptions> options, TimeProvider clock, ILogger<BulkLoadWorker> logger) : BackgroundService`. `ExecuteAsync` repite mientras `!stoppingToken.IsCancellationRequested`:
    1. Crea un ámbito.
    2. Resuelve `IBulkLoadQueue` y `BulkLoadProcessor`.
    3. Toma una carga con el nombre de réplica: `options.ReplicaName` si no está vacío y, si lo está, `Environment.MachineName`.
    4. Si hay carga, la procesa y vuelve a empezar sin esperar. Si no hay, espera con `Task.Delay(TimeSpan.FromMilliseconds(options.PollIntervalMilliseconds), clock, stoppingToken)`.
    5. `catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)` sale del ciclo. Cualquier otra excepción se registra con `LogError` y se espera el intervalo antes de reintentar.
  - **Registro:** en `Program.cs`, agregar `builder.Services.AddHostedService<BulkLoadWorker>();`.
  - **Criterio de aceptación:** compila; `dotnet test` completo sigue en verde (sin cargas pendientes, el proceso solo consulta la cola).
  - **Respaldo:** R05F, R26NF, S-18; diseño D8.

- [x] 9.3 Modificar `backend/tests/Catalog.IntegrationTests/Security/ApiFactory.cs`
  - **Cambio:**
    - Agregar las propiedades `init` `BulkLoadBatchSize` (5000), `PollIntervalMilliseconds` (100), `ReplicaName` ("test-replica") y `Action<IServiceCollection>? ConfigureExtraServices`.
    - En `ConfigureWebHost`, usar `UseSetting("BulkLoad:BatchSize", ...)`, `UseSetting("BulkLoad:PollIntervalMilliseconds", ...)` y `UseSetting("BulkLoad:ReplicaName", ...)`.
    - Al final de `ConfigureTestServices`, invocar `ConfigureExtraServices?.Invoke(services)`.
  - **Criterio de aceptación:** `dotnet test` completo en verde.
  - **Respaldo:** diseño D9.

- [x] 9.4 Crear `backend/tests/Catalog.IntegrationTests/Catalog/BulkLoadProcessingTests.cs`
  - **Ayuda:** `WaitUntilFinishedAsync(HttpClient client, int id, TimeSpan timeout)`, que hace `GET` cada 100 ms y devuelve la lista de `BulkLoadResponse` observadas hasta que `status` es `Completada` o `Fallida`. Si se agota el tiempo, la prueba falla.
  - **Fábrica:** en la inicialización de esta clase, crear una `ApiFactory` con `BulkLoadBatchSize = 500`.
  - **Pruebas** (crear SERVIDORES y CLOUD; N = 2001, que da 5 lotes con el último de 1):
    - Termina `Completada` con `confirmedBatches` 5, `totalBatches` 5, `inserted` 2001, `processedBy` "test-replica" y `startedAt` ≤ `finishedAt`. Además, `SELECT count(*) FROM "Products" WHERE "BulkLoadId" = @id` da 2001.
    - R06F: los productos de la carga en SERVIDORES más los de CLOUD suman 2001, y hay 0 con `CategoryId` nulo.
    - R05I: `MIN`/`MAX` de `UnitPrice` dentro de [1, 10000] y `count(*) WHERE "UnitPrice" <> round("UnitPrice", 2)` = 0. Existencias en [0, 1000], pedido en [0, 100], reorden en [0, 50]. Descontinuados ≤ 10 % de 2001.
    - R05I, nombres: 20 nombres de SERVIDORES empiezan por «Servidor», «Switch» o «Almacenamiento NAS»; 20 de CLOUD, por «Máquina virtual», «Almacenamiento en la nube», «Base de datos» o «Respaldo».
    - R28F: en la lista observada, `confirmedBatches` e `inserted` nunca disminuyen.
    - R09I: los estados observados, mapeados a Pendiente = 0, EnProceso = 1 y Completada = 2, nunca disminuyen, y el último es Completada.
  - **Criterio de aceptación:** las pruebas pasan.
  - **Respaldo:** R05F, R06F, R05I, R28F, R09I.

- [x] 9.5 Agregar a `BulkLoadProcessingTests.cs` la prueba de interrupción (R23NF)
  - **Cambio:** en el mismo archivo, `sealed class FailingOnThirdBatchGenerator(ProductGenerator inner) : IProductGenerator`. En su tercera llamada a `Generate` cambia el nombre del primer producto por `new string('x', 41)`; en las demás delega en `inner`. La prueba usa una `ApiFactory` con `BulkLoadBatchSize = 500` y `ConfigureExtraServices = s => s.AddScoped<IProductGenerator>(sp => new FailingOnThirdBatchGenerator(new ProductGenerator(sp.GetRequiredService<IRandomSource>())))`.
  - **Prueba:** con N = 2000 termina `Fallida`, `confirmedBatches` 2, `inserted` 1000, `finishedAt` con valor, y el `count(*)` de productos de la carga es 1000 = 2 × 500.
  - **Criterio de aceptación:** la prueba pasa.
  - **Respaldo:** R23NF, R09I; diseño D9.

- [x] 9.6 Agregar a `BulkLoadProcessingTests.cs` la prueba de 100.000 (R05F, R04I)
  - **Cambio:** con el lote por defecto (5000) y la base de la prueba sin productos, pedir N = 100.000.
  - **Prueba:** responde 202 en menos de 1 s. Con `WaitUntilFinishedAsync` y un límite de 180 s, termina `Completada` con `inserted` 100000 y `confirmedBatches` 20, y `SELECT count(*) FROM "Products"` da 100000. Escribir con `ITestOutputHelper` la duración `finishedAt - startedAt`.
  - **Criterio de aceptación:** la prueba pasa; la duración aparece en la salida (`dotnet test --logger "console;verbosity=detailed"`).
  - **Respaldo:** R05F, R04I (parte de conteo).

- [x] 9.7 Crear `backend/tests/Catalog.IntegrationTests/Catalog/BulkLoadReplicaTests.cs` (R26NF)
  - **Preparación:** una sola base y tres `ApiFactory` sobre la misma `ConnectionString`, con `ReplicaName` "replica-a", "replica-b" y "replica-c" y `BulkLoadBatchSize = 1000`. Llamar `CreateClient()` en las tres para que arranquen sus procesos de fondo. Crear las categorías y el token con la primera.
  - **Prueba:** registrar 3 cargas de 20.000 a la vez (`Task.WhenAll` de 3 `POST`) y esperar a que las 3 terminen. Cada una queda `Completada`, con `inserted` 20000, `count(*)` de sus productos 20000 y `processedBy` dentro de {replica-a, replica-b, replica-c}. El total de productos es 60000.
  - **Criterio de aceptación:** `dotnet test` completo en verde. Con esto, el grupo 9 queda verde.
  - **Respaldo:** R26NF.

## 10. Eficiencia y cierre

- [x] 10.1 Crear `backend/tests/Catalog.IntegrationTests/Persistence/BulkLoadPerformanceTests.cs` (R01NF)
  - **Preparación:** base propia, usuario, categorías y una carga EnProceso por SQL. Generar antes de medir dos listas de 10.000 productos con `new ProductGenerator(new SystemRandomSource())`.
  - **Medición por lotes:** `Stopwatch` de dos `WriteBatchAsync` de 5.000 con `BulkLoadWriter`.
  - **Medición uno por uno:** `Stopwatch` de 10.000 `INSERT INTO "Products" (...) VALUES (...)` con parámetros, cada uno como comando independiente sobre una `NpgsqlConnection` abierta, sin transacción explícita (cada uno se confirma solo).
  - **Prueba:** `Assert.True(lotes * 10 <= unoPorUno)`. Escribir los dos tiempos con `ITestOutputHelper`.
  - **Criterio de aceptación:** la prueba pasa y los tiempos aparecen en la salida.
  - **Respaldo:** R01NF.

- [x] 10.2 Anotar los tiempos medidos en esta tarea
  - **Cambio:** ejecutar `dotnet test tests/Catalog.IntegrationTests --filter "BulkLoadPerformanceTests|BulkLoadProcessingTests" --logger "console;verbosity=detailed"` y escribir aquí, como subviñeta, el tiempo de 10.000 por lotes, el de 10.000 uno por uno, la razón entre ambos y la duración de la carga de 100.000.
  - **Criterio de aceptación:** las cuatro cifras quedan anotadas debajo de esta tarea.
  - **Respaldo:** R01NF («se reporta además el tiempo de 100.000, sin meta»).
  - **Medición (2026-12-12):**
    - 10.000 por lotes: 00:00:00.5916441 (0,59 s).
    - 10.000 uno por uno: 00:00:13.3161553 (13,32 s).
    - Razón uno por uno / lotes: 22,51×.
    - Carga de 100.000: 00:00:06.1638920 (6,16 s).

- [x] 10.3 Verificación final
  - **Comandos:** desde `backend/`: `dotnet build` (0 advertencias), `dotnet test`, `dotnet format --verify-no-changes`; desde la raíz: `openspec validate bloque-06-carga-masiva --strict`.
  - **Criterio de aceptación:** los cuatro terminan sin errores. Reporta los totales de pruebas unitarias y de integración.
  - **Respaldo:** definición de terminado de `docs/bloques/00_CONTEXTO.md`.

## Pendientes (fuera de este cambio)

- R04I, parte de tiempo, y las mediciones con k6 de R02NF y R39NF (heredadas del bloque 05): ya se pueden ejecutar con los 100.000 productos que genera este bloque.
- Fase 2 (S-18): cancelar, reintentar, deshacer, retomar tras una caída, estado Parcial, conteo de fallidos e importación CSV.

## Workflow follow-up

- Verificar el cambio con `/openspec-verify-change` y archivarlo con `/openspec-archive-change` tras la revisión.
