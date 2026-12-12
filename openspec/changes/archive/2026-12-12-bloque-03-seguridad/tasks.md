# Tareas: bloque 03, seguridad

## 1. Dominio y Aplicación

- [x] 1.1 Entidad `User`, interfaces, DTOs, `AuthService` y `AdminSeeder` con sus pruebas unitarias con Moq; verificar con `dotnet test tests/Catalog.UnitTests`
- [x] 1.2 Opciones `Jwt` (clave, emisor, audiencia), `Admin` y `Cors` con validadores y pruebas unitarias; verificar que los mensajes nombran el parámetro y no su valor

## 2. Persistencia

- [x] 2.1 Configuración Fluent API de `Users`, repositorio y migración `AddUsers`; verificar con las pruebas de esquema (columnas e índice único)

## 3. API

- [x] 3.1 Hash, emisión y validación JWT, `FallbackPolicy` y `POST /auth/login`; verificar con pruebas de integración de 200, 400 y 401, y de token ausente, manipulado y vencido sobre un controlador de prueba
- [x] 3.2 Servicio de siembra al arrancar; verificar que hay exactamente un usuario tras dos arranques y que solo se guarda el hash
- [x] 3.3 Problem Details, CORS, `/api` y cabeceras reenviadas; verificar con pruebas de preflight permitido y denegado, error 500 sin datos sensibles y registros sin contraseña, token ni cadena

## 4. Configuración y verificación

- [x] 4.1 Actualizar `.env.example`, `appsettings` y las pruebas de opciones existentes; verificar que un análisis de secretos no reporta hallazgos (constancia: gitleaks v8.30.1 en Docker, sin red, sobre todo el historial: 12 commits escaneados hasta 3f5a6ac, sin hallazgos)
- [x] 4.2 Correr desde `backend/` `dotnet build`, `dotnet test`, `dotnet format --verify-no-changes` y la revisión de vulnerabilidades, y `openspec validate bloque-03-seguridad`; verificar que todo termina sin errores

## Pendientes (de la verificación del cambio)

- Prueba del escenario "Cadena por User Secrets en desarrollo" (viene del bloque 01).
- Prueba de contraseña de más de 128 caracteres en el inicio de sesión.
- Prueba de que sin `Cors:SpaOrigin` no se autoriza ningún origen.
- Prueba que inserte un nombre de usuario duplicado y compruebe el rechazo.
- Cubrir en la prueba de registros el error 500: el mensaje de una excepción con un dato sensible queda hoy en el registro (R30NF).

## Workflow follow-up

- Archivar el cambio.
