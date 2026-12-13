# Tareas: bloque 18

Cada grupo termina con `dotnet build`, `dotnet test` y `dotnet format --verify-no-changes` en verde (o sus
equivalentes de la SPA).

## 1. Puerto de fuente de datos (R34NF)

- [x] 1.1 `Application/BulkLoads/IProductSource.cs` (nuevo): puerto, lector, lote y excepción con código. Criterio: compila sin referencias a formatos. R34NF
- [x] 1.2 `Application/BulkLoads/GeneratorProductSource.cs` (nuevo): generador, semilla y categorías salen del procesador. Criterio: mismas semillas y código `SinCategorias`. R34NF, R06F
- [x] 1.3 `Application/BulkLoads/IBulkLoadWriter.cs` e `Infrastructure/Persistence/BulkLoadWriter.cs`: recibe las filas rechazadas; COPY incluye `SupplierID` y admite `QuantityPerUnit` vacío. Criterio: pruebas del escritor verdes. R30F
- [x] 1.4 `Application/BulkLoads/BulkLoadProcessor.cs` y `Api/Program.cs`: depende solo de `IProductSource`. Criterio: `BulkLoadProcessorTests` adaptadas y una con fuente simulada. R34NF

## 2. Importación (R34F)

- [x] 2.1 `Domain/Entities/BulkLoad.cs`, `BulkLoadConfiguration.cs` y migración: `FilePath`, origen `CSV`. Criterio: pruebas de esquema verdes. R34F
- [x] 2.2 `Application/Options/BulkLoadOptions.cs` y validador: `ImportDirectory`. Criterio: vacío impide arrancar. R34F
- [x] 2.3 `Infrastructure/Csv/CsvReader.cs` y `ProductCsv.cs` (nuevos): lector RFC 4180 y columnas. Criterio: pruebas de comillas, saltos, BOM, registro gigante y UTF-8 inválido. R34F
- [x] 2.4 `Infrastructure/Csv/CsvProductSource.cs` e `ImportFileStore.cs` (nuevos) más puertos `IProductFileSource`, `IImportFileStore`. Criterio: inspección y errores por línea probados. R34F, R27NF
- [x] 2.5 `BulkLoadService.ImportAsync`, `BulkLoadsController` y `AuditActions.Import`. Criterio: 202, 400 y 401; un evento «Importar». R34F, R22F
- [x] 2.6 `IntegrationTests/Catalog/CsvImportTests.cs` (nuevo): 10.000 válidas, fila 7.342, 400 y deshacer. Criterio: verdes. R34F, R45NF
- [x] 2.7 `IntegrationTests/Catalog/OpenApiTests.cs`: la ruta nueva. Criterio: verde. R41F

## 3. Exportación (R35F)

- [x] 3.1 `Application/Products/IProductRepository.cs` y `ProductRepository.cs`: `StreamAsync` con los filtros del listado. Criterio: pruebas del listado verdes. R35F
- [x] 3.2 `Infrastructure/Csv/CsvProductExporter.cs` (nuevo) y puerto `IProductExporter`. Criterio: prueba de escape y fórmulas, ida y vuelta. R35F, R27NF
- [x] 3.3 `ProductService.ExportAsync` y `ProductsController` (`GET /products/export`). Criterio: 401 sin token; sin buffering. R35F
- [x] 3.4 `IntegrationTests/Catalog/CsvExportTests.cs` (nuevo) y `OpenApiTests.cs`: 100.000 → 100.001 líneas y filtro. Criterio: verdes. R35F

## 4. SPA (R52F, R53F)

- [x] 4.1 `frontend/src/api/bulkLoads.ts`, `components/ImportCsvForm.tsx`, `pages/BulkLoadPage.tsx` y su prueba. Criterio: sube un `.csv` y no envía otra extensión. R52F
- [x] 4.2 `frontend/src/api/products.ts`, `pages/ProductListPage.tsx` y su prueba. Criterio: descarga con los filtros y sin `page`. R53F

## 5. Despliegue, medición y documentos

- [x] 5.1 `docker-compose.yml`, `docker/api.Dockerfile`, `.env.example`: volumen `imports`. Criterio: importar dentro de Compose termina Completada. R34F, R24NF
- [x] 5.2 `docker/nginx/default.conf.template`: límite de subida y `proxy_buffering off`. Criterio: sube más de 1 MB por Nginx. R34F, R35F
- [x] 5.3 `docker/pruebas/verificar-memoria.sh` (nuevo): pico con 100.000 y 1.000.000. Criterio: diferencia menor al 20 % en importación y exportación. R27NF
- [x] 5.4 `docs/SRS.md` (contrato del CSV), `docs/ARQUITECTURA.md` y `README.md`. Criterio: coinciden con el código. R34F, R35F
