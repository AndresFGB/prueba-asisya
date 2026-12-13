## ADDED Requirements

### Requirement: Filtro por proveedor (R58F)
`GET /products` SHALL filtrar por `supplierId`, combinable con los demás filtros.

#### Scenario: Proveedor con productos
- **WHEN** se filtra por un proveedor
- **THEN** todos los productos devueltos pertenecen a ese proveedor

## MODIFIED Requirements

### Requirement: Contrato de parámetros de GET /products (SRS 0.6)
Los nombres, tipos y valores por defecto de los parámetros de `GET /products` SHALL ser los del contrato de docs/SRS.md: `page`, `pageSize`, `categoryId`, `minPrice`, `maxPrice`, `search`, `sortBy` (`name` o `price`) y `sortDirection` (`asc` o `desc`), más `supplierId` (R58F). La respuesta SHALL tener `items`, `page`, `pageSize`, `totalCount` y `totalPages`. Cambiar un nombre es un cambio de contrato.

#### Scenario: Nombres en la especificación OpenAPI
- **WHEN** se consulta la especificación OpenAPI
- **THEN** `GET /products` lista exactamente esos parámetros, con sus tipos y valores por defecto

#### Scenario: Forma de la respuesta
- **WHEN** se pide el listado
- **THEN** la respuesta tiene exactamente las propiedades `items`, `page`, `pageSize`, `totalCount` y `totalPages` en camelCase

#### Scenario: Valor de orden fuera de la lista
- **WHEN** se envía `sortBy` con un valor distinto de `name` o `price`, o `sortDirection` distinto de `asc` o `desc`
- **THEN** responde 400 con Problem Details que indica el parámetro
