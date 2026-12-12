# Diseño: bloque 03, seguridad

## Context

Ver `proposal.md`. Hoy la API no tiene autenticación ni endpoints; `JwtOptions` solo trae la expiración. La prueba de arquitectura fija las referencias entre capas y las unitarias no pueden referenciar `Catalog.Api`.

## Goals / Non-Goals

**Goals:** autenticación sin estado (R04NF, AD-07), protección por defecto y secretos fuera del repositorio.
**Non-Goals:** ver "Fuera de alcance" en la propuesta.

## Decisions

- **D1. Casos de uso en Application, criptografía en Api.** `AuthService` (login) y `AdminSeeder` dependen de `IUserRepository`, `IPasswordHasher` e `ITokenIssuer`, y se prueban con Moq. El repositorio va en Infrastructure; el hash y la emisión del token, en Api (autenticación, tabla de capas).
- **D2. `PasswordHasher` de ASP.NET Core Identity** (PBKDF2 con sal, del marco compartido). Alternativas: bcrypt (dependencia externa) o PBKDF2 a mano (formato propio).
- **D3. JWT HS256** con emisor, audiencia y expiración validados y `ClockSkew` cero, para que un token vencido se rechace de inmediato. `TimeProvider` inyectado al emitir. Alternativa RS256: no aporta con un solo emisor y validador.
- **D4. `FallbackPolicy` con usuario autenticado.** Lo público se marca con `[AllowAnonymous]`. Como no hay endpoints protegidos todavía, las pruebas de integración agregan un controlador de prueba sin atributos.
- **D5. Siembra en un servicio alojado** que corre antes de aceptar peticiones y crea el administrador solo si la tabla está vacía; si otra réplica gana la carrera, la restricción única se trata como "ya existe". Si la base no está disponible o migrada, el arranque falla. El bloque 09 (servicio `migrate`, AD-09) reutiliza `AdminSeeder` y decide dónde invocarlo.
- **D6. Sin enumeración de usuarios:** con usuario inexistente se verifica un hash señuelo y se responde igual.
- **D7. Errores:** `AddProblemDetails`, `UseExceptionHandler` en todos los entornos (evita la página de desarrollo, que muestra cabeceras) y `UseStatusCodePages` para los 401 sin cuerpo.
- **D8. CORS** con `Cors:SpaOrigin`; vacío en `appsettings.json` (detrás de Nginx el origen es el mismo) y `http://localhost:5173` en desarrollo. `UseCors` va antes de la autenticación para que el preflight no pida token.
- **D9. `UsePathBase("/api")` seguido de `UseRouting` explícito** y `UseForwardedHeaders` (For y Proto) con los proxies conocidos por defecto; las redes de Nginx se configuran en el bloque 09.
- **D10. Secretos de prueba generados en ejecución**, para que un análisis de secretos no encuentre nada en el repositorio.

## Risks / Trade-offs

- [Cambiar `Admin__Password` no actualiza el usuario sembrado] → gestión de usuarios fuera de alcance (S-02); en desarrollo se borra la fila.
- [Un token no se puede revocar antes de expirar] → aceptado: JWT sin estado (AD-07), 60 minutos.
- [Fuerza bruta sobre el login] → el límite de tasa llega con Nginx (bloque 09).

## Migration Plan

Aplicar la migración `AddUsers` (`dotnet ef database update`) y definir los tres secretos antes de arrancar.
