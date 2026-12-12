# Bloque 08 — SPA en React

> Se usa junto con `00_CONTEXTO.md`. **Implementa solo los requisitos de este bloque.** Prerrequisito: Bloques 03 a 06.

## Valor que entrega

El administrador opera todo desde el navegador: inicia sesión, crea categorías, gestiona productos y genera la carga con su avance.

## Requisitos del bloque

R14F, R15F, R16F, R17F, R18F, R19F, R20F, R21F, R43F, R44F, R45F, R78F, R22NF

## Decisiones ya tomadas

- React + Vite + TypeScript, React Router, axios, React Hook Form y Zod.
- En desarrollo, Vite reenvía `/api` a la API local, así que SPA y API comparten origen, igual que detrás de Nginx.
- Una sola instancia de axios con un interceptor que adjunta el token y, ante un 401, cierra la sesión y lleva al inicio de sesión (R16F, R44F).
- La protección de pantallas en la SPA es solo de experiencia de usuario; la seguridad real está en la API.
- Al terminar, agrega al pipeline la compilación de la SPA, su estilo (R22NF) y `npm audit`.

## Requisitos

### R14F — SPA: iniciar sesión

- **Tipo:** Funcional · **Prioridad:** Alta
- **Descripción:** La SPA debe ofrecer una pantalla de inicio de sesión que envíe el usuario y la contraseña a la API.
- **Razón:** La prueba exige login con usuario y contraseña en el frontend.
- **Criterio de aceptación:** Con credenciales válidas la SPA navega al listado de productos; con credenciales inválidas muestra un mensaje de error y permanece en el inicio de sesión.

### R15F — SPA: guardar el token en localStorage

- **Tipo:** Funcional · **Prioridad:** Alta
- **Descripción:** La SPA debe guardar en `localStorage` el token JWT recibido al iniciar sesión.
- **Razón:** La prueba exige guardar el token en `localStorage` (frontend).
- **Criterio de aceptación:** Tras iniciar sesión la clave del token existe en `localStorage` con el valor entregado por la API.

### R16F — SPA: adjuntar el token en cada petición

- **Tipo:** Funcional · **Prioridad:** Alta
- **Descripción:** La SPA debe adjuntar el token en el encabezado `Authorization` (esquema Bearer) de cada petición a la API mediante un interceptor.
- **Razón:** La prueba exige un interceptor que agregue el token a cada request (frontend).
- **Criterio de aceptación:** Toda petición saliente a la API contiene el encabezado `Authorization: Bearer <token>` mientras exista un token guardado.

### R17F — SPA: proteger las pantallas

- **Tipo:** Funcional · **Prioridad:** Alta
- **Descripción:** La SPA debe impedir el acceso a todas sus pantallas, excepto el inicio de sesión, cuando no hay sesión, y redirigir al inicio de sesión.
- **Razón:** El enunciado exige proteger las rutas de productos con un guard (frontend); en React se implementa como ruta protegida, y se extiende a todas las pantallas, incluidas las que se agreguen en la fase 2.
- **Criterio de aceptación:** Al abrir cualquier pantalla sin token el usuario es redirigido al inicio de sesión; con token válido accede a ella.

### R18F — SPA: listado de productos con filtros y ordenamiento

- **Tipo:** Funcional · **Prioridad:** Alta
- **Descripción:** La SPA debe mostrar el listado paginado de productos y permitir aplicar la búsqueda, los filtros de categoría y rango de precio y el ordenamiento.
- **Razón:** La prueba exige una página de listado de productos (frontend) y la evaluación indica listado con filtros.
- **Criterio de aceptación:** Cambiar la búsqueda, un filtro o el orden actualiza la tabla con los resultados que devuelve la API, y la paginación permite navegar entre páginas.

### R19F — SPA: crear un producto con formulario validado

- **Tipo:** Funcional · **Prioridad:** Alta
- **Descripción:** La SPA debe ofrecer un formulario para crear un producto que valide los campos antes de enviarlos: nombre obligatorio, categoría obligatoria, precio y existencias no negativos.
- **Razón:** La prueba exige formularios de creación con validaciones (frontend); en React se usan formularios controlados con una librería de validación en lugar de Reactive Forms.
- **Criterio de aceptación:** Con campos inválidos el formulario no envía la solicitud y muestra el mensaje junto al campo; con datos válidos el producto se crea y aparece en el listado.

### R20F — SPA: editar un producto con formulario validado

- **Tipo:** Funcional · **Prioridad:** Alta
- **Descripción:** La SPA debe ofrecer un formulario para editar un producto existente, con las mismas validaciones del formulario de creación.
- **Razón:** La prueba exige formularios de edición con validaciones (frontend).
- **Criterio de aceptación:** El formulario carga los datos actuales del producto; con campos inválidos no envía la solicitud; con datos válidos el listado muestra los cambios.

### R21F — SPA: navegación entre pantallas

- **Tipo:** Funcional · **Prioridad:** Alta
- **Descripción:** La SPA debe organizar sus pantallas (inicio de sesión, listado, creación y edición) en rutas modulares, con navegación sin recargar la página.
- **Razón:** La prueba exige enrutamiento modular (AppRoutingModule en Angular); en React se implementa con React Router.
- **Criterio de aceptación:** Cada pantalla tiene una ruta propia, navegar entre ellas no recarga la página y el botón «atrás» del navegador funciona.

### R43F — SPA: cerrar sesión

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** La SPA debe permitir cerrar sesión, lo que borra el token de `localStorage` y vuelve al inicio de sesión.
- **Razón:** Una sesión sin cierre queda abierta en equipos compartidos.
- **Criterio de aceptación:** Tras cerrar sesión, el token no existe en `localStorage` y abrir una pantalla protegida redirige al inicio de sesión.

### R44F — SPA: manejar la sesión vencida

- **Tipo:** Funcional · **Prioridad:** Alta
- **Descripción:** Cuando la API responda 401, la SPA debe borrar el token, avisar que la sesión venció y volver al inicio de sesión.
- **Razón:** El token expira (R01F); sin este manejo, la SPA queda fallando sin explicación.
- **Criterio de aceptación:** Con un token vencido, la siguiente acción muestra el aviso y lleva al inicio de sesión.

### R45F — SPA: crear y listar categorías

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** La SPA debe ofrecer una pantalla para crear categorías (nombre, descripción e imagen, con validación) y listarlas con su imagen.
- **Razón:** SERVIDORES y CLOUD deben existir antes de generar productos (R06F); sin esta pantalla habría que crearlas desde Swagger.
- **Criterio de aceptación:** Desde la pantalla se crean SERVIDORES y CLOUD, aparecen en el listado con su imagen y en el selector del formulario de producto.

### R78F — SPA: generar productos y ver el avance

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** La SPA debe ofrecer una pantalla para generar N productos y mostrar el avance de la carga, consultando su estado cada pocos segundos hasta que termine.
- **Razón:** La generación es asíncrona (S-18): sin esta pantalla, el avance solo se vería consultando la API a mano.
- **Criterio de aceptación:** Al generar 100.000 productos, la barra de progreso llega a 100 % sin recargar la página y la pantalla muestra el estado final y la cantidad insertada.

### R22NF — Estilo de código de la SPA verificable

- **Tipo:** No funcional · **Prioridad:** Media
- **Descripción:** El código de la SPA debe cumplir las reglas de ESLint del proyecto, verificadas en el pipeline.
- **Razón:** Las notas adicionales piden validar el estilo del proyecto, que incluye el front. ISO/IEC 25010: Mantenibilidad (analizabilidad).
- **Criterio de aceptación:** `npm run lint` termina sin errores y se ejecuta en el pipeline.

## Supuestos que aplican

- **S-18:** En la entrega 1 la generación masiva es asíncrona en su versión básica: la solicitud registra la carga y responde de inmediato; un proceso de fondo en cada réplica toma las cargas pendientes de la tabla de cargas, que funciona como cola. Cancelar, reintentar, deshacer y retomar una carga tras una caída son de la fase 2: si la API se detiene durante una carga, los lotes confirmados se conservan y la carga queda En proceso.

## Terminado cuando

1. Se cumple el criterio de aceptación de cada requisito de este bloque.
2. El código nuevo tiene sus pruebas unitarias, con dobles de prueba en lugar de dependencias externas.
3. Se cumple la definición de terminado de `00_CONTEXTO.md`.
