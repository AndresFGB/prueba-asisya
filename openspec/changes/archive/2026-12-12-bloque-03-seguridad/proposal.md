# Propuesta: bloque 03, seguridad

## Why

La API todavía no autentica a nadie y cualquier endpoint que se agregue nacería abierto. Antes de construir el catálogo (bloque 04) hace falta que el administrador inicie sesión y que toda operación que modifica datos nazca protegida (R01F, R06I, R05NF, R08NF, R09NF, R30NF, R37NF).

## What Changes

- `POST /api/auth/login`: valida usuario y contraseña y responde un token JWT con expiración (R01F).
- Tabla `Users` con el administrador (ED-03), sembrado al arrancar si no existe, con la contraseña guardada solo como hash con sal (R06I, R09NF).
- Protección por defecto: todo endpoint exige token salvo los marcados como anónimos (R05NF).
- CORS restringido al origen configurado de la SPA (R37NF).
- La clave de firma y las credenciales del administrador llegan por variables de entorno o User Secrets; `.env.example` las lista con valores ficticios (R08NF).
- Errores como Problem Details y sin datos sensibles en respuestas ni registros (R30NF).
- La API se sirve bajo `/api` y lee las cabeceras reenviadas (reglas de arquitectura).
- **BREAKING** (entorno de desarrollo): la API ya no arranca sin `Jwt:SigningKey`, `Admin:UserName`, `Admin:Password` y una base con las migraciones aplicadas.
- Fuera de alcance: registro de inicios de sesión (R23F, fase 2), salud (R42F), Swagger (R41F), cierre de sesión, límite de tasa (R40NF) y el servicio `migrate` (bloque 09).

## Capabilities

### New Capabilities

- `autenticacion-administrador`: datos del administrador, siembra, inicio de sesión y token.
- `proteccion-api`: protección por defecto, CORS, errores y registros sin datos sensibles.

### Modified Capabilities

- `configuracion-parametros`: la clave de firma y las credenciales del administrador pasan a ser secretos requeridos; se agrega el origen de la SPA.
- `modelo-datos-catalogo`: el esquema se crea con las migraciones del repositorio (ya no solo la inicial).

## Impact

- `Catalog.Domain` (entidad `User`), `Catalog.Application` (caso de uso de login, siembra, opciones), `Catalog.Infrastructure` (configuración, repositorio, migración), `Catalog.Api` (controlador, JWT, hash, CORS, `Program.cs`), pruebas, `.env.example`.
- Dependencia nueva: `Microsoft.AspNetCore.Authentication.JwtBearer` 10.x en `Catalog.Api`.
