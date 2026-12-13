## 1. Modelo y migración

- [x] 1.1 `BulkLoad.cs`, `BulkLoadStatus.cs`, `BulkLoadConfiguration.cs`, migración `AddBulkLoadControl`: estados y columnas `Seed`, `SourceIp`, `CancelRequested`, `LeaseUntil`, `ResumeCount`, `DoneBatches`. Criterio: esquema de ED-05 y filas existentes migradas. (R24NF, R31F, R10I)

## 2. Procesamiento recuperable

- [x] 2.1 `IProductGenerator.cs`, `ProductGenerator.cs`, `IRandomSourceFactory.cs`: generación por semilla y lote. Criterio: misma semilla, mismos productos. (R24NF)
- [x] 2.2 `BulkLoadOptions.cs`, validador, `appsettings.json`: `LeaseSeconds`. (R24NF)
- [x] 2.3 `BulkLoadResume.cs`, `BulkLoadQueue.cs`: tomar vencidas, contar y auditar la reanudación. (R24NF, R46NF)
- [x] 2.4 `IBulkLoadWriter.cs`, `BulkLoadWriter.cs`: lote idempotente, aislamiento de filas, fallo de lote, arrendamiento y estado final. (R25NF, R30F, R45NF)
- [x] 2.5 `BulkLoadProcessor.cs`, `OrderBulkLoadProcessor.cs`, `OrderBulkLoadStore.cs`: solo pendientes, seguir tras un lote fallido, parar al cancelar. (R31F, R32F, R24NF)
- [x] 2.6 Pruebas unitarias y de integración de cola, escritor, procesadores y generador. (R24NF, R25NF, R45NF)

## 3. API de control

- [x] 3.1 `IBulkLoadRepository.cs`, `BulkLoadRepository.cs`, `BulkLoadService.cs`: listar. (R29F)
- [x] 3.2 Los mismos: cancelar y reintentar, auditados. (R31F, R32F)
- [x] 3.3 Los mismos: deshacer con descontinuados. (R33F, R73F, R25F)
- [x] 3.4 `BulkLoadsController.cs`, `AuditNames.cs`, `OpenApiTests.cs`: cuatro endpoints. (R29F–R33F)
- [x] 3.5 `BulkLoadServiceTests.cs`, `BulkLoadControlTests.cs`: criterios de aceptación. (R29F–R33F, R73F, R30F, R46NF)

## 4. SPA

- [x] 4.1 `api/bulkLoads.ts`, `components/usePolling.ts`: endpoints y consulta periódica. (R47F)
- [x] 4.2 `pages/BulkLoadPage.tsx`: rango, lista, avance y errores. (R46F, R47F)
- [x] 4.3 `components/BulkLoadActions.tsx`: acciones por estado y deshacer con motivo. (R48F)
- [x] 4.4 `BulkLoadPage.test.tsx`, `AuditPage.tsx`. (R46F–R48F)

## 5. Documentación y cierre

- [x] 5.1 `docs/SRS.md` 1.3, `docs/ARQUITECTURA.md` (AA-02), `README.md`. (R24NF)
- [x] 5.2 Build, pruebas y formato del back; lint, formato, pruebas y build de la SPA.
