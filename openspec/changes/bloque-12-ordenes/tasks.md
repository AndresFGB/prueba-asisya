# Tasks

## 1. Modelo de datos

- [x] 1.1 `Domain/Entities/{Order,OrderDetail,OrderStatus}.cs`: ED-11, ED-12 y total de la orden; `UnitTests/Orders/OrderTests.cs` en verde (R15I, R16I, R66F)
- [x] 1.2 `Persistence/Configurations/{Order,OrderDetail}Configuration.cs`, `CatalogDbContext.cs` y migración `AddOrders`: columnas, CHECK, llaves e índices (R15I, R16I)
- [x] 1.3 `IntegrationTests/Schema/*`: columnas, índices y restricciones en verde (R15I, R16I)

## 2. Órdenes en Aplicación

- [x] 2.1 `Application/Orders/{peticiones,respuestas,OrderMappings}.cs`: contrato y validación (R64F–R68F)
- [x] 2.2 `Application/Orders/{IOrderRepository,OrderService}.cs` y `FindByIdAsync` en clientes, empleados y transportadoras (R64F–R68F)
- [x] 2.3 `UnitTests/Orders/OrderServiceTests.cs` en verde (R64F–R68F)

## 3. Infraestructura y API

- [x] 3.1 `Persistence/OrderRepository.cs`: transacción, descuento condicional y cambios de estado (R42NF, R43NF, R67F, R68F)
- [x] 3.2 `Api/Controllers/OrdersController.cs`, registros en `Program.cs` y `DependencyInjection.cs` (R64F–R68F)
- [x] 3.3 `IntegrationTests/Catalog/OrderApiTests.cs` y `OpenApiTests.cs`: criterios de R64F–R68F, R42NF, R43NF y R16I en verde

## 4. Producto con ventas

- [x] 4.1 `ProductRepository.cs`, `ProductService.cs`, `ProductsController.cs` y sus pruebas: 409 con la indicación (R72F)

## 5. Cierre

- [x] 5.1 `README.md` y `docs/ARQUITECTURA.md`: endpoints y tablas (R19NF)
- [x] 5.2 Build, pruebas y formato del back; lint, formato, pruebas y build de la SPA
