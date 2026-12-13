# Design

## Context

Del bloque 05 existen `ProductsController`, `ProductService`, la caché y el índice de trigramas. `BulkLoadOptions` (MaxProducts 100.000, BatchSize 5.000, MaxErrors 1.000) ya se lee y valida. `TimeProvider.System` está registrado (`SecurityRegistration`). El JWT lleva el identificador del usuario en `sub`, y `MapInboundClaims = false`, así que el claim se lee como `sub`. Las pruebas de integración usan `ApiFactory` sobre una base propia por prueba. Motivación en proposal.md; comportamiento en `specs/`.

## Goals / Non-Goals

**Goals:** la carga de `specs/carga-masiva` con un diseño que un ejecutor sin contexto pueda seguir paso a paso.

**Non-Goals:** todo lo de fase 2 de ED-05 (`SourceIp`, `FilePath`, `Seed`, `Failed`, `CancelRequested`, `LeaseUntil`, `ResumeCount`); el estado Parcial; usar `MaxErrors`; mediciones con k6.

## Decisions

- **D1. Contrato.** El cuerpo es `{ "count": N }`. La respuesta de los dos endpoints es `BulkLoadResponse` (ver spec), y el 202 lleva `Location: /api/products/bulk-loads/{id}` (`AcceptedAtAction`). `status` es el nombre del enum en la base y en el JSON: `Pendiente`, `EnProceso`, `Completada`, `Fallida`, igual que el diagrama de estados del SRS. Se anota en `docs/SRS.md` 0.7 (tarea 1.1). *Alternativa:* códigos en inglés; se descarta para coincidir con el SRS y con lo que mostrará la SPA.

- **D2. Validación como en el listado.** `GenerateBulkLoadRequest.Count` es `int?` con `[Required]` y `[Range(1, int.MaxValue)]` (400 automático de `[ApiController]`). El máximo configurado lo comprueba `BulkLoadService` y el controlador lo devuelve como `ValidationProblem`. Las categorías se buscan por nombre exacto (`SERVIDORES`, `CLOUD`; la unicidad U1 distingue mayúsculas). Si falta alguna responde 409 antes de insertar nada.

- **D3. Entidad y tabla.** `BulkLoad` (Domain) con el factory `BulkLoad.Request(requestedBy, requested, batchSize, requestedAtUtc)`, que calcula `TotalBatches = ceil(requested / batchSize)` y deja la carga Pendiente con origen `Generador`. Tabla `BulkLoads` con CHECK de estado (4 valores), CHECK `Requested > 0`, `BatchSize > 0`, y una llave foránea a `Users`. `Products.BulkLoadId` es una llave foránea opcional con `Restrict`; su índice, creado por convención, entra en el requisito S-16. Las fechas son `DateTime` en UTC (`timestamp with time zone`).

- **D4. La tabla como cola (R26NF).** Una sola sentencia toma la carga y la marca, sin ventana entre leer y actualizar:
  `UPDATE "BulkLoads" SET "Status"='EnProceso', "ProcessedBy"=@replica, "StartedAt"=@now WHERE "BulkLoadId" = (SELECT "BulkLoadId" FROM "BulkLoads" WHERE "Status"='Pendiente' ORDER BY "BulkLoadId" LIMIT 1 FOR UPDATE SKIP LOCKED) RETURNING *`.
  Se ejecuta con `NpgsqlCommand` sobre la conexión del `DbContext` y con parámetros. *Alternativa:* leer con `FOR UPDATE` y actualizar en otra sentencia dentro de una transacción; es equivalente pero con más pasos para el ejecutor.

- **D5. Un lote = una transacción (R23NF, R01NF).** `BulkLoadWriter.WriteBatchAsync` abre una transacción, ejecuta `COPY "Products" ("ProductName","CategoryId","QuantityPerUnit","UnitPrice","UnitsInStock","UnitsOnOrder","ReorderLevel","Discontinued","BulkLoadId") FROM STDIN (FORMAT BINARY)` con `NpgsqlDbType` explícito por columna, actualiza `ConfirmedBatches + 1` e `Inserted + n` con `WHERE "Status"='EnProceso'` y confirma. **Valores explícitos:** una columna incluida en la lista de COPY toma lo que se envía; si se envía nulo queda nulo y no se aplica su DEFAULT. Solo las columnas que quedan fuera de la lista reciben su DEFAULT. Por eso el generador llena todos los campos y el escritor rechaza con `ArgumentException`, antes de abrir la transacción, un producto con algún campo nulo. `SupplierId` queda fuera de la lista y por eso queda vacío (S-03).

- **D6. Procesamiento en Application.** `BulkLoadProcessor.ProcessAsync(load)` busca las dos categorías y luego, por cada lote desde `ConfirmedBatches` hasta `TotalBatches`, genera `min(BatchSize, Requested − i·BatchSize)` productos y llama al escritor. Al final llama a `CompleteAsync`. Ante cualquier excepción llama a `FailAsync` y la registra; ante `OperationCanceledException` no cambia el estado, así que la carga queda EnProceso (S-18). En la entrega 1, Fallida cubre también el caso con lotes confirmados (el SRS reserva Parcial para la fase 2); se aclara en el SRS 0.7. Las dependencias son interfaces de Application (`IBulkLoadWriter`, `IProductGenerator`, `ICategoryRepository`, `TimeProvider`), así que las pruebas unitarias usan Moq.

- **D7. Generador (R05I, R20NF).** `ProductGenerator : IProductGenerator` en Application recibe `IRandomSource` (`int Next(int minInclusive, int maxExclusive)`); la implementación real, `SystemRandomSource`, usa `Random.Shared`. Las reglas son:
  - Categoría: `Next(0, 2)`.
  - Precio: `Next(100, 1_000_001) / 100m`.
  - Existencias: `Next(0, 1001)`. Pedido: `Next(0, 101)`. Reorden: `Next(0, 51)`.
  - Descontinuado: `Next(0, 20) == 0`, un 5 % esperado, con margen holgado frente al tope del 10 %.
  - Cantidad por unidad: `1 unidad` (SERVIDORES) o `1 mes` (CLOUD).
  - Nombre: una plantilla de la categoría con valores elegidos al azar, de 40 caracteres como máximo.

- **D8. Proceso de fondo en Api.** `BulkLoadWorker : BackgroundService` en `Catalog.Api/BulkLoads` (Api ya trae los paquetes de hosting y Infrastructure no). En un ciclo crea un ámbito de servicios, intenta tomar una carga y la procesa; si no hay, espera `PollIntervalMilliseconds` (2.000 por defecto) con el `TimeProvider`. Captura toda excepción que no sea de cancelación, para no detener el host. La réplica se identifica con `BulkLoad:ReplicaName` o, si está vacío, con `Environment.MachineName` (el hostname del contenedor en el bloque 09).

- **D9. Pruebas de integración con el proceso real.** `ApiFactory` expone `BulkLoadBatchSize`, `PollIntervalMilliseconds` (100 en pruebas) y `ReplicaName`. Para R23NF se reemplaza `IProductGenerator` con `ConfigureTestServices` por uno que, en el tercer lote, genera un nombre de 41 caracteres: la base rechaza el COPY y la transacción se deshace de verdad. R26NF usa tres `ApiFactory` sobre la misma base con nombres de réplica distintos.

- **D10. Sin caché nueva.** Las cargas solo insertan productos nuevos. El detalle cacheado no cambia y el listado no se cachea (bloque 05, D6–D7).

## Risks / Trade-offs

- [Una carga queda EnProceso para siempre si la réplica cae] → Aceptado en la entrega 1 (S-18); arrendamiento y reanudación son de la fase 2.
- [El sondeo cada 2 s agrega una consulta por réplica] → Consulta por estado sobre una tabla pequeña; se ajusta por configuración.
- [La prueba de R01NF mide tiempos en CI] → La razón 10× es holgada (COPY suele ser más de 50× más rápido); se reportan los tiempos con `ITestOutputHelper`.
- [Las pruebas de 100.000 productos alargan la suite] → Son unas pocas (R05F, R04I); el resto usa cargas pequeñas con lotes pequeños.
- [Cada `ApiFactory` corre ahora un proceso de fondo] → Sin cargas pendientes, solo consulta la cola; el límite de conexiones del contenedor ya es 500.

## Migration Plan

1. `dotnet ef migrations add AddBulkLoads -p src/Catalog.Infrastructure -s src/Catalog.Api` desde `backend/`; revisar que solo cree `BulkLoads`, la columna `Products.BulkLoadId`, sus llaves foráneas e índices.
2. `dotnet ef database update` en la base de desarrollo.
3. Reversión: el `Down` elimina la llave foránea y la columna `BulkLoadId` y luego la tabla, sin tocar los productos existentes.
