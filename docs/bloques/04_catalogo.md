# Bloque 04 — Catálogo: categorías y productos

> Se usa junto con `00_CONTEXTO.md`. **Implementa solo los requisitos de este bloque.** Prerrequisito: Bloques 01 y 03.

## Valor que entrega

Se crean SERVIDORES y CLOUD, y un producto se crea, consulta con la imagen de su categoría, actualiza y elimina por la API.

## Requisitos del bloque

R02F, R03F, R04F, R11F, R12F, R13F, R07NF, R31NF, R38NF, R40F, R41F, R42F

## Decisiones ya tomadas

- DTOs de entrada y salida con mapeo explícito escrito a mano (R07NF). Los controladores nunca exponen entidades.
- Toda entrada inválida responde 400 con Problem Details, nunca 500 (R31NF, R38NF).
- La categoría es obligatoria al crear o editar un producto por la API, aunque la columna sea opcional (S-15).
- La imagen de la categoría es una ruta relativa que empieza con `/` o una URL http o https (S-04).
- Las rutas descriptivas van en minúscula; `POST /Category` y `POST /Product` son alias de las rutas del enunciado (R40F).

## Modelo de datos

### ED-01 — Producto

Artículo del catálogo que se expone a clientes y procesos internos. Existe para poder consultarlo, listarlo, filtrarlo y gestionarlo.

| Atributo | Tipo | Descripción |
|---|---|---|
| ProductId | int | Identificador único, generado por la base de datos. |
| ProductName | string | Nombre del producto; obligatorio, hasta 40 caracteres (índice I3 del modelo). |
| CategoryId | int? | Categoría a la que pertenece; opcional en la base de datos, como en el modelo, y obligatoria en la API (S-15). |
| QuantityPerUnit | string? | Presentación del producto; opcional, hasta 20 caracteres. |
| UnitPrice | decimal? | Precio unitario con dos decimales; opcional, como en el modelo, con 0 por defecto; mayor o igual a 0 cuando tiene valor. |
| UnitsInStock | short? | Unidades disponibles; opcional, como en el modelo, con 0 por defecto; mayor o igual a 0 cuando tiene valor. |
| UnitsOnOrder | short? | Unidades solicitadas al proveedor; opcional, como en el modelo, con 0 por defecto; mayor o igual a 0 cuando tiene valor. |
| ReorderLevel | short? | Existencia mínima para reordenar; opcional, como en el modelo, con 0 por defecto; mayor o igual a 0 cuando tiene valor. |
| Discontinued | bool? | Indica si el producto ya no se vende; opcional, como en el modelo, con falso por defecto. |
| SupplierId | int? | Proveedor del producto; opcional, como en el modelo. En la entrega 1 la columna existe y queda vacía; la API la asigna en la fase 2. |

### ED-02 — Categoría

Agrupación de productos. Existe para clasificar el catálogo y mostrar la imagen de la categoría en el detalle del producto.

| Atributo | Tipo | Descripción |
|---|---|---|
| CategoryId | int | Identificador único, generado por la base de datos. |
| CategoryName | string | Nombre único de la categoría; obligatorio, hasta 15 caracteres (restricción U1 del modelo). |
| Description | string? | Descripción de la categoría; opcional, sin límite de longitud. |
| Picture | string? | Dirección URL de la imagen de la categoría; opcional, hasta 500 caracteres (S-04). |

## Endpoints

Base: `/api`. **Público** = sin token; **Token** = exige JWT.

| Método | Ruta | Acceso | Requisitos |
|---|---|---|---|
| GET | /health | Público | R42F |
| POST | /categories  (alias: POST /Category) | Token | R02F, R40F |
| GET | /categories | Público | R03F |
| POST | /products | Token | R04F |
| GET | /products/{id} | Público | R11F |
| PUT | /products/{id} | Token | R12F, R39F |
| DELETE | /products/{id} | Token | R13F, R25F |
| POST | /products/bulk-loads/generate  (alias: POST /Product) | Token | R05F, R06F, R40F |

## Requisitos

### R02F — Crear categorías

- **Tipo:** Funcional · **Prioridad:** Alta
- **Descripción:** El sistema debe permitir crear una categoría con nombre, descripción e imagen mediante `POST /categories`. La imagen es una ruta relativa que empieza con «/» o una URL http o https (S-04).
- **Razón:** Endpoint exigido por el enunciado (`POST /Category`, §3); las categorías SERVIDORES y CLOUD se crean por esta vía (§2). La ruta del enunciado se conserva como alias (R40F).
- **Criterio de aceptación:** Una solicitud válida responde 201 con la categoría creada; un nombre repetido responde 409; un nombre vacío o una imagen con otro formato responde 400.

### R03F — Listar categorías

- **Tipo:** Funcional · **Prioridad:** Alta
- **Descripción:** El sistema debe devolver la lista de categorías existentes mediante `GET /categories`.
- **Razón:** Requisito derivado: los formularios de producto de la SPA necesitan elegir la categoría (R19F, R20F).
- **Criterio de aceptación:** Tras crear SERVIDORES y CLOUD, la consulta devuelve ambas con identificador, nombre, descripción e imagen.

### R04F — Crear un producto

- **Tipo:** Funcional · **Prioridad:** Alta
- **Descripción:** El sistema debe permitir crear un producto individual, con sus datos y una categoría existente, mediante `POST /products`. Solo el nombre y la categoría son obligatorios; los valores numéricos que se omitan toman 0 y el indicador de descontinuado, falso.
- **Razón:** El enunciado pide formularios para crear productos en la SPA (R19F) pero no define su endpoint; el `POST /Product` del enunciado se reserva para la generación masiva (R05F).
- **Criterio de aceptación:** Datos válidos responden 201 con el producto creado; datos inválidos (por ejemplo precio negativo o categoría inexistente) responden 400 con el detalle del error.

### R11F — Consultar el detalle de un producto con la imagen de su categoría

- **Tipo:** Funcional · **Prioridad:** Alta
- **Descripción:** El sistema debe devolver todos los datos de un producto, junto con el nombre y la imagen de su categoría, mediante `GET /products/{id}`.
- **Razón:** La prueba exige el detalle de producto con la foto de la categoría (§3).
- **Criterio de aceptación:** Para un identificador existente responde 200 con los datos del producto y la imagen de la categoría; para uno inexistente responde 404.

### R12F — Actualizar un producto

- **Tipo:** Funcional · **Prioridad:** Alta
- **Descripción:** El sistema debe permitir actualizar los datos de un producto existente mediante `PUT /products/{id}`.
- **Razón:** La prueba exige DELETE o PUT para actualizar o borrar productos (§3); se implementan ambos.
- **Criterio de aceptación:** Con datos válidos responde 200 y la consulta posterior refleja los cambios; con identificador inexistente responde 404; con datos inválidos responde 400.

### R13F — Eliminar un producto

- **Tipo:** Funcional · **Prioridad:** Alta
- **Descripción:** El sistema debe permitir eliminar un producto existente mediante `DELETE /products/{id}`.
- **Razón:** La prueba exige DELETE o PUT para actualizar o borrar productos (§3); se implementan ambos. El motivo obligatorio (R25F) se agrega en la fase 2.
- **Criterio de aceptación:** Responde 204 y la consulta posterior del mismo identificador responde 404; un identificador inexistente responde 404.

### R07NF — Uso exclusivo de DTOs con mapeo explícito

- **Tipo:** No funcional · **Prioridad:** Alta
- **Descripción:** La API debe recibir y devolver únicamente DTOs, y la conversión entre entidades y DTOs debe hacerse con código de mapeo explícito.
- **Razón:** La prueba exige DTOs y mapeo explícito, sin exponer entidades (§1). ISO/IEC 25010: Mantenibilidad (modularidad).
- **Criterio de aceptación:** En la revisión del código y del esquema OpenAPI ningún controlador recibe ni devuelve tipos del Dominio, y cada conversión está en un método de mapeo escrito a mano y cubierto por pruebas unitarias.

### R31NF — Entradas inválidas sin error 500

- **Tipo:** No funcional · **Prioridad:** Alta
- **Descripción:** Ante entradas inválidas o mal formadas, la API debe responder con un código 4xx y un mensaje que indique el problema, nunca con 500.
- **Razón:** Concreta el «robusta» del enunciado de forma verificable. ISO/IEC 25010: Fiabilidad (tolerancia a fallos).
- **Criterio de aceptación:** Una batería de pruebas con valores límite y entradas mal formadas (JSON inválido, tipos erróneos, identificadores negativos, textos excesivos) produce 0 respuestas 500.

### R38NF — Errores en formato estándar

- **Tipo:** No funcional · **Prioridad:** Media
- **Descripción:** Todas las respuestas de error deben usar el formato Problem Details (RFC 9457), con el detalle de cada campo inválido cuando aplique.
- **Razón:** Los clientes y procesos que consumen la API pueden tratar todos los errores de la misma forma [17].
- **Criterio de aceptación:** Las respuestas 400, 401, 404, 409 y 503 de la batería de pruebas tienen el tipo de contenido `application/problem+json`.

### R40F — Conservar las rutas del enunciado

- **Tipo:** Funcional · **Prioridad:** Alta
- **Descripción:** Las rutas `POST /Category` y `POST /Product` del enunciado deben responder igual que `POST /categories` y `POST /products/bulk-loads/generate`. Las demás rutas del enunciado ya coinciden, porque ASP.NET Core no distingue mayúsculas en las rutas.
- **Razón:** El enunciado nombra estas rutas; conservarlas como alias cumple el contrato pedido, y las rutas descriptivas hacen el contrato legible (supuesto S-13).
- **Criterio de aceptación:** La misma solicitud enviada a la ruta del enunciado y a la descriptiva produce el mismo resultado; el README incluye la tabla de equivalencias.

### R41F — Publicar la documentación OpenAPI

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** La API debe publicar su especificación OpenAPI y una interfaz interactiva (Swagger) con cada ruta, sus parámetros, sus respuestas y cuáles exigen token.
- **Razón:** El enunciado expone la información a clientes y procesos internos, que necesitan saber cómo consumirla.
- **Criterio de aceptación:** La documentación responde 200 y contiene todas las rutas de la tabla de endpoints con sus códigos de respuesta.

### R42F — Informar el estado de salud

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** La API debe exponer `GET /health`, que indica si está operativa y si alcanza la base de datos.
- **Razón:** Lo necesitan el balanceador, para no enviar tráfico a una réplica caída, y R32NF, para comprobar la recuperación.
- **Criterio de aceptación:** Con la base de datos disponible responde 200; con la base de datos detenida responde 503.

## Supuestos que aplican

- **S-04:** Las imágenes (Categories.Picture y Employees.Photo) se guardan como dirección URL. En la entrega 1, las imágenes de las categorías son archivos estáticos con licencia libre, incluidos en el repositorio y servidos por Nginx (por ejemplo, /img/categorias/servidores.webp).
- **S-13:** Las rutas principales son descriptivas y en inglés; las del enunciado se conservan como alias.
- **S-15:** CategoryID es obligatorio en la API al crear o editar un producto; en la base de datos la columna es opcional, como en el modelo.

## Terminado cuando

1. Se cumple el criterio de aceptación de cada requisito de este bloque.
2. El código nuevo tiene sus pruebas unitarias, con dobles de prueba en lugar de dependencias externas.
3. Se cumple la definición de terminado de `00_CONTEXTO.md`.
