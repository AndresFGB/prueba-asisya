# Design

## Context

La API ya expone todo lo necesario (bloques 03–06) bajo `/api`. Condicionan el diseño: los `GET` de productos y categorías son anónimos, `PUT /products/{id}` reemplaza todos los datos editables y los errores llegan como Problem Details.

## Goals / Non-Goals

**Goals:** SPA con las pantallas del bloque 08, mismo origen que la API, verificada en el pipeline.

**Non-Goals:** cambios en el back, Nginx y Docker (bloque 09), pantallas de la fase 2, librería de componentes o de estado.

## Decisions

- **Estructura** `src/{api,auth,components,pages,products,categories}`: `api/` es el único lugar que usa axios; las reglas de formularios y filtros son módulos puros que se prueban sin montar pantallas.
- **Sesión**: una sola instancia de axios (`baseURL: '/api'`). El token se guarda en `localStorage` (clave `catalog.token`) y las pantallas se suscriben a sus cambios con `useSyncExternalStore`, sin contexto de React; el interceptor no navega, solo cierra la sesión, y `ProtectedRoute` redirige. Así no depende del router.
- **Sesión vencida**: un 401 cierra la sesión solo si la petición llevaba el token vigente (no el 401 del login ni el de un token anterior). Como los `GET` públicos no responden 401 con un token vencido, el interceptor y la guarda también leen `exp` del JWT (R44F). Alternativa descartada: guardar `expiresAt` aparte, que puede quedar distinto del token.
- **Filtros del listado en la URL** (`/products?search=…&page=…`): «atrás», recargar y volver de editar conservan la consulta (R21F). Las peticiones anteriores se abortan para que una respuesta lenta no pise a la nueva.
- **Tras crear**, se va a `/products?search=<nombre>`: con 100.000 productos en orden por identificador, el nuevo quedaría en la última página y no se vería (R19F). **Tras editar**, se vuelve a la consulta de la que se partió.
- **Validación**: esquemas Zod con las mismas reglas que la API (nombre 40, precio ≤ 99999999.99 con dos decimales, enteros 0–32767, categoría 15, imagen S-04); los errores 400 de la API se asignan al campo correspondiente.
- **Avance de la carga**: la ruta `/bulk-loads/:id` guarda qué carga se sigue; se consulta cada 2 s con `setTimeout` encadenado (sin peticiones solapadas) hasta `Completada` o `Fallida`. Un fallo pasajero se muestra y se reintenta; 404 detiene.
- **Imágenes** (S-04): SVG propios en `frontend/public/img/categorias/`; Vite los sirve en desarrollo y Nginx los servirá con el resto de la SPA.
- **Herramientas**: ESLint (R22NF), Prettier para el formato, Vitest + Testing Library con el adaptador de axios sustituido por un doble. TypeScript 6.0: `typescript-eslint` aún no admite la 7.
- **Proxy de desarrollo**: Vite reenvía `/api` a `http://localhost:5092` en el puerto 5173.

## Risks / Trade-offs

- [Token en `localStorage`, legible por un XSS] → lo exige la prueba (R15F); React escapa el contenido y no se usa HTML sin escapar.
- [Reglas duplicadas entre Zod y la API] → la API manda y sus errores se muestran.
- [Reloj del navegador adelantado cierra la sesión antes] → aceptable en una sesión de 60 minutos.
