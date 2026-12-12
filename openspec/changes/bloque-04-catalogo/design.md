# Design

## Context

Del bloque 01 existen las entidades, el esquema y sus restricciones (`varchar(40)`, `numeric(10,2)`, `CategoryName` único). Del bloque 03, la protección por defecto, Problem Details y el manejador de excepciones. Ver proposal.md.

## Goals / Non-Goals

**Goals:** el catálogo de R02F–R04F y R11F–R13F con las capas ya establecidas (controlador → servicio → repositorio).

**Non-Goals:** carga masiva y `POST /Product` (bloque 06), listado y caché (bloque 05), concurrencia R39F y motivo R25F (fase 2), 503 en el resto de rutas ante caída de la base (R32NF, bloque 09).

## Decisions

- **D1. Un servicio y un repositorio por agregado** (`CategoryService`, `ProductService`), igual que `AuthService`. Alternativa descartada: MediatR o un repositorio genérico, que agregan dependencias o indirección sin uso.
- **D2. Validación con DataAnnotations en los DTOs de entrada**, como `LoginRequest`: `[ApiController]` produce el 400 sin código en el controlador. Atributos propios para la imagen (S-04), los dos decimales y el carácter nulo. Alternativa descartada: FluentValidation, una dependencia más en Application.
- **D3. La categoría inexistente la comprueba el servicio**, no la llave foránea: así es un 400 con el campo y no un 500.
- **D4. Nombre repetido:** se intenta guardar y se traduce la violación de unicidad de PostgreSQL a 409 (como `UserRepository.TryAddAsync`). Consultar antes dejaría una carrera. La unicidad es la del modelo (U1), que distingue mayúsculas. Los nombres se guardan sin espacios en los extremos.
- **D5. Un solo DTO de entrada (`ProductRequest`) y uno de salida (`ProductResponse`)** para crear, consultar y actualizar. `SupplierId` sale en la respuesta y no se acepta en la entrada (lo asigna la fase 2), así que `PUT` lo conserva.
- **D6. `PUT` reemplaza todos los campos editables:** un número omitido vuelve a 0 y `quantityPerUnit` a vacío, como en la creación. Si el producto se borra entre la lectura y el guardado, responde 404.
- **D7. Precio:** entre 0 y 99999999.99 con dos decimales como máximo. Más decimales se rechazan en lugar de redondear en silencio.
- **D8. Imagen:** `/ruta` o URL absoluta http/https. `//host` y `/\host` se rechazan: el navegador los toma como otro servidor, no como ruta relativa.
- **D9. Salud con un controlador** que pregunta a `IDatabaseStatus` (implementado con `CanConnectAsync`). Alternativa descartada: `MapHealthChecks`, que no aparece en la especificación OpenAPI y R41F pide documentar todas las rutas.
- **D10. OpenAPI:** `Microsoft.AspNetCore.OpenApi` (ya presente) más transformadores para el esquema Bearer y el 401; Swagger UI con `Swashbuckle.AspNetCore.SwaggerUI`, sin generar un segundo documento. Se publica en todos los entornos (hasta ahora solo en desarrollo). La interfaz va antes de la autorización porque es un middleware y la política por defecto lo bloquearía.

## Risks / Trade-offs

- [Documentación pública en producción] → Es lo que pide R41F y la arquitectura la declara pública; no expone datos.
- [`PUT` sin control de concurrencia: gana la última escritura] → Aceptado hasta la fase 2 (R39F).
- [`GET /health` tarda el tiempo de espera de Npgsql si la base no responde] → Configurable en la cadena de conexión.
