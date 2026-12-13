# spa-sesion Specification

## Purpose

Controlar el acceso del administrador a la SPA: inicio y cierre de sesión, uso del token, protección de pantallas y navegación entre ellas.

## Requirements

### Requirement: Inicio de sesión
La SPA SHALL ofrecer una pantalla que envíe usuario y contraseña a la API y, si son válidos, guarde el token en `localStorage` y muestre el listado de productos (R14F, R15F).

#### Scenario: Credenciales válidas
- **WHEN** el administrador envía credenciales válidas
- **THEN** la clave del token existe en `localStorage` con el valor entregado por la API y se muestra el listado

#### Scenario: Credenciales inválidas
- **WHEN** la API rechaza las credenciales
- **THEN** se muestra un mensaje de error, se permanece en el inicio de sesión y no se guarda token

### Requirement: Token en cada petición
La SPA SHALL enviar `Authorization: Bearer <token>` en toda petición a la API mientras exista un token guardado (R16F).

#### Scenario: Petición con sesión
- **WHEN** la SPA hace una petición a la API con un token guardado
- **THEN** la petición lleva ese token en el encabezado `Authorization`

### Requirement: Pantallas protegidas
La SPA SHALL redirigir al inicio de sesión todo acceso a una pantalla distinta de él cuando no hay sesión (R17F).

#### Scenario: Sin token
- **WHEN** se abre cualquier pantalla protegida sin token
- **THEN** se muestra el inicio de sesión

#### Scenario: Con token vigente
- **WHEN** se abre una pantalla protegida con un token vigente
- **THEN** se muestra esa pantalla

### Requirement: Cierre de sesión
La SPA SHALL permitir cerrar sesión, borrando el token de `localStorage` y volviendo al inicio de sesión (R43F).

#### Scenario: Cerrar sesión
- **WHEN** el administrador cierra la sesión y luego abre una pantalla protegida
- **THEN** no hay token en `localStorage` y se muestra el inicio de sesión

### Requirement: Sesión vencida
La SPA SHALL borrar el token, avisar que la sesión venció y volver al inicio de sesión cuando la API responda 401 o el token guardado ya haya expirado (R44F).

#### Scenario: La API responde 401
- **WHEN** una petición con token recibe 401
- **THEN** se borra el token y se muestra el inicio de sesión con el aviso de sesión vencida

#### Scenario: Token expirado antes de la siguiente acción
- **WHEN** el token ya expiró y el administrador hace una acción, incluida una consulta que la API permite sin sesión
- **THEN** se muestra el inicio de sesión con el aviso de sesión vencida

### Requirement: Rutas propias sin recargar
Cada pantalla SHALL tener una ruta propia, y navegar entre pantallas MUST NOT recargar la página; el botón «atrás» del navegador SHALL funcionar (R21F).

#### Scenario: Navegar y volver
- **WHEN** el administrador pasa del listado a otra pantalla y pulsa «atrás»
- **THEN** vuelve al listado, con sus filtros, sin recargar la página
