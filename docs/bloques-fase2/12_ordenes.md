# Bloque 12 — Órdenes de compra

> Se usa junto con `00_CONTEXTO.md`. El código de `main` (entrega 1) es la base: respeta sus patrones. El back está en `backend/` y la SPA en `frontend/`. `docs/SRS.md` es la fuente de verdad. **Implementa solo los requisitos de este bloque.**

## Valor que entrega

Se registra una venta completa y las existencias quedan siempre consistentes, aun con compras simultáneas.

## Requisitos del bloque

R64F, R65F, R66F, R67F, R68F, R72F, R42NF, R43NF, R15I, R16I

## Decisiones ya tomadas

- Registrar y cancelar una orden es una sola transacción: orden, líneas y existencias (R42NF).
- El descuento de existencias es un UPDATE condicional: SET UnitsInStock = UnitsInStock - n WHERE UnitsInStock >= n; si no afecta filas, 409 y rollback (R43NF).
- El detalle guarda el precio histórico (R16I). Order Details se llama OrderDetails en PascalCase.
- Status se agrega a Orders (S-24). Un producto con ventas no se elimina: 409 sugiriendo descontinuarlo (R72F).

## Modelo de datos

### ED-11 — Orden de compra (fase 2)

Venta registrada. Existe para seguir quién compró, quién vendió, cómo se envió y en qué estado está.

| Atributo | Tipo | Descripción |
|---|---|---|
| OrderId | int | Identificador único. |
| CustomerId | int? | Cliente que compra; opcional en el esquema, como en el modelo, y obligatorio en la API (S-23). |
| EmployeeId | int? | Vendedor; opcional en el esquema, como en el modelo, y obligatorio en la API (S-23). |
| OrderDate | datetime | Fecha y hora de la orden, en UTC. |
| RequiredDate | datetime? | Fecha en que el cliente necesita el pedido. |
| ShippedDate | datetime? | Fecha de envío; se asigna al despachar. |
| ShipVia | int? | Transportadora; se asigna al despachar. |
| Freight | decimal | Valor del flete; mayor o igual a 0. |
| ShipName | string? | Nombre de quien recibe. |
| ShipAddress | string? | Dirección de envío; hasta 60 caracteres. |
| ShipCity | string? | Ciudad de envío; hasta 15 caracteres. |
| ShipRegion | string? | Región de envío; hasta 15 caracteres. |
| ShipPostalCode | string? | Código postal de envío; hasta 10 caracteres (índice I8 del modelo). |
| ShipCountry | string? | País de envío; hasta 15 caracteres. |
| Status | string | Pendiente, Despachada o Cancelada (agregado al modelo, S-24). |

### ED-12 — Detalle de la orden (fase 2)

Línea de una orden. Existe para saber qué producto se vendió, en qué cantidad y a qué precio.

| Atributo | Tipo | Descripción |
|---|---|---|
| OrderId | int | Orden a la que pertenece; parte de la llave. |
| ProductId | int | Producto vendido; parte de la llave. |
| UnitPrice | decimal | Precio unitario al momento de la venta (precio histórico). |
| Quantity | short | Cantidad vendida; mayor que 0. |
| Discount | decimal | Descuento entre 0 y 1. |

## Endpoints

Base: `/api`.

| Método | Ruta | Acceso | Requisitos |
|---|---|---|---|
| POST | /orders | Token | R64F, R42NF, R43NF |
| GET | /orders | Token | R65F |
| GET | /orders/{id} | Token | R66F |
| POST | /orders/{id}/ship | Token | R67F |
| POST | /orders/{id}/cancel | Token | R68F, R42NF |

## Requisitos

### R64F — Registrar una orden de compra

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** El sistema debe registrar una orden con su cliente, su vendedor y una o más líneas (producto y cantidad) mediante `POST /orders`: guarda Orders y Order Details con el precio actual de cada producto y descuenta las existencias, todo en una sola transacción.
- **Razón:** Es el centro del flujo de ventas del modelo y la transacción de varias tablas que muestra ACID en la práctica (R42NF, R43NF).
- **Criterio de aceptación:** Una orden válida responde 201 y las existencias bajan en la cantidad vendida; si a una línea no le alcanzan las existencias o el producto está descontinuado, responde 409 y no se guarda nada.

### R65F — Listar órdenes

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** El sistema debe listar las órdenes con paginación y filtros por cliente, vendedor, estado y rango de fechas mediante `GET /orders`.
- **Razón:** Permite revisar las ventas.
- **Criterio de aceptación:** Con el filtro de un vendedor y de un mes, todas las órdenes devueltas son de ese vendedor y de ese mes.

### R66F — Consultar el detalle de una orden

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** El sistema debe devolver una orden con su cliente, su vendedor, su transportadora, sus líneas y su total mediante `GET /orders/{id}`.
- **Razón:** Muestra la orden completa a partir de las tablas relacionadas.
- **Criterio de aceptación:** El total devuelto es la suma de cantidad × precio × (1 − descuento) de sus líneas; un identificador inexistente responde 404.

### R67F — Despachar una orden

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** El sistema debe permitir despachar una orden pendiente mediante `POST /orders/{id}/ship`, asignando la transportadora y la fecha de envío.
- **Razón:** Usa ShipVia y ShippedDate del modelo.
- **Criterio de aceptación:** Una orden pendiente queda Despachada con transportadora y fecha; despachar una orden ya despachada o cancelada responde 409.

### R68F — Cancelar una orden

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** El sistema debe permitir cancelar una orden pendiente mediante `POST /orders/{id}/cancel`, devolviendo sus existencias en una sola transacción.
- **Razón:** Las existencias deben volver a su valor si la venta no se concreta (S-24).
- **Criterio de aceptación:** Al cancelar, la orden queda Cancelada y las existencias vuelven a su valor anterior; cancelar una orden despachada responde 409.

### R72F — Impedir eliminar productos con ventas

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** El sistema debe rechazar la eliminación de un producto que aparece en alguna orden, e indicar que se marque como descontinuado.
- **Razón:** Borrarlo rompería el historial de ventas; para eso existe Discontinued en el modelo.
- **Criterio de aceptación:** Eliminar un producto con ventas responde 409 con la indicación; el producto y sus ventas siguen intactos.

### R42NF — Atomicidad de la orden de compra

- **Tipo:** No funcional · **Prioridad:** Media
- **Descripción:** Registrar o cancelar una orden debe ser una sola transacción que incluya la orden, sus líneas y las existencias de todos sus productos.
- **Razón:** Nunca debe quedar una orden sin descuento de existencias ni un descuento sin orden. ISO/IEC 25010: Fiabilidad.
- **Criterio de aceptación:** Al forzar un error en la última línea de una orden de 3 líneas, no queda la orden ni cambia ninguna existencia.

### R43NF — Existencias nunca negativas con concurrencia

- **Tipo:** No funcional · **Prioridad:** Media
- **Descripción:** Cuando varias órdenes compiten por las mismas unidades, el descuento debe hacerse con una actualización condicional que solo resta si alcanzan las existencias.
- **Razón:** Evita vender más de lo que hay sin bloquear la tabla completa. ISO/IEC 25010: Fiabilidad.
- **Criterio de aceptación:** Con 20 órdenes simultáneas por la última unidad de un producto, exactamente 1 tiene éxito, las demás responden 409 y las existencias quedan en 0.

### R15I — Datos de la orden

- **Tipo:** Información · **Prioridad:** Media
- **Descripción:** El sistema debe almacenar de cada orden: cliente, vendedor, fechas de orden, requerida y de envío, transportadora, flete, nombre, dirección, ciudad, región, código postal y país de envío, y estado (atributos en ED-11).
- **Razón:** Tabla Orders del modelo del enunciado, con todas sus columnas (S-19) y un estado agregado para poder cancelar (S-23, S-24).
- **Criterio de aceptación:** El esquema contiene las columnas del elemento ED-11; el estado solo toma los valores Pendiente, Despachada o Cancelada.

### R16I — Datos del detalle de la orden

- **Tipo:** Información · **Prioridad:** Media
- **Descripción:** El sistema debe almacenar de cada línea: orden, producto, precio unitario al momento de la venta, cantidad y descuento, con llave compuesta (orden, producto) (atributos en ED-12).
- **Razón:** Tabla Order Details del modelo. El precio del detalle es histórico, no una copia del precio actual, por eso no rompe la normalización.
- **Criterio de aceptación:** Cambiar después el precio de un producto no altera el total de las órdenes anteriores; la cantidad es mayor que 0 y el descuento está entre 0 y 1.

## Supuestos que aplican

- **S-19:** El esquema conserva todas las tablas y columnas del modelo del enunciado, y su nulabilidad: solo lo que está en negrita es obligatorio en la base de datos (en Products, solo ProductName; las demás columnas son opcionales, con 0 o falso por defecto). Las reglas más estrictas se aplican en la API y se documentan como supuestos (S-15, S-23). Solo se agregan columnas que una función exige (S-24, auditoría y cargas). Los tipos y longitudes, que el modelo no define, toman como referencia el Northwind original con su equivalente en PostgreSQL y .NET (money como decimal con dos decimales, smallint como short), salvo CustomerID (S-22) y las imágenes, que se guardan como URL (S-04).
- **S-23:** CustomerID y EmployeeID son obligatorios en la API al crear una orden; en la base de datos son opcionales, como en el modelo. ShipVia se asigna al despachar.
- **S-24:** Se agrega Status a Orders (Pendiente, Despachada, Cancelada), que el modelo no tiene.

## Terminado cuando

1. Se cumple el criterio de aceptación de cada requisito del bloque.
2. El código nuevo tiene sus pruebas.
3. Build, pruebas y formato en verde, back y SPA.
