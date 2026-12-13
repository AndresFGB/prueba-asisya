# Bloque 14 — Reportes y ventas en masa

> Se usa junto con `00_CONTEXTO.md`. El código de `main` (entrega 1) es la base: respeta sus patrones. El back está en `backend/` y la SPA en `frontend/`. `docs/SRS.md` es la fuente de verdad. **Implementa solo los requisitos de este bloque.**

## Valor que entrega

Se ven los productos más vendidos y las ventas por vendedor, con volumen suficiente para que los reportes digan algo.

## Requisitos del bloque

R69F, R70F, R71F, R77F, R44NF

## Decisiones ya tomadas

- R71F reutiliza la cola y el procesamiento por lotes del bloque 06.
- Índices en OrderDetails.ProductId y Orders.OrderDate para R44NF; las órdenes canceladas no cuentan.

## Endpoints

Base: `/api`.

| Método | Ruta | Acceso | Requisitos |
|---|---|---|---|
| POST | /orders/bulk-loads/generate | Token | R71F |
| GET | /reports/top-products | Token | R69F, R44NF |
| GET | /reports/sales-by-employee | Token | R70F, R44NF |

## Requisitos

### R69F — Reporte de productos más vendidos

- **Tipo:** Funcional · **Prioridad:** Baja
- **Descripción:** El sistema debe devolver los N productos con más unidades vendidas, con filtros por categoría, proveedor y rango de fechas, mediante `GET /reports/top-products`.
- **Razón:** Consulta avanzada sobre tres tablas (Order Details, Orders y Products) con agrupación y suma.
- **Criterio de aceptación:** El resultado está ordenado por unidades vendidas de mayor a menor y coincide con la suma calculada directamente en la base de datos; no incluye órdenes canceladas.

### R70F — Reporte de ventas por vendedor

- **Tipo:** Funcional · **Prioridad:** Baja
- **Descripción:** El sistema debe devolver el total vendido y la cantidad de órdenes por vendedor en un rango de fechas mediante `GET /reports/sales-by-employee`.
- **Razón:** Usa la relación entre Orders y Employees.
- **Criterio de aceptación:** El total de cada vendedor coincide con la suma de sus órdenes no canceladas en el rango.

### R71F — Generar ventas aleatorias en masa

- **Tipo:** Funcional · **Prioridad:** Baja
- **Descripción:** El sistema debe generar N órdenes aleatorias mediante `POST /orders/bulk-loads/generate`, reutilizando el procesamiento por lotes, el seguimiento y el registro de errores de las cargas masivas.
- **Razón:** Da volumen a los reportes y produce errores reales por registro (por ejemplo, existencias insuficientes) que ejercitan R30F.
- **Criterio de aceptación:** Tras generar 1.000 órdenes, las exitosas más las fallidas suman 1.000, cada fallida tiene su motivo registrado y ninguna existencia queda negativa.

### R77F — SPA: reportes de ventas

- **Tipo:** Funcional · **Prioridad:** Baja
- **Descripción:** La SPA debe mostrar los reportes de productos más vendidos y de ventas por vendedor, con sus filtros.
- **Razón:** Presenta la consulta avanzada de ventas.
- **Criterio de aceptación:** Cambiar el rango de fechas actualiza ambos reportes con los datos de la API.

### R44NF — Tiempo de respuesta de los reportes

- **Tipo:** No funcional · **Prioridad:** Baja
- **Descripción:** Los reportes de ventas deben responder con un percentil 95 menor o igual a 1 s sobre 100.000 líneas de detalle.
- **Razón:** Hasta 1 s el usuario no pierde el hilo [15]. Requiere índices en OrderDetails.ProductID y Orders.OrderDate. ISO/IEC 25010: Eficiencia de desempeño.
- **Criterio de aceptación:** Con 100.000 líneas generadas (R71F), 20 consultas de cada reporte dan un p95 ≤ 1 s.

## Terminado cuando

1. Se cumple el criterio de aceptación de cada requisito del bloque.
2. El código nuevo tiene sus pruebas.
3. Build, pruebas y formato en verde, back y SPA.
