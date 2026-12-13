# Spec Delta

## MODIFIED Requirements

### Requirement: Índices del modelo (S-16)
El esquema SHALL tener un índice sobre el nombre del producto, uno sobre su categoría, uno sobre su proveedor, uno sobre su precio unitario, el índice único del nombre de la categoría, y en proveedores uno sobre el nombre de la empresa y otro sobre el código postal. Donde el modelo repite índices sobre una columna se crea uno solo.

#### Scenario: Índices presentes
- **WHEN** se consultan los índices B-tree de las tres tablas tras aplicar las migraciones
- **THEN** existe exactamente un índice por cada columna listada y ninguno duplicado; el índice de trigramas del nombre es de otro tipo y no cuenta como repetido

## ADDED Requirements

### Requirement: Índice de trigramas del nombre del producto (R10F, R39NF, AD-03)
El esquema SHALL tener la extensión de trigramas de PostgreSQL y un índice de trigramas sobre el nombre del producto, para la búsqueda parcial sin distinguir mayúsculas.

#### Scenario: Índice presente
- **WHEN** se consultan los índices de la tabla de productos tras aplicar las migraciones
- **THEN** existe un índice GIN con la clase de operadores de trigramas sobre el nombre del producto, y la extensión de trigramas está instalada

#### Scenario: La búsqueda usa el índice
- **GIVEN** suficientes productos para que el planificador prefiera un índice
- **WHEN** se examina el plan de la consulta de búsqueda parcial por nombre
- **THEN** el plan usa el índice de trigramas
