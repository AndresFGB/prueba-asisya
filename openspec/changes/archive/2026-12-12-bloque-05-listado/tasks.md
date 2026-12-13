# Tasks

Todos los comandos de .NET se ejecutan desde `backend/`.

## 1. Índice de trigramas

- [x] 1.1 En `ProductConfiguration` y `CatalogDbContext`: extensión `pg_trgm` e índice GIN `gin_trgm_ops` con nombre propio sobre `ProductName` (D3); generar la migración `AddProductNameTrigramIndex` y revisar que solo cree la extensión y el índice; verificar que `dotnet ef migrations has-pending-model-changes` no reporta cambios
- [x] 1.2 Ajustar `SchemaIndexesTests` para contar solo los B-tree y agregar la prueba del índice de trigramas y la extensión, y una prueba de plan (`EXPLAIN` con unos miles de filas insertadas por SQL) que use el índice en `ILIKE '%serv%'`; verificar que pasan con `dotnet test tests/Catalog.IntegrationTests --filter Schema`

## 2. Consulta del listado en Application

- [x] 2.1 `ProductListQuery` (D1, D2) con DataAnnotations e `IValidatableObject`, la traducción de `sortBy`/`sortDirection` a enums por lista cerrada, y `PagedResponse<T>`; verificar con pruebas unitarias de valores por defecto, rangos, mínimo > máximo, 41 caracteres, carácter nulo, valores de orden permitidos (en cualquier combinación de mayúsculas) y no permitidos, incluido `ProductName; DROP TABLE "Products"`
- [x] 2.2 `IProductRepository.ListAsync` con un criterio de consulta propio de Application y `ProductService.ListAsync` con `PaginationOptions`: tamaño mayor que el máximo configurado como error de validación, cálculo del desplazamiento en `long` con página vacía si desborda, total de páginas y mapeo a `ProductResponse`; verificar con pruebas unitarias con Moq (máximo configurado en 50, página 2 de 45 registros, página más allá del final, desbordamiento sin llamar al repositorio)

## 3. Repositorio y endpoint

- [x] 3.1 `ProductRepository.ListAsync`: filtros por categoría y precio inclusivos, `ILike` con escape de `\`, `%` y `_`, orden con `ProductId` como desempate en el mismo sentido y orden por `ProductId` por defecto, `COUNT(*)` con los mismos filtros, `AsNoTracking` e `Include` de la categoría (D3, D4); verificar con las pruebas de 3.2
- [x] 3.2 `GET /products` anónimo en `ProductsController` con `[FromQuery]` y `ValidationProblem` para el error del servicio; verificar con pruebas de integración: página 2 de 45 (registros 21–40, total 45, 3 páginas), valores por defecto, página fuera de rango, 400 por tamaño 101 y por tamaño 51 con `Pagination__MaxPageSize=50`, 0/negativo/no numérico, filtro SERVIDORES con total igual al `COUNT` en SQL, categoría inexistente, rango 100–500 inclusive y extremos sueltos, rango inválido, búsqueda «serv» en varias combinaciones de mayúsculas, comodines `0%` y `_` literales, caracteres especiales sin 500, recorrido completo de todas las páginas con precios y nombres repetidos ordenando por precio y por nombre en ambos sentidos (cada producto exactamente una vez), precio vacío al final en ascendente y al principio en descendente, y sin token 200
- [x] 3.2b Contrato (SRS 0.6): pruebas de integración de la especificación OpenAPI con los siete nombres de parámetro, sus valores por defecto y la forma de la respuesta en camelCase; verificar que pasan con `dotnet test tests/Catalog.IntegrationTests --filter OpenApi`
- [x] 3.3 Inyección (R06NF): pruebas de integración con `' OR 1=1 --` en la búsqueda (0 resultados y conteo de filas igual antes y después) y en `sortBy` (400 y tabla intacta); agregar los casos nuevos del listado a la batería de `InvalidInputTests` (0 respuestas 500, `application/problem+json`); verificar que la especificación OpenAPI documenta `GET /products` como anónimo con sus parámetros y el 400

## 4. Caché

- [x] 4.1 `ICatalogCache` en `Catalog.Application` y `MemoryCatalogCache` en `Catalog.Infrastructure` sobre `IMemoryCache`, con expiración de `CacheOptions`, sin guardar nulos y con registro en `Debug` de aciertos y fallos (D5); registrarla en `AddInfrastructure`; verificar que la prueba de arquitectura sigue pasando
- [x] 4.2 `ProductService.GetAsync` y `CategoryService.ListAsync` con la caché, e invalidación tras `UpdateAsync`/`DeleteAsync` con éxito y tras crear una categoría (D6); verificar con pruebas unitarias con Moq: llaves usadas, que un fallo de escritura (404, 409) no invalida y que crear un producto no invalida
- [x] 4.3 Pruebas de integración de `cache-consultas`: tras la primera consulta del detalle se cambia la fila por SQL directo y la segunda devuelve el dato anterior (no fue a la base); con `Cache__DurationSeconds=1` el dato nuevo aparece al expirar; un 404 seguido de una inserción por SQL responde 200; actualizar y eliminar por la API se reflejan de inmediato; lo mismo para el listado de categorías y la creación de una categoría; el listado de productos refleja un producto recién creado; verificar que pasan

## 5. Cierre

- [x] 5.1 Revisar con `EXPLAIN (ANALYZE)` sobre unos 100.000 productos insertados con `generate_series` en la base de desarrollo las consultas de R39NF (búsqueda «serv», orden por nombre y por precio, última página) y anotar en esta tarea los planes y tiempos como referencia previa a k6, sin cambiar índices salvo que el plan haga un recorrido secuencial evitable
  - Datos: 100.000 productos con `generate_series`, 20.000 coinciden con «serv»; `ANALYZE "Products"` ejecutado. PostgreSQL 18, con las páginas ya en memoria (`shared hit`), salvo que se indique otra cosa.
  - Búsqueda «serv», página (`WHERE "ProductName" ILIKE '%serv%' ORDER BY "ProductId" LIMIT 20`): `Index Scan` de `PK_Products` con el filtro, 20 filas en **0,28 ms** (3 buffers); el planificador prefiere recorrer en orden de identificador y cortar al encontrar 20.
  - Búsqueda «serv», total (`SELECT count(*) ... ILIKE` sin el join): `Bitmap Index Scan` de `IX_Products_ProductName_Trgm` + `Bitmap Heap Scan`, 20.000 filas en **16,6 ms** (873 buffers). El índice de trigramas se usa.
  - Orden por nombre (`ORDER BY "ProductName", "ProductId" LIMIT 20`): `Index Scan` de `IX_Products_ProductName` + `Incremental Sort`, 20 filas en **0,31 ms** (18 buffers).
  - Orden por precio (`ORDER BY "UnitPrice", "ProductId" LIMIT 20`): `Index Scan` de `IX_Products_UnitPrice` + `Incremental Sort`, 20 filas en **0,18 ms** (29 buffers); los precios nulos van al final en ascendente.
  - Última página (`ORDER BY "ProductId" LIMIT 20 OFFSET 99980`, con el `LEFT JOIN` de la categoría): `Seq Scan` de `Products` + `Hash Left Join` + `Sort` externo (3,2 MB en disco), **64,5 ms** en la repetición. El recorrido secuencial lo impone el desplazamiento profundo: hay que descartar 99.980 filas antes de devolver 20. No se añade índice; el tiempo queda por debajo de los 300 ms de R39NF y, si k6 no lo cumple, D4 propone índices compuestos o paginación por clave.
  - Nota: el recuento del listado sin filtros (`count(*)`) resolvió con `Index Only Scan` de `IX_Products_SupplierId` en 19,0 ms; es el costo fijo del total en cada página.
- [x] 5.2 Correr `dotnet build` (0 advertencias), `dotnet test`, `dotnet format --verify-no-changes` y `openspec validate bloque-05-listado`; verificar que todo termina sin errores

## Pendientes (después del bloque 06)

- R02NF: prueba de carga con k6, 50 usuarios virtuales durante 60 s sobre 100.000 productos generados por la carga masiva; p95 ≤ 300 ms y 0 % de errores (S-06, S-07).
- R39NF: repetir el escenario de R02NF buscando «serv», ordenando por nombre, ordenando por precio y pidiendo la última página; p95 ≤ 300 ms en cada caso. Si la última página no cumple, probar los índices compuestos de D4.
- Guardar el script de k6 y sus resultados en el repositorio para el README (bloque 10).

**Resultados (2026-12-12, k6 v2.4.0, 50 usuarios virtuales, 60 s por escenario, 100.000 productos generados por la carga masiva, 0 % de errores en todos).** Script: `backend/tests/perf/list-products.js`; condiciones en la sección 8 de `docs/VERIFICACION_PRUEBAS.md`.

| Requisito | Escenario | p95 | Meta | Resultado |
|---|---|---|---|---|
| R02NF | Listado, primera página | 169,91 ms | ≤ 300 ms | Cumple |
| R39NF | Búsqueda «serv» | 470,77 ms | ≤ 300 ms | **No cumple** (+170,77 ms) |
| R39NF | Orden por nombre | 208,39 ms | ≤ 300 ms | Cumple |
| R39NF | Orden por precio | 170,50 ms | ≤ 300 ms | Cumple |
| R39NF | Última página (5.000) | 446,35 ms | ≤ 300 ms | **No cumple** (+146,35 ms) |

## Workflow follow-up

- Verificar el cambio con `/openspec-verify-change` y archivarlo con `/openspec-archive-change` tras la revisión.
