# Iteración 2: orden de los bloques

Cada bloque deja algo funcionando. Van primero los que más valor dan al negocio.

| Bloque | Título | Valor | Requisitos |
|---|---|---|---|
| 11 | Ventas: proveedores, clientes, empleados y transportadoras | El catálogo se conecta con el resto del modelo: quién surte, quién compra, quién vende y quién envía. | 13 |
| 12 | Órdenes de compra | Se registra una venta completa y las existencias quedan siempre consistentes, aun con compras simultáneas. | 10 |
| 13 | SPA de ventas | El administrador vende desde el navegador: gestiona proveedores y clientes, registra órdenes y las despacha o cancela. | 3 |
| 14 | Reportes y ventas en masa | Se ven los productos más vendidos y las ventas por vendedor, con volumen suficiente para que los reportes digan algo. | 5 |
| 15 | Auditoría y no repudio | Se sabe quién hizo qué, cuándo, desde dónde y por qué, incluidas las eliminaciones. | 12 |
| 16 | Concurrencia optimista y gestión de categorías | Dos personas editando lo mismo no se pisan, y las categorías se pueden corregir o retirar. | 5 |
| 17 | Control completo de las cargas masivas | Una carga se puede seguir, cancelar, reintentar, deshacer y retomar tras una caída, sin duplicar ni perder datos. | 14 |
| 18 | Importar y exportar CSV | Los productos entran desde un archivo y salen a uno, con memoria acotada aunque sean 100.000. | 6 |
| 19 | Cobertura mínima de pruebas | Se garantiza en el CI la cobertura mínima de las capas de negocio. | 1 |

Total: 69 requisitos.
