# Bloque 13 — SPA de ventas

> Se usa junto con `00_CONTEXTO.md`. El código de `main` (entrega 1) es la base: respeta sus patrones. El back está en `backend/` y la SPA en `frontend/`. `docs/SRS.md` es la fuente de verdad. **Implementa solo los requisitos de este bloque.**

## Valor que entrega

El administrador vende desde el navegador: gestiona proveedores y clientes, registra órdenes y las despacha o cancela.

## Requisitos del bloque

R74F, R75F, R76F

## Decisiones ya tomadas

- Sigue los patrones de frontend/ ya existentes (axios, React Hook Form, Zod, rutas).

## Requisitos

### R74F — SPA: gestionar proveedores y clientes

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** La SPA debe ofrecer pantallas para crear, listar y editar proveedores y clientes, y un selector de proveedor en el formulario de producto.
- **Razón:** Todo lo que hace la API se opera desde la interfaz.
- **Criterio de aceptación:** Desde la SPA se crea un proveedor, se asigna a un producto y aparece en el detalle del producto.

### R75F — SPA: registrar una orden

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** La SPA debe ofrecer un formulario de orden con selector de cliente y de vendedor, líneas de producto con cantidad y el total calculado, validando que las cantidades sean mayores que cero.
- **Razón:** Permite vender desde la interfaz.
- **Criterio de aceptación:** Con una cantidad mayor que las existencias, la SPA muestra el error que devuelve la API y no da la orden por creada.

### R76F — SPA: consultar y gestionar órdenes

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** La SPA debe mostrar el listado de órdenes con filtros, su detalle, y las acciones despachar y cancelar según su estado.
- **Razón:** Hace visible el ciclo de vida de la orden.
- **Criterio de aceptación:** Una orden pendiente muestra «Despachar» y «Cancelar»; una despachada no muestra ninguna de las dos.

## Terminado cuando

1. Se cumple el criterio de aceptación de cada requisito del bloque.
2. El código nuevo tiene sus pruebas.
3. Build, pruebas y formato en verde, back y SPA.
