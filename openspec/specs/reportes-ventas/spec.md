# reportes-ventas Specification

## Purpose

Resume las ventas registradas: productos más vendidos y ventas por vendedor, sin contar las órdenes canceladas.

## Requirements

### Requirement: Productos más vendidos (R69F)
`GET /reports/top-products`, con token, SHALL devolver hasta `top` productos (10 por defecto) con sus unidades vendidas, de mayor a menor, con filtros `categoryId`, `supplierId`, `from` y `to`. Las órdenes canceladas MUST NOT contar.

#### Scenario: Coincide con la base
- **WHEN** hay órdenes pendientes, despachadas y canceladas
- **THEN** las unidades de cada producto son la suma de las líneas de las órdenes no canceladas y vienen de mayor a menor

#### Scenario: Filtros
- **WHEN** se filtra por categoría, proveedor o rango de fechas
- **THEN** solo cuentan los productos y las órdenes que cumplen todos los filtros

#### Scenario: Entrada inválida
- **WHEN** `top` es menor que 1 o supera el máximo de página, o `from` es posterior a `to`
- **THEN** responde 400 con Problem Details

### Requirement: Ventas por vendedor (R70F)
`GET /reports/sales-by-employee`, con token, SHALL devolver por cada vendedor con ventas en el rango `from`–`to` su cantidad de órdenes y el total de sus líneas, sin flete ni órdenes canceladas, de mayor a menor total.

#### Scenario: Total por vendedor
- **WHEN** un vendedor tiene órdenes en el rango, una de ellas cancelada
- **THEN** su total y su conteo incluyen solo las no canceladas

#### Scenario: Sin token
- **WHEN** se consulta cualquiera de los dos reportes sin token
- **THEN** responde 401

### Requirement: Tiempo de respuesta de los reportes (R44NF)
Cada reporte SHALL responder con un percentil 95 menor o igual a 1 s sobre 100.000 líneas de detalle.

#### Scenario: Cien mil líneas
- **GIVEN** 100.000 líneas generadas
- **WHEN** se consulta cada reporte 20 veces
- **THEN** el p95 de cada uno es menor o igual a 1 s
