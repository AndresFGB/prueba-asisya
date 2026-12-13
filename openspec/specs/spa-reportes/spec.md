# spa-reportes Specification

## Purpose

Presenta al administrador los reportes de ventas con sus filtros.

## Requirements

### Requirement: Pantalla de reportes (R77F)
La SPA SHALL mostrar en `/reports` los productos más vendidos y las ventas por vendedor, con filtros de rango de fechas para ambos y de categoría, proveedor y cantidad para los productos.

#### Scenario: Cambiar el rango
- **WHEN** el administrador cambia la fecha inicial o final
- **THEN** ambos reportes se vuelven a pedir a la API con ese rango

#### Scenario: Error de la API
- **WHEN** la API rechaza los filtros
- **THEN** la pantalla muestra su mensaje
