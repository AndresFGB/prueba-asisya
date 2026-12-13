# Tasks

## 1. Modelo de datos

- [x] 1.1 `Domain/Entities/{BulkLoad,BulkLoadTarget,BulkLoadError}.cs`: destino, fallidos y error (R10I, R71F); `BulkLoadTests.cs` en verde
- [x] 1.2 `Persistence/Configurations/BulkLoad*.cs`, `CatalogDbContext.cs` y migración `AddOrderBulkLoads`: columnas, CHECK y llaves (R10I)
- [x] 1.3 `IntegrationTests/Schema/*`: columnas y restricciones en verde (R10I)

## 2. Ventas en masa

- [x] 2.1 `Application/BulkLoads/{OrderDraft,OrderGenerator,OrderAllocation}.cs` con sus pruebas unitarias: órdenes aleatorias y reparto de existencias sin negativos (R71F, R43NF)
- [x] 2.2 `Application/BulkLoads/{BulkLoadService,OrderBulkLoadProcessor,BulkLoadResponse,BulkLoadMappings}.cs` e interfaces, con sus pruebas: 409 sin datos, lotes y errores en la respuesta (R71F)
- [x] 2.3 `Persistence/{OrderBulkLoadWriter,BulkLoadRepository}.cs`, registros: lote en una transacción y tope de errores (R71F, R23NF)
- [x] 2.4 `Api/{Controllers/BulkLoadsController,BulkLoads/BulkLoadWorker,Program}.cs`: endpoint 202 y despacho por destino (R71F)
- [x] 2.5 `IntegrationTests/Catalog/OrderBulkLoadTests.cs` y `OpenApiTests.cs`: 1.000 órdenes cuadran, sin negativos, tope de errores (R71F)

## 3. Reportes

- [x] 3.1 `Application/Reports/{ReportQueries,ReportResponses,IReportRepository,ReportService}.cs` y `ReportServiceTests.cs` en verde (R69F, R70F)
- [x] 3.2 `Persistence/ReportRepository.cs`, `Controllers/ReportsController.cs` y registros (R69F, R70F)
- [x] 3.3 `IntegrationTests/Catalog/ReportApiTests.cs`: coincide con SQL directo, excluye canceladas, filtros, 400 y 401 (R69F, R70F)
- [x] 3.4 `IntegrationTests/Persistence/ReportPerformanceTests.cs`: 100.000 líneas generadas, 20 consultas, p95 ≤ 1 s (R44NF)

## 4. SPA

- [x] 4.1 `src/api/reports.ts`, `src/pages/ReportsPage.tsx`, `App.tsx`, `AppLayout.tsx`: pantalla con filtros (R77F)
- [x] 4.2 `src/pages/ReportsPage.test.tsx`: cambiar el rango actualiza ambos reportes (R77F)

## 5. Cierre

- [x] 5.1 `docs/SRS.md` (ED-05, historial), `docs/ARQUITECTURA.md` y `README.md`: endpoints y tablas (R19NF)
- [x] 5.2 Build, pruebas y formato del back; lint, formato, pruebas y build de la SPA
