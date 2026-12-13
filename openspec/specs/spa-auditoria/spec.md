# spa-auditoria Specification

## Purpose

Permite al administrador revisar la auditoría sin entrar a la base de datos.

## Requirements

### Requirement: Pantalla de auditoría (R50F)
La SPA SHALL mostrar en `/audit` los eventos paginados, con filtros por acción, entidad y fechas, y el detalle de cada uno con sus valores anteriores y nuevos.

#### Scenario: Producto editado
- **WHEN** se abre el detalle del evento de una edición
- **THEN** se ven usuario, fecha, IP y los valores antes y después
