# Tasks

## 1. Categorías

- [x] 1.1 `Catalog.Application/Categories`: DTOs, atributos de validación, mapeo, `ICategoryRepository` y `CategoryService`; verificar con pruebas unitarias de mapeo, validación y servicio
- [x] 1.2 Repositorio y `CategoriesController` con el alias `POST /Category`; verificar con pruebas de integración de 201, 409, 400, 401 y listado

## 2. Productos

- [x] 2.1 `Catalog.Application/Products`: `ProductRequest`, `ProductResponse`, mapeo, `IProductRepository` y `ProductService`; verificar con pruebas unitarias de valores por defecto, reglas, categoría inexistente y no encontrado
- [x] 2.2 Repositorio y `ProductsController` (POST, GET, PUT, DELETE); verificar con pruebas de integración del ciclo completo, 400, 401 y 404

## 3. Salud y documentación

- [x] 3.1 `GET /health` con `IDatabaseStatus`; verificar con pruebas de integración de 200 y 503
- [x] 3.2 OpenAPI en todos los entornos con seguridad Bearer y Swagger UI; verificar con pruebas de integración de rutas, códigos, marca de token e interfaz

## 4. Robustez y cierre

- [x] 4.1 Batería de entradas mal formadas y límite (R31NF, R38NF), incluido el inicio de sesión; verificar 0 respuestas 500 y `application/problem+json`
- [x] 4.2 Verificar `dotnet build`, `dotnet test` y `dotnet format --verify-no-changes` desde `backend/`
