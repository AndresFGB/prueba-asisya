# Tasks

## 1. Modelo de datos

- [x] 1.1 `Domain/Entities/{AuditLog,Product}.cs`, configuraciones, `CatalogDbContext.cs` y migración `AddAudit` (R07I, R08I)
- [x] 1.2 `BulkLoadProcessor.cs` y `BulkLoadWriter.cs`: autoría y posición en la carga (R08I)
- [x] 1.3 Pruebas de esquema, índices y del procesador en verde (R07I, R08I)

## 2. Registro

- [x] 2.1 `Application/Audit/*`: `IAuditTrail`, `IAuditContext`, acciones y fotos de producto y categoría (R22F, R24F)
- [x] 2.2 `Persistence/AuditTrail.cs` y `Api/Audit/HttpAuditContext.cs`: transacción y evento de fallo (R29NF)
- [x] 2.3 `ProductService`, `CategoryService`, `BulkLoadService`, `AuthService` y sus pruebas unitarias (R22F–R24F)

## 3. Motivo

- [x] 3.1 `ProductsController.cs`: `reason` obligatorio en `DELETE`, opcional en `PUT`; pruebas existentes al día (R25F, R26F)

## 4. Consulta e inmutabilidad

- [x] 4.1 `Application/Audit/{AuditQuery,AuditService}.cs`, `AuditRepository.cs`, `AuditController.cs` (R27F)
- [x] 4.2 `Persistence/AppDatabaseRole.cs`, `DatabaseInitializer.cs`, `docker-compose.yml`, `.env.example` (R28NF)
- [x] 4.3 `IntegrationTests/Catalog/{AuditApiTests,AuditRoleTests}.cs` y `OpenApiTests.cs`: criterios en verde (R22F–R29NF)

## 5. SPA

- [x] 5.1 `ProductListPage.tsx` y su prueba: eliminar con motivo (R49F)
- [x] 5.2 `api/audit.ts`, `AuditPage.tsx` y su prueba: filtros y detalle (R50F)

## 6. Cierre

- [x] 6.1 `docs/SRS.md`, `docs/ARQUITECTURA.md`, `README.md` (R19NF)
- [x] 6.2 Build, pruebas y formato del back y de la SPA; levantar Compose y comprobar el rechazo del `DELETE` sobre la auditoría
