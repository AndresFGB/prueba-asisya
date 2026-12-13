# Tasks

## 1. Modelo de datos

- [x] 1.1 `Catalog.Domain/Entities/{Customer,Employee,Shipper}.cs`: entidades de ED-08, ED-09 y ED-10 sin atributos; la solución compila (R12I, R13I, R14I)
- [x] 1.2 `Persistence/Configurations/{Customer,Employee,Shipper}Configuration.cs` y `CatalogDbContext.cs`: columnas, longitudes, índices y llave `ReportsTo` (R12I, R13I, R14I)
- [x] 1.3 `Persistence/Migrations/*_AddSalesMasters.cs`: crea las tablas y siembra jefe, tres vendedores y tres transportadoras (R13I, R14I)
- [x] 1.4 `IntegrationTests/Schema/{SchemaColumnsTests,SchemaIndexesTests,SalesSeedTests}.cs`: columnas, índices y semilla en verde (R12I, R13I, R14I)

## 2. Proveedores

- [x] 2.1 `Application/Common/{NamedPageQuery,PageWindow}.cs`: consulta paginada con búsqueda y cálculo de página (R55F, R60F)
- [x] 2.2 `Application/Suppliers/*`: DTOs, mapeo, interfaz y `SupplierService`; `UnitTests/Suppliers/SupplierServiceTests.cs` en verde (R54F–R56F)
- [x] 2.3 `Persistence/{LikePatterns,SupplierRepository}.cs`, `DependencyInjection.cs`: búsqueda escapada y paginada (R55F)
- [x] 2.4 `Api/Controllers/SuppliersController.cs`, `Program.cs`: 201, 200, 400 y 404 con token (R54F–R56F)
- [x] 2.5 `IntegrationTests/Catalog/SupplierApiTests.cs` y `OpenApiTests.cs`: criterios de R54F, R55F y R56F y 401 en verde

## 3. Clientes

- [x] 3.1 `Application/Customers/*` y `UnitTests/Customers/CustomerServiceTests.cs` (R59F–R61F)
- [x] 3.2 `Persistence/CustomerRepository.cs`, `Api/Controllers/CustomersController.cs` y registros (R59F–R61F)
- [x] 3.3 `IntegrationTests/Catalog/CustomerApiTests.cs` y `OpenApiTests.cs`: criterios de R59F, R60F y R61F en verde

## 4. Empleados y transportadoras

- [x] 4.1 `Application/{Employees,Shippers}/*` y sus pruebas unitarias (R62F, R63F)
- [x] 4.2 `Persistence/{Employee,Shipper}Repository.cs`, `Api/Controllers/{Employees,Shippers}Controller.cs` y registros (R62F, R63F)
- [x] 4.3 `IntegrationTests/Catalog/SeededDataApiTests.cs` y `OpenApiTests.cs`: jerarquía, transportadoras y 401 en verde (R62F, R63F)

## 5. Proveedor del producto

- [x] 5.1 `Application/Products/*`: `SupplierId` en la petición, el servicio y el filtro; pruebas unitarias en verde (R57F, R58F)
- [x] 5.2 `ProductRepository.cs`, `ProductsController.cs`: filtro `supplierId` y 400 por proveedor inexistente (R57F, R58F)
- [x] 5.3 `IntegrationTests/Catalog/ProductSupplierApiTests.cs` y `OpenApiTests.cs`: criterios de R57F y R58F en verde
- [x] 5.4 `frontend/src/{api/products.ts,products/productSchema.ts}` y su prueba: la edición conserva el proveedor (R57F)

## 6. Cierre

- [x] 6.1 `README.md` y `docs/ARQUITECTURA.md`: endpoints y tablas nuevas (R19NF)
- [x] 6.2 Build, pruebas y formato del back; lint, formato, pruebas y build de la SPA; todo en verde
