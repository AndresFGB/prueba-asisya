# Design

## Context

Del bloque 04 existen `ProductService`, `CategoryService`, sus repositorios con EF Core y `GET /products/{id}` y `GET /categories` anónimos. Del bloque 01, los B-tree sobre `ProductName`, `CategoryId` y `UnitPrice`; `PaginationOptions` (20/100) y `CacheOptions` (30 s) ya se leen y validan al arrancar, pero nadie los usa. PostgreSQL es la imagen `postgres:18-alpine`, que trae `pg_trgm`. Motivación en proposal.md; comportamiento en `specs/`.

## Goals / Non-Goals

**Goals:** el listado de `specs/listado-productos` y la caché de `specs/cache-consultas`, con un plan de consulta que se sostenga con 100.000 productos.

**Non-Goals:** medir con k6 (pendiente tras el bloque 06); paginación por cursor; caché compartida o del listado; índices compuestos mientras la medición no los pida (S-16).

## Decisions

- **D1. Contrato de `GET /products`.** Parámetros de consulta `page`, `pageSize`, `categoryId`, `minPrice`, `maxPrice`, `search`, `sortBy` (`name` | `price`) y `sortDirection` (`asc` | `desc`), sin distinguir mayúsculas en los valores de orden. Respuesta `{ items, page, pageSize, totalCount, totalPages }`, con `ProductResponse` del bloque 04 en `items` (incluye nombre e imagen de la categoría). *Alternativa:* `ProductSummary` más liviano; se descarta porque la SPA y el detalle comparten tipo y la categoría se trae con un join barato sobre 100 filas.

- **D2. Validación en dos niveles.** Lo fijo va con DataAnnotations en `ProductListQuery` (`[FromQuery]`): rangos de página y precio, `search` con `[StringLength(40)]` y `[NoNullCharacter]` (el carácter nulo haría fallar a PostgreSQL con 500), mínimo ≤ máximo con `IValidatableObject`. El máximo de página depende de la configuración, así que lo comprueba `ProductService` con `PaginationOptions` y el controlador lo convierte en `ValidationProblem`, como ya hace con la categoría inexistente. `sortBy` y `sortDirection` llegan como texto y se traducen a un enum por una lista cerrada: enlazar el enum directo aceptaría números como `sortBy=7`.

- **D3. Búsqueda: `ILIKE` con índice de trigramas.** El repositorio usa `EF.Functions.ILike(ProductName, "%" + escapado + "%", "\\")`, que EF Core envía como parámetro; antes se escapan `\`, `%` y `_` para que el texto sea literal (R06NF). La migración declara `HasPostgresExtension("pg_trgm")` y un índice GIN `gin_trgm_ops` con nombre propio sobre `ProductName`, aparte del B-tree I3. *Alternativas:* `lower(nombre) LIKE` con índice de expresión, que no sirve para «contiene»; búsqueda de texto completo, que busca palabras y no subcadenas (`serv` no encuentra «Servidor»); `citext`, que cambia el tipo de la columna (AD-04). *Límite conocido:* con menos de 3 caracteres el índice de trigramas no filtra y el plan recorre la tabla; con 100.000 filas se acepta y se confirma en la medición.

- **D4. Paginación por desplazamiento con desempate.** `ORDER BY campo, ProductId` en el mismo sentido, `OFFSET (page-1)*pageSize LIMIT pageSize`, y un `COUNT(*)` aparte con los mismos filtros. Sin orden pedido, `ORDER BY ProductId` (llave primaria). El orden de los nulos es el de PostgreSQL por defecto (último en ascendente, primero en descendente): así el B-tree de `UnitPrice` o `ProductName` se recorre en cualquier sentido y el desempate se resuelve con *incremental sort*, sin índices nuevos. El desplazamiento se calcula en `long`; si pasa de `int.MaxValue`, la página es vacía sin consultar filas. *Alternativa:* paginación por cursor (keyset), constante en páginas profundas pero sin «ir a la página N» ni total de páginas, que pide R07F; queda para millones de registros (R39NF, SRS fase 2). *Riesgo de la última página:* con 100.000 filas el `OFFSET` lee unas 100.000 entradas del índice; es lo que mide R39NF, y si no cumple, el primer paso es un índice compuesto `(UnitPrice, ProductId)` / `(ProductName, ProductId)`.

- **D5. Caché detrás de una abstracción de Application.** `ICatalogCache` (`GetOrCreateAsync(key, factory)`, `Remove(key)`) en `Catalog.Application`; `MemoryCatalogCache` en `Catalog.Infrastructure` sobre `IMemoryCache`, con expiración absoluta tomada de `CacheOptions`. Los servicios usan las llaves `product:{id}` y `categories`; un resultado nulo no se guarda. Cada acierto y cada fallo se registra en `Debug` y, como EF Core registra cada comando en `Information`, la segunda consulta deja ver que no hubo SQL. *Por qué no `IMemoryCache` directo en los servicios:* simularlo con Moq es frágil y su reloj es real; con la interfaz, las unitarias no usan caché ni reloj reales. *Alternativa:* decorador del repositorio; se descarta porque la invalidación pertenece al caso de uso que escribe.

- **D6. Invalidación después de escribir.** `ProductService` quita `product:{id}` tras actualizar o eliminar con éxito; `CategoryService` quita `categories` tras crear. Crear un producto no invalida nada: su identificador es nuevo y el listado no se cachea. Las categorías no se editan en la entrega 1, así que el detalle de un producto no cambia por su categoría. La carga masiva (bloque 06) solo inserta.

- **D7. El listado no se cachea.** Cada combinación de filtros sería una entrada distinta, con poca reutilización y riesgo de memoria; su rapidez la dan los índices (D3, D4).

## Risks / Trade-offs

- [Otra réplica devuelve un dato viejo hasta 30 s] → Aceptado y documentado (AD-08, AA-04); Redis en la nube.
- [`COUNT(*)` en cada página cuesta tanto como recorrer los filtrados] → Con 100.000 filas e índices entra en la meta según la estimación; se confirma con k6 tras el bloque 06.
- [Total y página en dos consultas sin transacción: una escritura entre ambas descuadra el total] → Aceptado; el total es orientativo para la paginación.
- [Avalancha: varias peticiones simultáneas al mismo detalle vencido van todas a la base] → Aceptado con 30 s de vida y consultas por llave primaria.
- [Búsquedas de 1 o 2 caracteres sin índice] → Ver D3; se mide en R39NF.
- [Crear la extensión exige privilegios] → El usuario de la base en Docker es dueño; el servicio `migrate` del bloque 09 usa el mismo.

## Migration Plan

1. `dotnet ef migrations add AddProductNameTrigramIndex -p src/Catalog.Infrastructure -s src/Catalog.Api` desde `backend/`; revisar que solo cree la extensión y el índice.
2. `dotnet ef database update` en la base de desarrollo; las pruebas de integración la aplican solas.
3. Reversión: el `Down` elimina el índice y la extensión; el código del listado sigue funcionando sin índice, solo más lento.
