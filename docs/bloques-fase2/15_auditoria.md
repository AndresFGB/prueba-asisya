# Bloque 15 — Auditoría y no repudio

> Se usa junto con `00_CONTEXTO.md`. El código de `main` (entrega 1) es la base: respeta sus patrones. El back está en `backend/` y la SPA en `frontend/`. `docs/SRS.md` es la fuente de verdad. **Implementa solo los requisitos de este bloque.**

## Valor que entrega

Se sabe quién hizo qué, cuándo, desde dónde y por qué, incluidas las eliminaciones.

## Requisitos del bloque

R22F, R23F, R24F, R25F, R26F, R27F, R28NF, R29NF, R07I, R08I, R49F, R50F

## Decisiones ya tomadas

- El evento de auditoría se escribe en la misma transacción que la operación (R29NF); los fallos, en una transacción aparte después del rollback.
- La tabla es solo de inserción (R28NF). Con una sola cuenta, el no repudio es a nivel de cuenta.

## Modelo de datos

### ED-04 — Registro de auditoría

Evento que deja constancia de una operación. Existe para responder quién hizo qué, cuándo, desde dónde y por qué.

| Atributo | Tipo | Descripción |
|---|---|---|
| AuditId | long | Identificador único, generado por la base de datos. |
| UserId | int? | Usuario que realizó la acción; vacío en un inicio de sesión fallido. |
| UserName | string | Nombre de usuario usado. |
| Action | string | Acción: Crear, Actualizar, Eliminar, Generar, Importar, Cancelar, Reintentar, Deshacer o IniciarSesión. |
| EntityType | string | Tipo de entidad afectada (Producto, Categoría, Carga o Sesión). |
| EntityId | string | Identificador de la entidad afectada. |
| OccurredAt | datetime | Fecha y hora del evento, en UTC. |
| IpAddress | string | IP de origen de la petición. |
| UserAgent | string | Cliente o navegador que hizo la petición. |
| CorrelationId | string | Identificador de la petición, compartido con los registros. |
| Instance | string | Réplica de la API que atendió la petición. |
| OldValues | json | Valores anteriores, en JSON. |
| NewValues | json | Valores nuevos, en JSON. |
| Reason | string | Motivo indicado por el usuario. |
| Result | string | Resultado: Éxito o Fallo, con el detalle del error si falló. |

## Endpoints

Base: `/api`.

| Método | Ruta | Acceso | Requisitos |
|---|---|---|---|
| POST | /auth/login | Público | R01F, R23F |
| DELETE | /categories/{id} | Token | R38F, R25F |
| DELETE | /products/{id} | Token | R13F, R25F |
| DELETE | /products/bulk-loads/{id} | Token | R33F, R25F |
| GET | /audit | Token | R27F |

## Requisitos

### R22F — Registrar la auditoría de las operaciones

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** El sistema debe registrar un evento por cada operación de escritura (crear, actualizar y eliminar productos y categorías; lanzar, cancelar, reintentar y deshacer cargas) con: usuario, acción, entidad e identificador afectados, fecha y hora en UTC, IP de origen, cliente (user agent), identificador de correlación, réplica que la atendió y resultado. Una carga genera eventos por operación, no uno por producto.
- **Razón:** Responde quién hizo qué, cuándo, desde dónde y por qué. Base: ISO/IEC 25010, Seguridad (no repudio y responsabilidad) [4]; OWASP Top 10, A09: fallas de registro y monitoreo [13].
- **Criterio de aceptación:** Tras ejecutar cada tipo de operación existe exactamente un evento con todos sus campos diligenciados; tras una carga de 100.000 productos existen los eventos de la carga, no 100.000.

### R23F — Registrar los inicios de sesión

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** El sistema debe registrar cada intento de inicio de sesión, exitoso o fallido, con el nombre de usuario usado, la fecha y hora, la IP de origen y el resultado, sin guardar la contraseña.
- **Razón:** Los intentos fallidos repetidos son la señal de un ataque de fuerza bruta. Base: OWASP Top 10, A07 y A09 [13].
- **Criterio de aceptación:** Un inicio de sesión fallido y uno exitoso producen un evento cada uno, con resultado distinto, y ninguno contiene la contraseña.

### R24F — Registrar los valores anteriores y nuevos

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** Al actualizar o eliminar un producto o una categoría, el evento de auditoría debe incluir los valores anteriores y, en la actualización, los nuevos.
- **Razón:** Permite saber qué cambió exactamente y reconstruir el estado anterior.
- **Criterio de aceptación:** Tras cambiar el precio de un producto de 100 a 150, el evento muestra 100 como valor anterior y 150 como nuevo.

### R25F — Exigir motivo en toda eliminación

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** Las eliminaciones (de productos, de categorías y la acción de deshacer una carga) deben exigir un motivo, que queda registrado en el evento de auditoría.
- **Razón:** Eliminar no se puede revertir; el motivo responde «por qué» en la auditoría.
- **Criterio de aceptación:** Una eliminación sin motivo responde 400 y no elimina; con motivo, elimina y el evento contiene el motivo. La documentación OpenAPI muestra el motivo como obligatorio.

### R26F — Registrar un motivo opcional al actualizar

- **Tipo:** Funcional · **Prioridad:** Baja
- **Descripción:** Las actualizaciones deben aceptar un motivo opcional, que se registra en el evento de auditoría cuando se envía.
- **Razón:** Completa el «por qué» sin obligar a escribirlo en cada edición.
- **Criterio de aceptación:** Una actualización con motivo lo registra en el evento; una sin motivo se aplica normalmente con el motivo vacío.

### R27F — Consultar la auditoría

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** El sistema debe permitir consultar los eventos de auditoría mediante `GET /audit`, con paginación y filtros por acción, entidad y rango de fechas.
- **Razón:** Sin consulta, el registro no sirve para responder quién hizo qué.
- **Criterio de aceptación:** Filtrar por la acción «Eliminar» y por la fecha de hoy devuelve solo esos eventos; sin token responde 401.

### R28NF — Registro de auditoría inalterable

- **Tipo:** No funcional · **Prioridad:** Media
- **Descripción:** La API no debe poder modificar ni borrar eventos de auditoría: su usuario de base de datos solo tiene permiso de insertar y consultar en esa tabla.
- **Razón:** Un registro que se puede alterar no sirve como evidencia. Base: ISO/IEC 25010, Seguridad (integridad y no repudio) [4].
- **Criterio de aceptación:** Un UPDATE o DELETE sobre la tabla de auditoría ejecutado con el usuario de la API es rechazado por la base de datos.

### R29NF — Atomicidad entre operación y auditoría

- **Tipo:** No funcional · **Prioridad:** Media
- **Descripción:** Cada operación exitosa y su evento de auditoría deben guardarse en la misma transacción; si la operación falla, se revierte y el evento de fallo se guarda en una transacción aparte.
- **Razón:** No hay cambios sin rastro ni rastros de cambios que no ocurrieron, y el rollback no borra la evidencia del fallo.
- **Criterio de aceptación:** Al forzar un error después de escribir un producto, no queda el producto ni un evento de éxito, pero sí un evento de fallo.

### R07I — Datos del evento de auditoría

- **Tipo:** Información · **Prioridad:** Media
- **Descripción:** El sistema debe almacenar de cada evento: usuario, acción, entidad e identificador, fecha y hora en UTC, IP, cliente, identificador de correlación, réplica, valores anteriores y nuevos, motivo y resultado (atributos en ED-04).
- **Razón:** Soporta R22F a R27F.
- **Criterio de aceptación:** El esquema contiene las columnas del elemento ED-04; la fecha se guarda en UTC y los valores anteriores y nuevos en formato JSON.

### R08I — Autoría y control del producto

- **Tipo:** Información · **Prioridad:** Media
- **Descripción:** Cada producto debe guardar quién lo creó y cuándo, quién lo modificó por última vez y cuándo, su posición dentro de la carga que lo creó, y una versión para la concurrencia optimista (atributos en ED-01).
- **Razón:** Cada producto dice quién lo hizo sin crear un evento por producto en las cargas; la carga y la posición permiten deshacer y evitar duplicados (R33F, R25NF).
- **Criterio de aceptación:** Tras una carga, todos sus productos tienen creador, fecha y una posición única dentro de la carga.

### R49F — SPA: eliminar un producto con motivo

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** La SPA debe permitir eliminar un producto desde el listado, pidiendo confirmación y motivo.
- **Razón:** Aplica R25F en la interfaz.
- **Criterio de aceptación:** Sin motivo no se envía la solicitud; con motivo, el producto desaparece del listado.

### R50F — SPA: consultar la auditoría

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** La SPA debe mostrar los eventos de auditoría con filtros por acción, entidad y fechas, y el detalle de cada evento con sus valores anteriores y nuevos.
- **Razón:** Hace visible el quién, qué, cuándo, dónde y por qué sin entrar a la base de datos.
- **Criterio de aceptación:** Tras editar un producto, su evento aparece con el usuario, la fecha, la IP y los valores antes y después.

## Terminado cuando

1. Se cumple el criterio de aceptación de cada requisito del bloque.
2. El código nuevo tiene sus pruebas.
3. Build, pruebas y formato en verde, back y SPA.
