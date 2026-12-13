# Verificación de las pruebas automatizadas del back-end

| Campo | Valor |
|---|---|
| Fecha de la auditoría | 2026-12-12 |
| Rama | `bloque-05-listado` |
| Commit | `718b67f` (HEAD) |
| Versión del SRS | 0.6 (`docs/SRS.md`) |
| Estado auditado | El árbol de trabajo tal como estaba en la auditoría: el commit `718b67f` más 34 entradas de cambios sin confirmar (modificados y sin seguimiento). Este documento describe ese estado y no los commits posteriores. |
| Nota de actualización | El inventario y la ejecución se rehicieron después de que otro agente terminara los grupos 2 a 5 del bloque 05 (`ProductListQueryTests`, `ProductListServiceTests`, `ProductListApiTests`, `CacheTests`, y ajustes en `PostgresFixture` con `max_connections=500`). Las líneas citadas se comprobaron de nuevo contra el árbol actual. |

Este documento revisa cada prueba automatizada del back-end (`backend/tests/`), registra qué mide, qué espera, su resultado real y si de verdad detectaría un defecto. Se cruza además con los requisitos de los bloques 01 a 05 para responder qué se mide realmente y qué no.

---

## 1. Alcance y método

**Normas aplicadas.**
- ISO/IEC/IEEE 29119-2 (procesos de prueba): estrategia, entorno, criterios de entrada y salida, incidentes y cobertura (sección 3).
- ISO/IEC/IEEE 29119-3 (documentación de prueba): para cada caso, identificador, condición de prueba (qué mide), entrada, acción, oráculo y trazabilidad (sección 4).
- ISO/IEC/IEEE 29119-4 (técnicas de diseño): técnica empleada en cada caso y ejemplos (sección 5).

**Alcance.** 24 archivos con pruebas (`[Fact]` o `[Theory]`):
- `backend/tests/Catalog.UnitTests`: 10 archivos, sin base de datos, sin Docker.
- `backend/tests/Catalog.IntegrationTests`: 14 archivos, con PostgreSQL real en contenedor (Testcontainers) y `WebApplicationFactory`.

`CatalogApiTest.cs` tiene sufijo "Test" pero es una clase base abstracta sin `[Fact]`. Se excluye del inventario. Tampoco se cuentan los archivos auxiliares (`ApiFactory`, `PostgresFixture`, `ProbeController`, etc.).

**Cómo se ejecutó.** Todo desde `backend/`:
1. `dotnet test` con `--logger "console;verbosity=normal"` y `--logger "trx;..."`. Resultado: 129 unitarias y 180 de integración, todas aprobadas.
2. `dotnet test --collect:"XPlat Code Coverage"` (coverlet, incluido en los proyectos de prueba). Resultado: mismas cifras; se usó para la cobertura de la sección 3.

Ninguna prueba se modificó. No se ejecutó ningún comando sobre el código de producción salvo la compilación implícita de `dotnet test`.

**Limitaciones de la auditoría.**
- No se ejecutaron los flujos de CI en GitHub Actions. La verificación de R10NF, R11NF y R17NF se evaluó leyendo `.github/workflows/ci.yml`.
- No se ejecutaron pruebas de carga (no existen scripts k6 en el repositorio).
- Los tiempos de respuesta, la memoria y la resistencia ante caídas de la base de datos se evaluaron por lectura, no por medición.

---

## 2. Resumen ejecutivo

| Nivel | Archivos | Casos | Aprobados | Fallidos | Omitidos |
|---|---|---|---|---|---|
| Unitarias (`Catalog.UnitTests`) | 10 | 129 | 129 | 0 | 0 |
| Integración (`Catalog.IntegrationTests`) | 14 | 180 | 180 | 0 | 0 |
| **Total** | **24** | **309** | **309** | **0** | **0** |

Los casos se cuentan por fila: un `[Theory]` con N filas cuenta N casos. La segunda ejecución (con cobertura) dio el mismo resultado: 129 y 180 aprobados.

**Respuesta directa a la pregunta de qué se mide realmente:**

- **Todas las pruebas pasan, pero no todas verifican lo que su nombre o el requisito exigen.** Hay 5 pruebas débiles (4 en sentido estricto y 1 que compara de forma parcial) y 1 falsa-segura.
- **La falsa-segura es la comprobación de que la contraseña del administrador se guarda como hash** (`LoginTests.cs:99`). Pasa con cualquier codificación que no contenga la contraseña en texto literal, incluida la codificación Base64. No prueba la exigencia R09NF.
- **Hay 6 requisitos de los bloques 01 a 05 sin prueba automatizada de su criterio de aceptación**: R02NF y R39NF (ambos del bloque 05), R18NF, R33NF, R07NF y R08NF. Otros 2 (R09NF y R42F) tienen cobertura parcial. Otros 3 (R10NF, R11NF y R17NF) solo se verifican en CI, que no se ejecutó en esta auditoría.
- **Del bloque 05, lo funcional está cubierto** (paginación, filtros, búsqueda, orden, inyección y caché). **Lo no cubierto son los dos requisitos de tiempo de respuesta (R02NF y R39NF)**. El propio bloque los difiere a después del bloque 06 y no hay scripts de k6 en el repositorio, así que es un hueco conocido, no un descuido.
- **La cobertura de Dominio está por debajo de la meta S-08 (70 %)**: 57,6 %. La causa es la entidad `Supplier`, con 0 % de líneas cubiertas. Ni CI ni el pipeline aplican ningún umbral.
- **El riesgo más claro de falsos fallos es el tiempo real**: `CacheTests.cs:44-68` depende de un TTL de 1 s y de un `Task.Delay` de 1,5 s.

---

## 3. Proceso (ISO/IEC/IEEE 29119-2)

### 3.1 Estrategia de prueba

| Nivel | Propósito | Herramientas | Dobles o entorno real |
|---|---|---|---|
| Unitario | Reglas de Dominio y Aplicación, validaciones, opciones y arquitectura (dependencias entre proyectos). | xUnit 2.9.3, Moq 4.20.72. | Dobles (`Mock<...>`, `MockBehavior.Strict`). Sin base de datos ni Docker. |
| Integración | Contratos HTTP de la API, esquema real de PostgreSQL, caché, seguridad y configuración. | `WebApplicationFactory` (`Microsoft.AspNetCore.Mvc.Testing` 10.0.16), Testcontainers, PostgreSQL real (`postgres:18-alpine`, `PostgresFixture.cs:15`). | Ninguno para la base de datos. Está prohibido el proveedor InMemory (comprobado: no aparece en el código). |

**Aislamiento.** Un único contenedor de PostgreSQL por colección (`PostgresCollection`). Cada prueba de la API crea su propia base de datos migrada (`PostgresFixture.CreateDatabaseAsync`). La configuración de variables de entorno se aísla con `EnvironmentCollection` sin paralelismo.

**Riesgos del plan de prueba.**
- Tiempo real: TTL de caché y expiración de tokens (`CacheTests.cs`, `LoginTests.cs:23`).
- Dependencia de Docker: sin Docker, las integraciones fallan al arrancar. El mensaje de `PostgresFixture.cs:36-38` lo indica.
- Acoplamiento a texto de registro: la prueba de caché comprueba una línea de log (`MemoryCatalogCache.cs:40`).
- Collation de PostgreSQL: el orden por nombre lo decide la base, no la prueba (ver `IT-List-12`).

### 3.2 Entorno de ejecución

| Elemento | Valor observado |
|---|---|
| Sistema operativo | Windows 11 (Docker Desktop sobre WSL2) |
| SDK de .NET | `dotnet --version` reporta 11.0.101. `backend/global.json` fija `10.0.405` con `rollForward: latestFeature`. |
| Runtime de las pruebas | net10.0 (el adaptador de xUnit VSTest 3.1.4 corre sobre .NET 10.0.16). |
| Docker | Server 26.1.4 (Docker Desktop), conectado por `npipe`. |
| Imagen de base de datos | `postgres:18-alpine` (Testcontainers), con `max_connections=500` (`PostgresFixture.cs:30`) para que la suite completa no agote el pool. |
| Contenedor de Ryuk | `testcontainers/ryuk:0.14.0`. |

### 3.3 Criterios de entrada

| Criterio | Estado |
|---|---|
| Compilación sin errores. | Cumplido. |
| Docker encendido para integración. | Cumplido (Docker Desktop activo durante la ejecución). |
| Paquetes restaurados. | Cumplido. |
| Versión del SRS y commit identificados. | Cumplido (SRS 0.6, commit `718b67f`). |

### 3.4 Criterios de salida

| Criterio | Resultado |
|---|---|
| Todas las pruebas ejecutadas. | Cumplido: 309 de 309. |
| Ninguna prueba fallida ni omitida. | Cumplido: 0 fallidas, 0 omitidas. |
| Cobertura de Dominio y Aplicación ≥ 70 % (S-08, R41NF). | **No cumplido.** Dominio 57,6 %. Aplicación 97,8 % (unitarias). |
| Criterios de aceptación de los bloques 01 a 05 con prueba. | **Parcial.** Faltan R02NF, R39NF (bloque 05), R07NF, R18NF, R33NF y R08NF (ver sección 6). |
| Umbral de cobertura aplicado en el pipeline. | **No cumplido.** `ci.yml:45-47` ejecuta `dotnet test` sin recoger cobertura ni aplicar umbral. |

### 3.5 Cobertura medida (coverlet, cobertura de líneas)

**Unitarias** (informe de `Catalog.UnitTests`):

| Paquete | Líneas cubiertas / válidas | Cobertura |
|---|---|---|
| Catalog.Application | — | **97,8 %** |
| Catalog.Domain | — | **57,6 %** (incumple S-08) |
| Total Application + Domain | 416 / 439 | 94,8 % |

**Integración** (informe de `Catalog.IntegrationTests`):

| Paquete | Cobertura |
|---|---|
| Catalog.Api | 61,3 % |
| Catalog.Application | 92,9 % |
| Catalog.Domain | 57,6 % |
| Catalog.Infrastructure | 96,9 % |

**Causa de la cobertura baja de Dominio.** La clase `Catalog.Domain.Entities.Supplier` (`backend/src/Catalog.Domain/Entities/Supplier.cs`) tiene 0 % de líneas cubiertas: ninguna prueba la instancia. `Product` tiene 91,7 %. `Category` y `User` tienen 100 %.

El cálculo de cobertura excluye ensamblados de test y código generado, pero los auto-properties de `Supplier` cuentan como líneas válidas. Por eso la entidad, sin lógica, baja el porcentaje del paquete a 57,6 %.

### 3.6 Incidentes durante la ejecución

| Incidente | Clasificación | Tratamiento |
|---|---|---|
| Ambos proyectos de prueba escribieron el mismo `resultados.trx`. La consola muestra `ADVERTENCIA: Se sobrescribirá el archivo de resultados`. El TRX final contiene solo las 180 de integración. | Incidente de proceso (el reporte TRX no es fiable por proyecto). | Se tomaron los conteos de la consola y de la segunda ejecución. Acción recomendada: un `LogFileName` distinto por proyecto (sección 7). |
| Mensajes `fail: Microsoft.Extensions.Hosting.Internal.Host[11]` (Hosting failed to start) en la salida. | No es un fallo. Son los registros esperados de `OptionsBindingTests`, que prueban arranques inválidos. | Ninguno. |
| Ningún caso fallido ni omitido. | — | — |

---

## 4. Documentación de cada prueba (ISO/IEC/IEEE 29119-3)

**Convenciones.**
- *Resultado*: estado en la ejecución (todos Aprobado).
- *Técnica*: ver sección 5.
- *Calidad*: **Sólida** (detecta un defecto del requisito), **Débil** (no lo detecta de forma fiable), **Falsa-segura** (pasa aunque el requisito no se cumpla), o **Observación** (sólida con una reserva indicada).
- Las referencias `archivo:línea` apuntan a `backend/tests/...`, salvo que se indique otra ruta.

### 4.1 Pruebas unitarias (129 casos, 10 archivos)

#### 4.1.1 Arquitectura y dependencias

| ID | Archivo y método | Qué mide | Entrada y acción | Oráculo (assert) | Trazado | Técnica | Resultado | Calidad y hallazgos |
|---|---|---|---|---|---|---|---|---|
| UT-Arq-01 | `Architecture/LayerDependencyTests.cs:25` `Project_references_match_the_layer_table` (6 filas) | Que cada proyecto referencie exactamente los proyectos de la tabla de capas. | Lee los `ProjectReference` de cada `.csproj` con XDocument. | Sin referencias prohibidas y sin referencias esperadas faltantes (`Assert.True` sobre `Except`). | R13NF | Estructura (arquitectura) | 6/6 aprobadas | **Sólida.** Compara en ambos sentidos. |
| UT-Arq-02 | `LayerDependencyTests.cs:41` `Domain_assembly_references_no_other_layer_nor_persistence` | Que Dominio no dependa de otra capa ni de EF Core o Npgsql. | Reflexión sobre `GetReferencedAssemblies()`. | Lista de ensamblados prohibidos vacía. | R13NF | Estructura | 1/1 | **Sólida.** Solo ve referencias que el IL usa; lo complementa UT-Arq-04. |
| UT-Arq-03 | `LayerDependencyTests.cs:57` `Application_assembly_references_only_domain_and_no_persistence` | Que Aplicación solo dependa de Dominio y no de persistencia. | Igual que UT-Arq-02. | Lista de prohibidos vacía. | R13NF | Estructura | 1/1 | **Sólida.** |
| UT-Arq-04 | `LayerDependencyTests.cs:84` `Inner_layer_package_references_are_allowed_and_free_of_persistence` (2 filas) | Que Dominio no tenga paquetes NuGet y Aplicación solo `Microsoft.Extensions.Options`. | Lee los `PackageReference` del csproj. | Sin persistencia y sin paquetes no permitidos. | R13NF, R20NF | Estructura | 2/2 | **Sólida.** Cubre paquetes referenciados que no se usan, que la reflexión no ve. |
| UT-Arq-05 | `LayerDependencyTests.cs:103` `Unit_tests_do_not_reference_containers_nor_database_drivers` | Que el proyecto de pruebas unitarias no dependa de Testcontainers ni de Npgsql. | Lee los `PackageReference` de `Catalog.UnitTests`. | Lista de prohibidos vacía. | R20NF | Estructura | 1/1 | **Sólida.** |

#### 4.1.2 Autenticación

| ID | Archivo y método | Qué mide | Entrada y acción | Oráculo (assert) | Trazado | Técnica | Resultado | Calidad y hallazgos |
|---|---|---|---|---|---|---|---|---|
| UT-Auth-01 | `Auth/AdminSeederTests.cs:19` `Creates_the_admin_storing_only_the_hash` | Que el administrador se guarde con el hash devuelto por el hasher, no con la contraseña en claro. | Hasher devuelve `"hash"` para `"clave-de-prueba"`. Ejecuta `SeedAsync`. | `saved.UserName == "admin"`, `saved.PasswordHash == "hash"`, y `SeedAsync` devuelve `true`. | R06I, R09NF | Dobles, comportamiento | 1/1 | **Sólida.** El stub devuelve un valor distinto de la contraseña, así que detectaría un almacenamiento en claro. |
| UT-Auth-02 | `AdminSeederTests.cs:35` `Does_nothing_when_a_user_already_exists` | Que no se cree un segundo administrador. | `AnyAsync` devuelve `true`. | `SeedAsync` devuelve `false` y `TryAddAsync` nunca se llama. | R06I, S-02 | Dobles, interacción | 1/1 | **Sólida.** |
| UT-Auth-03 | `Auth/AuthServiceTests.cs:20` `Valid_credentials_return_the_issued_token` | Que con credenciales válidas se devuelva el token emitido. | Usuario existente, hash verificado como correcto, token simulado. | `AccessToken == "token"`, `TokenType == "Bearer"`, `ExpiresAt` igual al emitido. | R01F | Dobles | 1/1 | **Sólida.** Solo verifica la capa de servicio; la firma real está en la integración. |
| UT-Auth-04 | `AuthServiceTests.cs:36` `Wrong_password_returns_nothing_and_issues_no_token` | Que una contraseña incorrecta no emita token. | Verificación de hash devuelve `false`. | `response` es `null` y `Issue` nunca se llama. | R01F | Dobles | 1/1 | **Sólida.** |
| UT-Auth-05 | `AuthServiceTests.cs:48` `Unknown_user_still_verifies_a_decoy_hash` | Que un usuario inexistente también ejecute una verificación de hash (mitigación de enumeración por tiempo). | Usuario `otro` no existe. | `Verify("senuelo","clave")` se llama una vez; `response` es `null`. | R01F, R09NF (diseño) | Dobles, interacción | 1/1 | **Sólida.** No mide el tiempo real, solo la llamada. |
| UT-Auth-06 | `AuthServiceTests.cs:60` `Decoy_hash_is_computed_once_for_many_unknown_users` | Que el hash señuelo se calcule una sola vez para varias peticiones. | Dos servicios con el mismo `DecoyPasswordHash`. | `Hash` se llama 1 vez; `Verify` se llama 2 veces. | R09NF (diseño), regresión | Dobles, regresión | 1/1 | **Sólida.** |

#### 4.1.3 Categorías

| ID | Archivo y método | Qué mide | Entrada y acción | Oráculo (assert) | Trazado | Técnica | Resultado | Calidad y hallazgos |
|---|---|---|---|---|---|---|---|---|
| UT-Cat-01 | `Catalog/CategoryServiceTests.cs:15` `Create_maps_every_field_trims_the_name_and_returns_the_new_id` | Mapeo completo, recorte del nombre y caché invalidada al crear. | Nombre `"  CLOUD "`. Repositorio asigna id 7. | `CategoryId == 7`, `CategoryName == "CLOUD"`, descripción e imagen iguales, `Remove("categories")` una vez. | R02F, R36NF | Dobles, comportamiento | 1/1 | **Sólida.** |
| UT-Cat-02 | `CategoryServiceTests.cs:39` `Create_returns_null_when_the_name_already_exists_and_keeps_the_cache` | Que un nombre repetido devuelva `null` sin tocar la caché. | `TryAddAsync` devuelve `false`. | `response == null`; `Remove` nunca se llama. | R02F, R36NF | Dobles | 1/1 | **Sólida.** |
| UT-Cat-03 | `CategoryServiceTests.cs:53` `List_maps_every_category_and_caches_the_list` | Mapeo de la lista y escritura en caché. | Dos categorías; caché vacía. | Nombres en orden `["CLOUD","SERVIDORES"]`; campos de la primera; `Set("categories", ...)` llamado. | R03F, R36NF | Dobles | 1/1 | **Sólida.** |
| UT-Cat-04 | `CategoryServiceTests.cs:72` `List_serves_the_cached_categories_without_querying_the_repository` | Que con caché llena no se consulte el repositorio. | `TryGet` devuelve la lista. | `Assert.Same(cached, response)`; `VerifyNoOtherCalls` en el repositorio. | R36NF | Dobles, transición de estados | 1/1 | **Sólida.** |

#### 4.1.4 Listado de productos: parámetros y validación

| ID | Archivo y método | Qué mide | Entrada y acción | Oráculo (assert) | Trazado | Técnica | Resultado | Calidad y hallazgos |
|---|---|---|---|---|---|---|---|---|
| UT-Cat-05 | `Catalog/ProductListQueryTests.cs` (36 casos en 12 métodos; líneas 10, 28, 38, 48, 55, 63, 78, 93, 109, 123, 135, 143) | Reglas de `ProductListQuery`: página y tamaño ≥ 1, precios ≥ 0, mínimo ≤ máximo, búsqueda de hasta 40 caracteres sin `\0`, orden y dirección de lista permitida sin distinguir mayúsculas, orden por defecto. | `Validator.TryValidateObject` con `validateAllProperties`; `ProductSorting.TryParseField` y `TryParseDirection`. | Lista exacta de miembros inválidos (`["Page"]`, `["MaxPrice"]`, etc.) o lista vacía. Para orden y dirección, el valor enumerado devuelto. | R07F, R09F, R10F, R36F, R31NF | **Partición de equivalencia, valores límite**, error/ataque (`ProductName; DROP TABLE`) | 36/36 | **Sólida.** Los límites son 0/1 para página, 40/41 caracteres en búsqueda, `-0,01` para precio, `100/100` y extremos abiertos para el rango. Las filas de ataque confirman el rechazo, no solo la ausencia de excepción. |
| UT-Cat-06 | `Catalog/ProductListServiceTests.cs` (5 casos: líneas 20, 30, 53, 68, 81) | Lógica de `ProductService.ListAsync`: validación de tamaño máximo, páginas, desbordamiento, traducción del orden. | Repositorio con dobles estrictos. | Página 2 de 45 con tamaño 20: `(2, 20, 45, 3)` y ids 21 y 22; `Offset` 20 y `PageSize` 20; desbordamiento devuelve `(int.MaxValue, 20, 0, 0)` sin llamar al repositorio. | R07F, R36F | Tabla de decisión, valores límite, prueba de estado | 5/5 | **Sólida.** Observación: `null` como señal de validación fallida (línea 25) acopla la prueba a esa convención. |
| UT-Cat-07 | `Catalog/ProductServiceTests.cs` (12 casos: líneas 29, 60, 71, 84, 104, 116, 134, 170, 193, 212) | Casos de uso de producto: crear con valores por defecto, no crear con categoría inexistente, no invalidar caché al crear, leer con categoría, leer desde caché, actualizar, no actualizar si falta el producto o la categoría, borrar con o sin existencia. | Repositorio y caché con `MockBehavior.Strict`. | Campos del `ProductResponse` (incluidos los valores por defecto `0`, `false`), `Status` del resultado, `Remove("product:5")` solo cuando corresponde. | R04F, R11F, R12F, R13F, R36NF | Dobles, tabla de decisión, transición de estados (caché) | 12/12 | **Sólida.** Los dobles estrictos hacen que cualquier llamada no prevista falle. |
| UT-Cat-08 | `Catalog/RequestValidationTests.cs` (28 casos: líneas 18, 33, 45, 51, 57, 69, 78, 93) | Reglas de DTO: formato de imagen, nombre de categoría, precio con dos decimales y ≤ 99.999.999,99, cantidades ≥ 0 y longitudes, usuario sin `\0`. | `Validator.TryValidateObject`. | Lista de miembros inválidos. | R02F, R04F, R31NF, S-04, S-15 | **Partición de equivalencia** (formatos válidos e inválidos de URL), **valores límite** (`99999999.99` válido, `100000000` inválido, `1.005` inválido), **error/ataque** (`javascript:`, `//otro`, `/\otro`, `\0`) | 28/28 | **Sólida.** El conjunto de rechazo de URL cubre los vectores típicos de esquema y ruta. |

#### 4.1.5 Opciones de configuración

| ID | Archivo y método | Qué mide | Entrada y acción | Oráculo (assert) | Trazado | Técnica | Resultado | Calidad y hallazgos |
|---|---|---|---|---|---|---|---|---|
| UT-Opt-01 | `Options/OptionsValidatorTests.cs` (12 casos: líneas 10, 19, 37, 45, 53, 64, 72, 80) | Que los valores por defecto de la tabla de S-09 se cumplan y que los valores no positivos o inconsistentes se rechacen nombrando el parámetro. | Validadores con valores por defecto, límites y valores incorrectos. | `Succeeded` o `Failed`; mensaje que contiene el nombre del parámetro (por ejemplo `Pagination:MaxPageSize`). | R35NF, S-09 | **Valores límite**, tabla de decisión | 12/12 | **Sólida.** Observación: en la fila `(20, 0, "MaxPageSize")` la aserción también la cumple el fallo de `DefaultPageSize > MaxPageSize`; el `Contains` no distingue qué fallo es el que aparece. |
| UT-Opt-02 | `Options/SecurityOptionsValidatorTests.cs` (15 casos: líneas 10, 23, 34, 46, 58) | Clave de firma ≥ 32 bytes sin revelarla; credenciales de administrador válidas; origen de la SPA con formato válido. | Validadores con claves cortas, orígenes con comodín o con ruta. | `Failed`; el mensaje contiene `Jwt:SigningKey` y no la clave corta; `Succeeded` o `Failed` por origen. | R08NF, R37NF, R05NF | **Partición de equivalencia, error/ataque** (comodín `*`, rutas, esquemas) | 15/15 | **Débil (parcial)** en `Missing_or_short_signing_key_fails_without_showing_it` (líneas 16-19): si la clave es vacía, la comprobación de que no aparece en el mensaje se omite con un `if`. El caso vacío no verifica nada sobre fuga. **Resto, sólido.** |

**Subtotal unitarias:** 11 + 6 + 4 + 36 + 5 + 12 + 28 + 12 + 15 = **129**.

### 4.2 Pruebas de integración (180 casos, 14 archivos)

#### 4.2.1 Caché (R36NF)

| ID | Archivo y método | Qué mide | Entrada y acción | Oráculo (assert) | Trazado | Técnica | Resultado | Calidad y hallazgos |
|---|---|---|---|---|---|---|---|---|
| IT-Cache-01 | `Catalog/CacheTests.cs:17` `Product_detail_is_served_from_cache_before_expiring` | Que la segunda consulta del detalle venga de la caché aunque la base haya cambiado. | Crea producto; lee; cambia el nombre por SQL directo; lee de nuevo. | El segundo `GET` devuelve el nombre original; SQL devuelve el nuevo; el log contiene `Caché: acierto para product:N.`. | R36NF | Transición de estados (miss → hit), prueba de caja negra con verificación del log | 1/1 | **Observación.** Sólida, pero la aserción principal depende del texto del log (`MemoryCatalogCache.cs:40`, nivel Debug). Cambiar el mensaje rompe la prueba aunque el comportamiento sea correcto. |
| IT-Cache-02 | `CacheTests.cs:44` `Product_detail_is_read_again_after_the_configured_expiration` | Que tras expirar el TTL se vuelva a leer la base. | TTL de 1 s (`CacheDurationSeconds = 1`, línea 46); lectura; cambio por SQL; lectura; `Task.Delay(1.5 s)` (línea 65); lectura. | Antes de la espera, el valor es `"Antes"`; después, `"Después"`. | R36NF | Transición de estados (expiración) | 1/1 | **Débil.** Depende del reloj real. Si el proceso se detiene más de 1 s entre el cambio y la primera lectura, la primera aserción falla; si la expiración se retrasa, la segunda puede fallar. Ver sección 7. |
| IT-Cache-03 | `CacheTests.cs:71` `Unknown_product_is_not_cached_and_a_later_insert_is_visible` | Que un 404 no se guarde en caché y que un alta posterior sea visible. | Crea, borra por SQL, lee (404), inserta con el mismo id por SQL, lee. | 404 con `application/problem+json`; después `ProductName == "Resucitado"`. | R36NF, R11F | Transición de estados | 1/1 | **Sólida.** Si el 404 se cacheara, la segunda lectura devolvería 404. |
| IT-Cache-04 | `CacheTests.cs:98` `Update_through_the_api_invalidates_the_cached_detail` | Que una actualización por la API invalide la caché de la misma réplica. | Lee (cachea); `PUT`; lee. | `PUT` 200; el nuevo `GET` devuelve `"Actualizado"`. | R36NF, R12F | Transición de estados | 1/1 | **Sólida.** Sin invalidación devolvería `"Antes"` dentro de los 30 s por defecto. |
| IT-Cache-05 | `CacheTests.cs:116` `Delete_through_the_api_invalidates_the_cached_detail` | Que un borrado invalide la caché. | Lee (cachea); `DELETE` 204; lee. | 204; después 404. | R36NF, R13F | Transición de estados | 1/1 | **Sólida.** |
| IT-Cache-06 | `CacheTests.cs:130` `Category_list_is_cached_and_creating_a_category_invalidates_it` | Caché de categorías: acierto, invalidación al crear. | Crea una; lista; inserta por SQL; lista (cacheada); crea otra; lista. | Tras SQL, la lista sigue con una categoría; el log contiene `acierto para categories.`; tras crear, 3 categorías. | R36NF, R03F | Transición de estados | 1/1 | **Observación.** Igual que IT-Cache-01: depende del texto del log. |
| IT-Cache-07 | `CacheTests.cs:155` `Product_list_is_not_cached` | Que el listado paginado no use caché (diseño D5). | Lista vacía; crea producto; lista. | `TotalCount == 1` y el producto aparece. | R36NF (alcance), R07F | Prueba de regresión de diseño | 1/1 | **Sólida.** |

#### 4.2.2 Categorías (R02F, R03F, R40F)

| ID | Archivo y método | Qué mide | Entrada y acción | Oráculo (assert) | Trazado | Técnica | Resultado | Calidad y hallazgos |
|---|---|---|---|---|---|---|---|---|
| IT-Cat-01 | `Catalog/CategoryApiTests.cs:15` `Both_routes_create_the_category_and_reject_a_repeated_name` (2 filas: `/api/categories`, `/api/Category`) | Alta de categoría por la ruta descriptiva y por la del enunciado; el nombre repetido da 409. | Dos `POST` con el mismo cuerpo. | 201 con nombre, descripción e imagen; el segundo: 409 con `application/problem+json`. | R02F, R40F, R38NF | Caso de uso, equivalencia de rutas | 2/2 | **Sólida.** |
| IT-Cat-02 | `CategoryApiTests.cs:38` `List_is_public_and_returns_the_created_categories` | El listado es público y devuelve las categorías creadas. | Crea dos categorías con token; lista sin token. | Nombres `["CLOUD","SERVIDORES"]`; cada imagen es `/img/{nombre}.webp`. | R03F, S-01 | Caso de uso | 1/1 | **Sólida.** |
| IT-Cat-03 | `CategoryApiTests.cs:54` `Creating_without_token_answers_401` (2 filas) | Que crear categoría sin token dé 401 y no cree nada. | `POST` sin token en las dos rutas. | 401 `problem+json`; la lista sigue vacía. | R05NF | Error/ataque (acceso no autorizado) | 2/2 | **Sólida.** |

#### 4.2.3 Salud (R42F, R32NF)

| ID | Archivo y método | Qué mide | Entrada y acción | Oráculo (assert) | Trazado | Técnica | Resultado | Calidad y hallazgos |
|---|---|---|---|---|---|---|---|---|
| IT-Health-01 | `Catalog/HealthTests.cs:15` `Health_answers_200_and_503_after_the_database_disappears` | Que `/api/health` pase de 200 a 503 cuando la base desaparece, sin revelar la contraseña. | `GET` (200); `DROP DATABASE ... WITH (FORCE)`; `GET`. | 200; después 503 `problem+json` y sin la cadena `Password` en el cuerpo. | R42F, R32NF | Prueba de error (caída de dependencia) | 1/1 | **Débil (parcial).** Solo comprueba la mitad del criterio. El criterio dice que al restablecer la base la API vuelve a responder 200 sin reiniciarse. La prueba no lo verifica, así que pasaría aunque la API nunca se recuperara. |
| IT-Health-02 | `HealthTests.cs:29` `An_unreachable_server_is_reported_without_throwing` | Que un servidor inaccesible se informe como `false` sin excepción. | `DatabaseStatus.IsReachableAsync` contra el puerto 1. | `Assert.False`. | R32NF | Prueba de error | 1/1 | **Sólida.** |

#### 4.2.4 Entradas no válidas (R31NF, R38NF)

| ID | Archivo y método | Qué mide | Entrada y acción | Oráculo (assert) | Trazado | Técnica | Resultado | Calidad y hallazgos |
|---|---|---|---|---|---|---|---|---|
| IT-Inv-01 | `Catalog/InvalidInputTests.cs:34` `Malformed_or_out_of_range_bodies_answer_400` (2 filas: `POST /api/products`, `PUT /api/products/1`) | Que 17 cuerpos mal formados o fuera de rango den 400 y nunca 500. | Cuerpos: vacío, `null`, JSON incompleto, arreglo, texto, tipos erróneos, `categoryId` fuera de rango, `1e400`, `100000000`, `\u0000`, surrogate alto suelto, nombre de 10.000 caracteres. | Cada respuesta: 400 y `problem+json`. | R31NF, R04F, R12F | **Error/ataque** (entradas malformadas), **valores límite** | 2/2 | **Sólida.** Cubre la regla de R31NF con una batería amplia. No usa generación aleatoria. |
| IT-Inv-02 | `InvalidInputTests.cs:57` `Invalid_category_answers_400` (5 filas) | Que la categoría con datos inválidos dé 400. | Nombre con `\0`, descripción con `\0`, imagen `ftp://`, nombre `null`, JSON incompleto. | 400 `problem+json`. | R02F, R31NF | Error/ataque | 5/5 | **Sólida.** Observación: no cubre el nombre vacío por API (sí lo cubre UT-Cat-08). |
| IT-Inv-03 | `InvalidInputTests.cs:81` `Invalid_list_parameters_answer_400` (16 filas) | Que los parámetros de listado no válidos den 400. | `page=0`, `-1`, `abc`; `pageSize` 0, -1, abc, 101; precios -1 y abc; mínimo > máximo; búsqueda de 41 caracteres; `\0`; orden `id`; inyección en orden; dirección `up`. | 400 `problem+json`. | R07F, R09F, R10F, R36F, R31NF | Valores límite, error/ataque | 16/16 | **Sólida.** Verifica el código y el tipo de error, no el texto del detalle. |
| IT-Inv-04 | `InvalidInputTests.cs:89` `Invalid_utf8_and_unsupported_content_types_are_client_errors` | Que UTF-8 inválido dé 400 y tipos de contenido no soportados dén 415. | UTF-8 roto; `text/plain`; `charset=nada`. | 400, 415 y 415 con `problem+json`. | R31NF | Error/ataque (codificación y tipo) | 1/1 | **Sólida.** |
| IT-Inv-05 | `InvalidInputTests.cs:108` `Strange_identifiers_are_client_errors` (4 filas) | Identificadores extraños en `GET` y `DELETE`. | `-1`, `0`, `abc`, `99999999999`. | `-1` y `0` dan 404; `abc` y `99999999999` dan 400. | R11F, R13F, R31NF | Valores límite | 4/4 | **Sólida.** El 404 para `0` y `-1` es el comportamiento documentado de la prueba. |
| IT-Inv-06 | `InvalidInputTests.cs:117` `Login_with_a_null_character_answers_400` | Que un usuario con `\0` dé 400. | `POST /api/auth/login`. | 400 `problem+json`. | R31NF, R01F | Error/ataque | 1/1 | **Sólida.** |

#### 4.2.5 Documentación OpenAPI (R41F, R40F)

| ID | Archivo y método | Qué mide | Entrada y acción | Oráculo (assert) | Trazado | Técnica | Resultado | Calidad y hallazgos |
|---|---|---|---|---|---|---|---|---|
| IT-Doc-01 | `Catalog/OpenApiTests.cs:23` `Document_lists_each_route_with_its_responses_and_token` (10 filas) | Que cada ruta documente sus códigos de respuesta exactos y si exige token. | Lee `/api/openapi/v1.json`. | Conjunto exacto de códigos (`"201,400,401,409"`, etc.) y presencia de `security` según el caso. | R41F, R05NF | Estructura (contrato) | 10/10 | **Sólida como contrato.** Verifica el documento, no que la API devuelva esos códigos; esto lo cubren IT-Cat-03 e IT-Prod-03. |
| IT-Doc-02 | `OpenApiTests.cs:46` `Product_list_documents_the_contract_parameters_and_response` | Que `GET /products` documente sus 8 parámetros, valores por defecto, tipos y la forma de la respuesta. | Lee el documento. | Nombres exactos; `page` default 1; `pageSize` default 20; `sortDirection` default `asc`; tipos `integer`/`number`/`string`; propiedades `items`, `page`, `pageSize`, `totalCount`, `totalPages`. | R41F, R07F, R36F | Estructura | 1/1 | **Sólida.** |
| IT-Doc-03 | `OpenApiTests.cs:98` `Swagger_ui_is_public` (2 filas) | Que la interfaz de Swagger sea pública en Production. | `GET` de `index.html` e `index.js`. | 200. | R41F | Caso de uso | 2/2 | **Débil leve.** Solo comprueba el código 200, no que la página cargue la documentación. |
| IT-Doc-04 | `OpenApiTests.cs:109` `Document_keeps_the_api_prefix_so_swagger_can_call_the_routes` | Que el servidor del documento termine en `/api`. | Lee `servers[0].url`. | `EndsWith("/api")`. | R41F, R40F | Estructura | 1/1 | **Sólida.** |
| IT-Prot-06 | `Security/ProtectionTests.cs:68` `Api_documentation_is_public` | Que la documentación no exija token. | `GET /api/openapi/v1.json` sin token. | 200. | R41F, S-01 | Caso de uso | 1/1 | **Sólida** (la comprobación del contenido está en IT-Doc-01). |

#### 4.2.6 Producto: ciclo de vida y reglas de referencia (R04F, R11F, R12F, R13F)

| ID | Archivo y método | Qué mide | Entrada y acción | Oráculo (assert) | Trazado | Técnica | Resultado | Calidad y hallazgos |
|---|---|---|---|---|---|---|---|---|
| IT-Prod-01 | `Catalog/ProductApiTests.cs:13` `A_product_is_created_read_updated_and_deleted` | Ciclo completo de un producto: alta, lectura con imagen de categoría, actualización, borrado. | `POST`, `GET` con `Location`, `PUT`, `GET`, `DELETE`, `GET`, `DELETE`. | 201 y `Location` terminado en `/api/products/{id}`; valores por defecto; `CategoryName == "SERVIDORES"`; `CategoryPicture == "/img/SERVIDORES.webp"`; tras `PUT`, nombre, categoría, `QuantityPerUnit`, precio, existencias y `Discontinued`; 204 y luego 404 en dos casos. | R04F, R11F, R12F, R13F | **Prueba basada en casos de uso** | 1/1 | **Sólida.** |
| IT-Prod-02 | `ProductApiTests.cs:61` `Unknown_product_or_category_is_reported` | Que un producto inexistente dé 404, una categoría inexistente dé 400 con el nombre del campo, y que una actualización fallida no cambie el producto. | `PUT /api/products/999`; `POST` con categoría 999; `PUT` del producto existente con categoría 999. | 404; 400 con `CategoryId` en el cuerpo; 400; nombre original `"VM"`. | R04F, R12F, R03I | Error/ataque, transición de estados | 1/1 | **Sólida.** |
| IT-Prod-03 | `ProductApiTests.cs:80` `Writing_without_token_answers_401_and_changes_nothing` | Que `POST`, `PUT` y `DELETE` de producto sin token den 401 y no modifiquen nada. | Producto existente; tres peticiones anónimas. | 401 en cada una; nombre sigue `"VM"`. | R05NF | Error/ataque (acceso no autorizado) | 1/1 | **Sólida.** Comprueba los tres verbos y que no hay efecto. |

#### 4.2.7 Listado de productos (R07F–R10F, R36F, R06NF)

| ID | Archivo y método | Qué mide | Entrada y acción | Oráculo (assert) | Trazado | Técnica | Resultado | Calidad y hallazgos |
|---|---|---|---|---|---|---|---|---|
| IT-List-01 | `Catalog/ProductListApiTests.cs:17` `Second_page_returns_records_21_to_40_and_the_totals` | Criterio literal de R07F: página 2 de tamaño 20 devuelve 21 a 40 y el total. | 45 productos; `?page=2&pageSize=20`. | `(2, 20, 45, 3)` y los ids de las posiciones 21 a 40 en orden. | R07F | Valores límite, caso de uso | 1/1 | **Sólida.** Compara ids exactos, no solo el número de elementos. |
| IT-List-02 | `ProductListApiTests.cs:30` `Defaults_are_page_one_and_size_twenty` | Valores por defecto de R07F. | 45 productos; sin parámetros. | `(1, 20, 45, 3)` y los 20 primeros ids. | R07F | Valores límite | 1/1 | **Sólida.** |
| IT-List-03 | `ProductListApiTests.cs:43` `Page_beyond_the_end_is_empty_and_keeps_the_total` | Página más allá del final: vacía con total. | 45 productos; `?page=10`. | `(10, 20, 45, 3)` y lista vacía. | R07F | Valores límite | 1/1 | **Sólida.** |
| IT-List-04 | `ProductListApiTests.cs:70` `Invalid_parameters_answer_400` (14 filas) | Parámetros inválidos dan 400 con `problem+json`. | Mismos valores que IT-Inv-03, sin la búsqueda de 41 caracteres ni el `\0`. | 400. | R07F, R09F, R36F, R31NF | Valores límite, error/ataque | 14/14 | **Sólida.** Solapa con IT-Inv-03; se mantiene por el contrato del listado. |
| IT-List-05 | `ProductListApiTests.cs:78` `Configured_maximum_page_size_is_enforced` | Tamaño máximo configurable: 51 da 400 y 50 da 200 con `MaxPageSize = 50`. | `ApiFactory` con `MaxPageSize = 50`. | 400 con `pageSize=51`; 200 con `pageSize=50`. | R07F, R35NF | **Valores límite** | 1/1 | **Sólida.** |
| IT-List-06 | `ProductListApiTests.cs:88` `Category_filter_matches_the_rows_in_the_database` | Filtro por categoría: solo productos de esa categoría y total igual al conteo SQL. | 10 productos en SERVIDORES y 5 en CLOUD; `?categoryId=...&pageSize=100`. | `TotalCount == 10`; `TotalPages == 1`; todos con esa categoría y nombre; `count(*)` por SQL igual a 10. | R08F | Caso de uso, tabla de decisión | 1/1 | **Sólida.** Contrasta la API con la base directamente. |
| IT-List-07 | `ProductListApiTests.cs:109` `Unknown_category_returns_an_empty_page` | Categoría inexistente: página vacía, no error. | `?categoryId=999999`. | `TotalCount == 0`; lista vacía. | R08F | Valores límite | 1/1 | **Sólida.** |
| IT-List-08 | `ProductListApiTests.cs:124` `Price_range_is_inclusive_and_each_end_works_alone` (3 filas) | Rango de precio inclusivo; cada extremo funciona solo; los productos sin precio se excluyen. | 6 productos (99, 100, 250, 500, 501, nulo); tres combinaciones. | Precios devueltos exactos: `100,250,500`; `100,250,500,501`; `99,100,250,500`. | R09F | **Valores límite** (extremos inclusivos), tabla de decisión | 3/3 | **Sólida.** |
| IT-List-09 | `ProductListApiTests.cs:146` `Search_is_partial_and_case_insensitive` (3 filas: `serv`, `SERV`, `SeRv`) | Búsqueda parcial sin distinguir mayúsculas. | 3 productos; búsqueda en tres grafías. | `TotalCount == 2`; nombres `["Servidor Rack 2U","SERVICIO cloud"]`. | R10F | Partición de equivalencia | 3/3 | **Sólida.** |
| IT-List-10 | `ProductListApiTests.cs:163` `Wildcards_of_the_search_are_literal` (2 filas: `0%`, `_`) | Que `%` y `_` se traten como texto y no como comodines de `LIKE`. | Tres productos, uno con `100%`, uno con `1000`, uno con `_`. | Solo `Disco 100%` con `0%`; solo `Disco_especial` con `_`. | R10F, R06NF | **Error/ataque** (comodines de SQL) | 2/2 | **Sólida.** Sin escape, `0%` devolvería también `Disco 1000` y `_` devolvería todos. |
| IT-List-11 | `ProductListApiTests.cs:183` `Special_characters_never_answer_500` (6 filas) | Caracteres especiales (`'`, `"`, `\`, acentos, símbolos, `' OR 1=1 --`) dan 200 y 0 resultados. | Un producto `Servidor`; búsqueda con cada cadena. | 200 y `TotalCount == 0`. | R10F, R31NF, R06NF | Error/ataque | 6/6 | **Sólida.** Si la búsqueda ignorara el texto, devolvería el producto. |
| IT-List-12 | `ProductListApiTests.cs:199` `Walking_every_page_returns_each_product_exactly_once` (4 filas: precio/nombre × asc/desc) | Recorrer todas las páginas devuelve cada producto exactamente una vez y en el orden pedido, con desempate por id. | 12 productos con nombres y precios repetidos y un precio nulo; páginas de 5. | `TotalCount == 12`, `TotalPages == 3`; ids sin duplicados ni faltantes; el orden coincide con el orden calculado en la prueba (con `StringComparer.Ordinal` para nombres); precios nulos al final (asc) o al inicio (desc). | R36F, R39NF (parcial) | **Propiedades** (cada elemento una vez, orden monótono) | 4/4 | **Observación.** Sólida para la propiedad, pero el orden por nombre se compara con orden ordinal (línea 230), mientras la base aplica su propia collation (`ProductRepository.cs:45-47`). Los nombres de la prueba (`Alfa`…`Zeta`, línea 201) no tienen mayúsculas mezcladas ni acentos, así que la prueba no detectaría una diferencia de collation. Las posiciones nulas siguen la convención de PostgreSQL. |
| IT-List-13 | `ProductListApiTests.cs:243` `Search_injection_is_literal_text_and_changes_nothing` | R06NF literal: `' OR 1=1 --` devuelve 0 resultados y no altera la tabla. | Dos productos; búsqueda inyectada; conteo antes y después. | `TotalCount == 0`, lista vacía, conteo sin cambios. | R06NF, R10F | **Error/ataque** (inyección SQL) | 1/1 | **Sólida.** Si el texto se concatenara, la condición `OR 1=1` devolvería los 2 productos. |
| IT-List-14 | `ProductListApiTests.cs:257` `Sort_injection_answers_400_and_keeps_the_table` | Inyección en el parámetro de orden: 400 y la tabla intacta. | Tres productos; `sortBy=ProductName; DROP TABLE "Products"`. | 400 `problem+json`; `count(*) == 3`. | R06NF, R36F | Error/ataque | 1/1 | **Sólida.** |
| IT-List-15 | `ProductListApiTests.cs:270` `List_without_token_answers_200` | Que el listado sea público. | `GET /api/products` sin token. | 200. | R07F, S-01 | Caso de uso | 1/1 | **Débil leve.** Solo comprueba el código 200, no el contenido. Aceptable como prueba de acceso público. |

#### 4.2.8 Configuración (R35NF, R08NF)

| ID | Archivo y método | Qué mide | Entrada y acción | Oráculo (assert) | Trazado | Técnica | Resultado | Calidad y hallazgos |
|---|---|---|---|---|---|---|---|---|
| IT-Cfg-01 | `Configuration/OptionsBindingTests.cs:23` `Defaults_come_from_appsettings` | Que los valores por defecto se leen de `appsettings`. | Host sin sembrado de administrador; lectura de `IOptions`. | `DefaultPageSize == 20`, `MaxPageSize == 100`, `BatchSize == 5000`, `ExpirationMinutes == 60`, `DurationSeconds == 30`. | R35NF, S-09 | Estructura de configuración | 1/1 | **Sólida.** |
| IT-Cfg-02 | `OptionsBindingTests.cs:39` `Max_page_size_changes_through_an_environment_variable` | Que `Pagination__MaxPageSize=50` cambie el valor sin recompilar. | Variable de entorno; lectura. | `MaxPageSize == 50`. | R35NF | Caso de uso (configuración) | 1/1 | **Sólida.** |
| IT-Cfg-03 | `OptionsBindingTests.cs:52` `Invalid_value_prevents_startup_naming_the_parameter` | Que `BulkLoad__BatchSize=0` impida el arranque y el mensaje nombre el parámetro. | Variable de entorno inválida; `factory.Services`. | `ThrowsAny<Exception>`; el mensaje contiene `BulkLoad:BatchSize`. | R35NF | Error (configuración inválida) | 1/1 | **Observación.** El nombre del parámetro en el mensaje es un buen oráculo. `ThrowsAny` acepta cualquier excepción, aunque el mensaje la acota. |
| IT-Cfg-04 | `OptionsBindingTests.cs:70` `Missing_connection_string_prevents_startup_naming_the_variable` | Que sin cadena de conexión en Production el arranque falle nombrando la variable. | Entorno Production sin `ConnectionStrings__Catalog`. | Mensaje contiene `ConnectionStrings__Catalog`. | R08NF, R15NF | Error | 1/1 | **Observación.** Igual que IT-Cfg-03. |
| IT-Cfg-05 | `OptionsBindingTests.cs:83` `Missing_signing_key_prevents_startup_naming_the_parameter` | Que sin clave de firma en Production el arranque falle nombrando `Jwt:SigningKey`. | Entorno Production sin `Jwt__SigningKey`. | Mensaje contiene `Jwt:SigningKey`. | R08NF | Error | 1/1 | **Observación.** Igual que IT-Cfg-03. |

#### 4.2.9 Esquema de base de datos (R01I, R02I, R03I, R06I, R11I, R17I, R10F, R39NF, S-16, S-19)

| ID | Archivo y método | Qué mide | Entrada y acción | Oráculo (assert) | Trazado | Técnica | Resultado | Calidad y hallazgos |
|---|---|---|---|---|---|---|---|---|
| IT-Schema-01 | `Schema/MigrationSmokeTests.cs:10` `Initial_migration_is_applied_to_an_empty_database` | Que la migración inicial aparece en el historial. | Lee `__EFMigrationsHistory`. | Contiene un id que termina en `_InitialCreate`. | R15NF | Estructura | 1/1 | **Débil (redundante).** `PostgresFixture` aplica todas las migraciones en `InitializeAsync` (`PostgresFixture.cs:43`); si alguna falla, todas las pruebas fallan antes. Esta aserción no añade detección y no comprueba las migraciones posteriores. |
| IT-Schema-02 | `Schema/SchemaColumnsTests.cs:89` `Table_has_exactly_the_model_columns` (4 filas: Products, Categories, Suppliers, Users) | Que cada tabla tenga exactamente las columnas del modelo. | Lee `information_schema.columns`. | Conjunto de nombres igual al esperado. | R01I, R02I, R06I, R11I, S-19 | **Estructura** (esquema) | 4/4 | **Sólida.** Detecta columnas sobrantes y faltantes. |
| IT-Schema-03 | `SchemaColumnsTests.cs:100` `Column_matches_the_model` (29 filas) | Tipo, longitud, nulabilidad, precisión, identidad y valor por defecto de cada columna. | Mismo origen. | Igualdad de cada atributo con la tabla de `Expected`. | R01I, R02I, R06I, R11I, S-19 | **Estructura** | 29/29 | **Sólida.** Compara seis atributos; un cambio de tipo o un default perdido lo detecta. |
| IT-Schema-04 | `SchemaConstraintsTests.cs` (16 casos en 12 métodos, líneas 21, 25, 36, 43, 59, 82, 105, 125, 141, 146, 165, 178) | Restricciones del esquema: nombre obligatorio y de 40 caracteres, valores ≥ 0 (`CHECK`), valores por defecto, nulos explícitos, `EF Core` aplicando defaults, categoría única, llaves foráneas, proveedor sin nombre. | Inserciones dentro de transacciones revertidas (`InTransactionAsync`) o con EF Core. | SQLSTATE exacto: `23502` (NOT NULL), `22001` (longitud), `23514` (CHECK), `23505` (único), `23503` (FK). Valores por defecto leídos del `RETURNING` o de la entidad tras `SaveChanges`. | R01I, R02I, R03I, R11I, R17I, S-19 | **Estructura**, **valores límite** (40/41, 0/-0,01), **error/ataque** (FK inexistente) | 16/16 | **Sólida.** El código SQLSTATE hace que la prueba falle si la restricción está ausente por otro motivo. `IT-Schema-04` (EF Core, línea 105) sí valida el default de la base: `Product.cs` no inicializa los campos numéricos, así que EF deja que la base los genere. |
| IT-Schema-05 | `SchemaIndexesTests.cs` (4 casos: líneas 27, 58, 68, 96) | Índices del modelo (S-16), extensión `pg_trgm`, índice GIN de trigramas y uso del índice en búsquedas parciales. | Consulta catálogos (`pg_index`, `pg_am`, `pg_opclass`); `EXPLAIN` tras insertar 50.005 productos y `ANALYZE`. | Conjunto exacto de índices B-tree (8 entradas); `pg_trgm` instalada; índice `IX_Products_ProductName_Trgm` GIN con `gin_trgm_ops`; el plan incluye el índice. | R10F, R39NF (parcial), S-16, AD-03 | Estructura, prueba de rendimiento acotada | 4/4 | **Observación.** La prueba del plan depende del planificador y de las estadísticas tras `ANALYZE`. Es correcta, pero puede ser frágil en volúmenes distintos. No mide tiempo de respuesta (eso es R02NF). |

#### 4.2.10 Autenticación (R01F, R05NF, R06I, R09NF)

| ID | Archivo y método | Qué mide | Entrada y acción | Oráculo (assert) | Trazado | Técnica | Resultado | Calidad y hallazgos |
|---|---|---|---|---|---|---|---|---|
| IT-Sec-01 | `Security/LoginTests.cs:17` `Valid_credentials_return_a_token_that_the_api_accepts` | Que el token emitido sea aceptado por la API y que expire en 59 a 60 minutos. | Login; `POST /api/probe` con el token. | `minutes` entre 59 y 60 (`InRange`); `TokenType == "Bearer"`; 200; `Writes == 1`. | R01F, R05NF | Caso de uso | 1/1 | **Observación.** Sólida, pero `DateTimeOffset.UtcNow` (línea 23) hace la comprobación dependiente del reloj; el margen de 1 minuto la hace tolerante. |
| IT-Sec-02 | `LoginTests.cs:35` `Wrong_password_and_unknown_user_get_the_same_401_without_token` | Que una contraseña incorrecta y un usuario inexistente den la misma respuesta 401 sin token. | Dos peticiones de login con credenciales incorrectas. | 401 `problem+json` en ambos; sin `accessToken`; `title` igual en ambas. | R01F, R09NF | Dobles no aplicables; prueba de error (enumeración) | 1/1 | **Débil (parcial).** Compara solo el campo `title` (línea 53). Si `detail` o cualquier otro campo permitiera distinguir usuario inexistente de contraseña incorrecta, la prueba pasaría. |
| IT-Sec-03 | `LoginTests.cs:63` `Invalid_request_gets_400_problem_details` (5 filas) | Que solicitudes sin usuario, sin contraseña, con usuario vacío, con usuario de 57 caracteres o no JSON den 400. | `POST` con cada cuerpo. | 400 y `problem+json`. | R01F, R31NF | Valores límite, error/ataque | 5/5 | **Sólida.** |
| IT-Sec-04 | `LoginTests.cs:74` `Decoy_hash_is_shared_by_all_requests` | Que el hash señuelo sea un singleton (se calcula una vez). | Dos ámbitos de DI; compara instancias. | `Assert.Same`. | R09NF (diseño) | Regresión | 1/1 | **Sólida.** |
| IT-Sec-05 | `LoginTests.cs:85` `Admin_is_seeded_once_and_only_its_hash_is_stored` | Que el administrador se siembre una sola vez y que la tabla guarde solo el hash. | Primera API siembra el admin; segunda API con otra contraseña; consulta la tabla; login con la contraseña original. | Un único usuario `admin`; **`DoesNotContain(Factory.Password, user.PasswordHash)`** (línea 99); login 200. | R06I, R09NF | Estructura, caso de uso | 1/1 | **Falsa-segura para R09NF.** La comprobación de línea 99 solo descarta la contraseña en claro como subcadena. Una codificación reversible (por ejemplo Base64) pasaría. La prueba no verifica que el valor sea un hash con sal ni que el algoritmo sea PBKDF2 (`IdentityPasswordHasher`, sin prueba propia). |
| IT-Prot-01 | `Security/ProtectionTests.cs:15` `Without_token_a_new_endpoint_answers_401_and_does_not_run` | Que un endpoint nuevo nazca protegido (R05NF). | `POST /api/probe` sin token. | 401 `problem+json`; `Writes == 0`. | R05NF | Error/ataque (acceso no autorizado) | 1/1 | **Sólida.** Verifica que el efecto no ocurrió. |
| IT-Prot-02 | `ProtectionTests.cs:25` `Tampered_token_is_rejected` | Que un token con el payload modificado (`admin` → `otro`) se rechace. | Decodifica, cambia el payload y reenvía con la firma original. | 401 `problem+json`; `Writes == 0`. | R05NF | Error/ataque (manipulación) | 1/1 | **Sólida.** Si el reemplazo no ocurriera, el token seguiría válido y la prueba fallaría. |
| IT-Prot-03 | `ProtectionTests.cs:37` `Token_signed_with_another_key_is_rejected` | Token firmado con otra clave. | `Forge` con clave aleatoria. | 401; `Writes == 0`. | R05NF | Error/ataque | 1/1 | **Sólida.** |
| IT-Prot-04 | `ProtectionTests.cs:47` `Expired_token_is_rejected` | Token vencido hace 5 segundos. | `Forge` con la clave real y `Expires` en el pasado. | 401; `Writes == 0`. | R05NF | Error/ataque, límite temporal | 1/1 | **Sólida.** Usa el reloj del emisor, sin espera real. |
| IT-Prot-05 | `ProtectionTests.cs:57` `Forged_token_helper_is_accepted_when_current` | Control positivo: el mismo generador con la clave correcta y fecha vigente es aceptado. | `Forge` con clave y fecha válidas. | 200. | R05NF (control) | Control de la prueba | 1/1 | **Sólida.** Demuestra que los rechazos anteriores se deben a la firma o la fecha, no a un defecto del generador. |
| IT-Prot-07 | `ProtectionTests.cs:80` `Preflight_is_authorized_only_for_the_spa_origin` (2 filas) | CORS: el preflight se autoriza solo para el origen de la SPA. | `OPTIONS` con `Origin` permitido y no permitido. | 204; `Access-Control-Allow-Origin` presente solo para el origen permitido, con el valor exacto. | R37NF | **Tabla de decisión** (origen × permitido) | 2/2 | **Sólida.** |
| IT-Prot-08 | `ProtectionTests.cs:101` `Internal_error_answers_problem_details_without_the_exception_message` (2 filas: Development, Production) | Que un error interno devuelva Problem Details sin el mensaje de excepción (que contiene una contraseña ficticia). | `GET /api/probe/fail` lanza una excepción con `Password=...`. | 500 `problem+json`; el cuerpo no contiene `Password`. | R30NF, R38NF | Error/ataque (fuga de información) | 2/2 | **Sólida.** Cubre ambos entornos. |
| IT-Prot-09 | `ProtectionTests.cs:116` `Logs_contain_no_password_token_or_connection_string` | Que los registros no contengan contraseñas, tokens, claves ni la cadena de conexión. | Login fallido, login correcto, petición con token malo; busca siete secretos en los registros capturados. | Ninguno de los siete aparece; los registros no están vacíos. | R30NF | Error/ataque (fuga de información) | 1/1 | **Sólida** para las rutas ejercitadas. No cubre registros de excepciones no provocadas por la prueba. |

**Subtotal integración:** 7 + 5 + 2 + 29 + 14 + 3 + 41 + 5 + 1 + 33 + 16 + 4 + 9 + 11 = **180**.

---

## 5. Técnicas de diseño aplicadas (ISO/IEC/IEEE 29119-4)

| Técnica | Dónde se usa | Ejemplo | Justificación |
|---|---|---|---|
| **Partición de equivalencia** | `ProductListQueryTests` (búsqueda, orden), `RequestValidationTests` (formatos de imagen), `IT-List-09` | `Picture_accepts_relative_paths_and_web_urls` y `Picture_rejects_other_formats` (`RequestValidationTests.cs:18, 33`) | Clases válidas e inválidas de URL, cada una con un representante. |
| **Análisis de valores límite** | `ProductListQueryTests`, `RequestValidationTests`, `OptionsValidatorTests`, `IT-List-08`, `IT-Inv-03` | Búsqueda de 40 y 41 caracteres; precio `99999999.99` y `100000000`; página 0 y 1; `MaxPageSize` 50 y 51 | Los fallos en límites son frecuentes y están explícitos en el SRS. |
| **Tabla de decisión** | `ProductListQueryTests` (mínimo y máximo), `IT-Prot-07` (origen y permiso), `ProductServiceTests` (estados de actualización) | `Update_saves_nothing_when_product_or_category_is_missing` (`ProductServiceTests.cs:170`) | Combinaciones de condiciones con resultados distintos. |
| **Transición de estados** | Caché (`IT-Cache-01` a `IT-Cache-07`), `CategoryServiceTests.List_serves_the_cached_categories` | Miss → hit → invalidación; miss → expiración → refresco | El estado de la caché determina el comportamiento. |
| **Prueba basada en casos de uso** | `IT-Prod-01`, `IT-Cat-02`, `IT-List-06`, `IT-Sec-01` | Ciclo completo de un producto | Refleja el flujo real del usuario. |
| **Prueba de error y ataque** | `IT-Inv-01` a `IT-Inv-06`, `IT-List-10` a `IT-List-14`, `IT-Prot-02` a `IT-Prot-04`, `UT-Cat-05` (`ProductName; DROP TABLE`) | Inyección SQL en búsqueda y orden; comodines `%` y `_`; token manipulado; UTF-8 inválido | Requisitos R06NF, R31NF y R05NF exigen resistencia a entradas hostiles. |
| **Prueba de propiedades** | `IT-List-12` | Recorrer todas las páginas: cada producto una vez y en orden | Verifica una propiedad invariante que no depende de un valor concreto. |
| **Prueba de estructura** (esquema, arquitectura, contrato) | `LayerDependencyTests`, `SchemaColumnsTests`, `SchemaConstraintsTests`, `SchemaIndexesTests`, `OpenApiTests` | `Table_has_exactly_the_model_columns` (`SchemaColumnsTests.cs:89`) | Es la forma correcta de verificar R13NF, R01I a R03I y R41F. |
| **Prueba de regresión** | `AuthServiceTests.Decoy_hash_is_computed_once...`, `LoginTests.Decoy_hash_is_shared...`, `IT-Prod-02` | Un hash señuelo recalculado por petición reintroduciría una diferencia de tiempo | Evita reintroducir un defecto ya corregido. |
| **Dobles de prueba** (complemento) | Unitarias: `Mock<IProductRepository>`, `Mock<ICatalogCache>`, `Mock<IPasswordHasher>` | Dobles estrictos en `CategoryServiceTests` | R12NF y R20NF exigen aislar dependencias externas. |

**Técnicas no aplicadas.** No hay pruebas combinatorias (pairwise), ni de mutación, ni de carga. Las dos últimas son relevantes para R02NF y R39NF (sección 6).

---

## 6. Matriz de trazabilidad (bloques 01 a 05)

**Leyenda.** *Cubierto*: el criterio de aceptación tiene al menos una prueba que lo verifica. *Parcial*: hay prueba, pero no del criterio completo. *Sin prueba*: ninguna prueba automatizada verifica el criterio. *Solo CI*: lo verifica el pipeline, que no se ejecutó en esta auditoría.

### 6.1 Bloque 01: base de datos y arquitectura

| Requisito | Pruebas que lo cubren | Estado | Criterio sin prueba o observación |
|---|---|---|---|
| R13NF (arquitectura limpia) | UT-Arq-01, UT-Arq-02, UT-Arq-03, UT-Arq-04 | Cubierto | Ninguno de los del criterio. |
| R18NF (tecnologías obligatorias) | — | **Sin prueba** | No hay prueba que compruebe `TargetFramework` ≥ net7.0, PostgreSQL como base ni la SPA en React. |
| R33NF (ejecución local) | — | **Sin prueba** | Verificación manual (Docker sin red) pendiente del bloque 09. |
| R35NF (parámetros configurables) | UT-Opt-01, UT-Opt-02, IT-Cfg-01 a IT-Cfg-05, IT-List-05 | Cubierto | Ninguno de los del criterio. |
| R01I (datos del producto) | IT-Schema-02, IT-Schema-03, IT-Schema-04 | Cubierto | Ninguno. |
| R02I (datos de la categoría) | IT-Schema-02, IT-Schema-03, IT-Schema-04 (categoría duplicada) | Cubierto | Ninguno. |
| R03I (producto y categoría) | IT-Schema-04 (FK inexistente), IT-Prod-02 | Cubierto | Ninguno. |
| R11I (datos del proveedor) | IT-Schema-02, IT-Schema-03, IT-Schema-04 (proveedor sin nombre) | Cubierto | Ninguno. |
| R17I (producto y proveedor) | IT-Schema-04 (FK `SupplierId`, proveedor vacío) | Cubierto | Ninguno. |

### 6.2 Bloque 02: integración continua

| Requisito | Pruebas que lo cubren | Estado | Criterio sin prueba o observación |
|---|---|---|---|
| R17NF (integración continua) | `.github/workflows/ci.yml` | **Solo CI** | El criterio pide ejecución en verde en Actions; no se verificó. |
| R11NF (estilo de código del back) | `ci.yml` ejecuta `dotnet format --verify-no-changes` | **Solo CI** | No se ejecutó en esta auditoría. |
| R10NF (dependencias vulnerables) | `ci.yml` ejecuta `dotnet list --vulnerable` y `.github/scripts/check_vulnerable.py` | **Solo CI** | No se ejecutó; el script depende de Python, que debe estar en el runner. |

### 6.3 Bloque 03: seguridad

| Requisito | Pruebas que lo cubren | Estado | Criterio sin prueba o observación |
|---|---|---|---|
| R01F (autenticar al administrador) | UT-Auth-03, UT-Auth-04, IT-Sec-01, IT-Sec-02, IT-Sec-03 | Cubierto (IT-Sec-02 es débil parcial) | Ninguno de los del criterio. |
| R06I (usuario administrador) | IT-Schema-02, IT-Schema-03 (`Users`), IT-Schema-05 (índice `UserName` único), UT-Auth-01, UT-Auth-02, IT-Sec-05 | Cubierto | Ninguno. |
| R05NF (protección de operaciones críticas) | IT-Prot-01 a IT-Prot-05, IT-Cat-03, IT-Prod-03, IT-Doc-01 | Cubierto | Ninguno de los del criterio para las operaciones existentes. |
| R08NF (secretos fuera del repositorio) | IT-Cfg-04, IT-Cfg-05 (arranque sin secretos), `TestSecrets` | **Parcial** | **El criterio pide un análisis de secretos sobre el repositorio.** No hay prueba que lo haga. En esta auditoría se buscaron los patrones `Password`, `SigningKey` y `Host=` en `appsettings*.json` y en el código de `src/` sin hallazgos. |
| R09NF (contraseñas con hash) | UT-Auth-01, IT-Sec-05 (falsa-segura) | **Parcial** | **Sin prueba** de sal, del algoritmo PBKDF2 ni de que `IdentityPasswordHasher` (`backend/src/Catalog.Api/Authentication/IdentityPasswordHasher.cs`) se use. |
| R30NF (registros sin datos sensibles) | IT-Prot-08, IT-Prot-09 | Cubierto para las rutas ejercitadas | Los eventos de auditoría (R28NF) aún no existen. |
| R37NF (CORS restringido) | IT-Prot-07 (2 filas), UT-Opt-02 | Cubierto | Ninguno. |

### 6.4 Bloque 04: catálogo

| Requisito | Pruebas que lo cubren | Estado | Criterio sin prueba o observación |
|---|---|---|---|
| R02F (crear categorías) | IT-Cat-01, IT-Inv-02, UT-Cat-01, UT-Cat-02, UT-Cat-08 | Cubierto | El 400 por nombre vacío por API no tiene prueba de integración (sí de unidad). |
| R03F (listar categorías) | IT-Cat-02, IT-Cache-06 | Cubierto | Ninguno. |
| R04F (crear producto) | IT-Prod-01, IT-Prod-02, UT-Cat-07, IT-Inv-01 | Cubierto | Ninguno. |
| R11F (detalle del producto) | IT-Prod-01, IT-Cache-03, IT-Inv-05 | Cubierto | Ninguno. |
| R12F (actualizar producto) | IT-Prod-01, IT-Prod-02, IT-Cache-04, UT-Cat-07 | Cubierto | Ninguno. |
| R13F (eliminar producto) | IT-Prod-01, IT-Cache-05, IT-Inv-05 | Cubierto | Ninguno. |
| R07NF (DTOs con mapeo explícito) | UT-Cat-07 (mapeo), UT-Arq-02 (dependencias de Dominio) | **Sin prueba** | **El criterio es una revisión de controladores y del OpenAPI**: que ningún controlador reciba ni devuelva tipos de Dominio. No hay prueba que compruebe las firmas de los controladores. |
| R31NF (entradas inválidas sin 500) | IT-Inv-01 a IT-Inv-06, IT-List-04, IT-List-11, IT-Sec-03 | Cubierto | Ninguno. |
| R38NF (errores en formato estándar) | Aserciones `AssertProblem` en IT-Cat-01, IT-Cat-03, IT-Inv-*, IT-Prod-*, IT-Health-01, IT-Prot-08 | Cubierto | Ninguno de los del criterio (400, 401, 404, 409, 503). |
| R40F (rutas del enunciado) | IT-Cat-01 (alias `/api/Category`), IT-Doc-04 | **Parcial** | Solo se prueba el alias de categorías. `POST /Product` pertenece al bloque 06 y queda fuera de alcance. |
| R41F (documentación OpenAPI) | IT-Doc-01 a IT-Doc-04, IT-Prot-06 | Cubierto | Ninguno. |
| R42F (estado de salud) | IT-Health-01 (débil parcial), IT-Health-02 | **Parcial** | **El criterio exige 200 otra vez sin reiniciar la API tras restablecer la base.** La prueba solo verifica el 503. |

### 6.5 Bloque 05: listado (el bloque completo)

| Requisito | Pruebas que lo cubren | Estado | Criterio sin prueba o observación |
|---|---|---|---|
| R07F (paginación) | IT-List-01 (página 2 con ids 21 a 40 y total), IT-List-02 (tamaño 20 por defecto), IT-List-05 (máximo 100 configurable), IT-List-04 (400 con 101), UT-Cat-05, UT-Cat-06 | **Cubierto** | Ninguno de los del criterio. |
| R08F (filtro por categoría) | IT-List-06 (todos de la categoría y total igual al de SQL), IT-List-07, UT-Cat-06 | **Cubierto** | Ninguno. |
| R09F (rango de precio) | IT-List-08 (mínimo 100, máximo 500, inclusivos), IT-Inv-03, UT-Cat-05 | **Cubierto** | Ninguno. |
| R10F (búsqueda por nombre) | IT-List-09 (`serv` en tres grafías), IT-List-10, IT-List-11 (sin 500), IT-List-13, UT-Cat-05 | **Cubierto** | Ninguno. |
| R36F (orden) | IT-List-12 (orden y una sola vez por producto, 4 filas), IT-List-14, IT-Doc-02, UT-Cat-05, UT-Cat-06 | **Cubierto** | Ninguno. La observación de collation de IT-List-12 aplica. |
| R02NF (p95 ≤ 300 ms con 50 usuarios y 100.000 productos) | k6 `list-products.js` (manual, fuera de CI) | **Medido después de la auditoría: cumple** | p95 = 169,91 ms, 0 % de errores (sección 8). |
| R39NF (búsqueda, orden y última página dentro de la meta) | IT-Schema-05 y k6 `list-products.js` | **Medido después de la auditoría: no cumple** | La búsqueda «serv» (470,77 ms) y la última página (446,35 ms) superan los 300 ms (sección 8). |
| R36NF (caché de categorías y detalle) | IT-Cache-01 a IT-Cache-07, UT-Cat-03, UT-Cat-04, UT-Cat-07 (caché) | **Cubierto** con dos reservas: IT-Cache-02 es débil por el reloj real, y `MemoryCatalogCache` no tiene prueba unitaria del TTL (`MemoryCatalogCache.cs:36`). | El criterio "la segunda consulta no llega a la base" se verifica mediante un texto de log (IT-Cache-01). |
| R06NF (resistencia a inyección) | IT-List-13 (`' OR 1=1 --` devuelve 0), IT-List-10, IT-List-11, IT-List-14, UT-Cat-05 | **Cubierto** | El criterio del SRS se cumple: 0 resultados. Solo cubre búsqueda y orden; el resto de entradas (formularios y archivos) no tiene inyección de prueba. |

### 6.6 Criterios de aceptación sin cobertura (lista consolidada)

Requisitos de los bloques 01 a 05 cuyo criterio no tiene prueba automatizada:

1. **R02NF**: p95 ≤ 300 ms con 50 usuarios virtuales durante 60 s y 100.000 productos. Diferido por el bloque 05 a después del bloque 06. Sin scripts de k6.
2. **R39NF**: misma medición para búsqueda, orden y última página. Igual que R02NF.
3. **R18NF**: `TargetFramework`, PostgreSQL y React.
4. **R33NF**: ejecución completa en local sin conexión a internet.
5. **R07NF**: ningún controlador recibe ni devuelve tipos del Dominio.
6. **R08NF**: análisis automatizado de secretos sobre el repositorio.

Requisitos con cobertura parcial:

7. **R09NF**: no se verifica la sal ni el algoritmo. Hay una prueba falsa-segura (IT-Sec-05).
8. **R42F**: no se verifica la recuperación a 200 sin reinicio.
9. **R40F**: solo el alias de categorías (el de productos pertenece al bloque 06).

Verificados solo por CI, no ejecutados en esta auditoría:

10. **R10NF**, **R11NF** y **R17NF**.

Fuera de los bloques 01 a 05, pero relevantes para la auditoría:

- **R41NF / S-08** (cobertura de Dominio y Aplicación ≥ 70 %): no se aplica en CI. Dominio mide 57,6 %.
- **R40NF** (límite de tasa): no hay código de límite de tasa en `backend/src` (búsqueda de `RateLimit`, `429` y `TooManyRequests` sin resultados), y no hay prueba.
- **R04I** (almacenar 100.000 productos): solo se insertan 50.005 productos en `SchemaIndexesTests.cs:107`.

---

## 7. Conclusiones y acciones recomendadas

### 7.1 (a) Pruebas que sí miden lo que dicen

- **Arquitectura** (UT-Arq-01 a UT-Arq-05): comparan referencias de proyecto y paquetes contra una lista explícita, en ambos sentidos.
- **Validación de DTO y de parámetros de listado** (UT-Cat-05, UT-Cat-08): límites y clases de equivalencia con oráculos concretos.
- **Servicios de Aplicación** (UT-Auth-01 a UT-Auth-06, UT-Cat-01 a UT-Cat-07): dobles estrictos y aserciones sobre valores y llamadas.
- **Esquema real de PostgreSQL** (IT-Schema-02, IT-Schema-03, IT-Schema-04): SQLSTATE exacto y comparación de seis atributos por columna.
- **Listado y paginación** (IT-List-01 a IT-List-11, IT-List-13, IT-List-14): comparan ids y totales exactos, o contrastan con SQL directo.
- **Protección de rutas y tokens** (IT-Prot-01 a IT-Prot-05, IT-Prod-03): incluyen control positivo y comprobación de que no hubo efecto.
- **Caché de categorías y detalle** (IT-Cache-03 a IT-Cache-07): invalidación real tras escrituras por la API.
- **Inyección y entradas hostiles** (IT-Inv-*, IT-List-10, IT-List-11, IT-List-13, IT-List-14): cada una falla si el defecto existe.
- **Contrato OpenAPI** (IT-Doc-01, IT-Doc-02): comprueba códigos, parámetros, valores por defecto y tipos.

### 7.2 (b) Pruebas débiles o falsas-seguras, con acción recomendada

| Prioridad | ID | Clasificación | Problema | Acción recomendada |
|---|---|---|---|---|
| **1** | IT-Sec-05 (`LoginTests.cs:99`) | **Falsa-segura (R09NF)** | La comprobación del hash solo excluye la contraseña en claro como subcadena. Una codificación reversible pasaría. | Añadir una prueba unitaria de `IdentityPasswordHasher`: dos hashes de la misma contraseña son distintos (sal), `Verify` acepta la correcta y rechaza la incorrecta, y el valor almacenado no es Base64 ni hexadecimal de la contraseña. Sustituir la línea 99 por esa comprobación. |
| **1** | IT-Cache-02 (`CacheTests.cs:44-68`) | **Débil (tiempo real)** | Depende de un TTL de 1 s y de `Task.Delay(1.5 s)`. Puede fallar en máquinas cargadas. | Inyectar `TimeProvider` en `MemoryCatalogCache` (como ya hace `JwtTokenIssuer`) y probar la expiración con `FakeTimeProvider` en unidad. En integración, dejar solo la verificación de que la caché sirve el dato antes de expirar. |
| **1** | UT-Cat / `MemoryCatalogCache.cs:36` | **Sin prueba de TTL en unidad** | La lógica de expiración de la caché solo se verifica con tiempo real. | Mismo cambio que el anterior. |
| **2** | IT-Health-01 (`HealthTests.cs:14-26`) | **Débil (parcial)** | No verifica la recuperación a 200 sin reiniciar la API (R42F, R32NF). | Tras `DROP DATABASE`, restablecer la base (o parar y arrancar el contenedor de PostgreSQL) y verificar 200 sin reiniciar la aplicación. |
| **2** | IT-Sec-02 (`LoginTests.cs:53`) | **Débil (parcial)** | Compara solo `title`. | Comparar el cuerpo completo excepto los campos que varían por petición (`instance`, `traceId`). |
| **2** | IT-Schema-01 (`MigrationSmokeTests.cs:23`) | **Débil (redundante)** | La fixture ya aplica todas las migraciones y fallaría antes. | Eliminar, o reemplazar por una comprobación de que el historial contiene todas las migraciones del proyecto (incluida `AddProductNameTrigramIndex`). |
| **2** | UT-Opt-02 (`SecurityOptionsValidatorTests.cs:16-19`) | **Débil (parcial)** | Para clave vacía no comprueba la fuga. | Sustituir el `if` por un caso separado que compruebe que el mensaje no contiene ningún valor de la clave (por ejemplo, con un espacio), o aceptar que el caso vacío solo verifica el nombre del parámetro, documentándolo. |
| **3** | IT-List-12 (`ProductListApiTests.cs:230`) | Observación (collation) | La comparación de nombres usa orden ordinal, mientras la base usa su collation. Los datos no detectan la diferencia. | Añadir a la prueba nombres con mayúsculas mezcladas y acentos, y fijar la collation en la consulta o en el modelo (`EF.Functions.Collate`) para que el orden sea explícito. |
| **3** | IT-Cache-01, IT-Cache-06 | Observación (log) | La prueba depende de un texto de log (`MemoryCatalogCache.cs:40`). | Exponer un contador de aciertos o un evento en `ICatalogCache` para la prueba, en vez de depender del texto. |
| **3** | IT-Cfg-03, IT-Cfg-04, IT-Cfg-05 | Observación | `ThrowsAny<Exception>`. | Usar el tipo concreto (`OptionsValidationException`) para que no pase cualquier excepción. |
| **3** | IT-Sec-01 (`LoginTests.cs:23-24`) | Observación (reloj real) | `DateTimeOffset.UtcNow` en la comprobación de expiración. | Comprobar la expiración contra el `TimeProvider` del emisor. |
| **3** | IT-Schema-05 | Observación (planificador) | La prueba depende de que el planificador elija el índice tras `ANALYZE`. | Documentar el volumen necesario; alternativamente, desactivar `enable_seqscan` en la sesión de prueba. |

**Falsa-segura y débiles: totales.** 1 falsa-segura, 5 débiles (4 en sentido estricto y 1 parcial), y 6 observaciones.

### 7.3 (c) Requisitos sin prueba

Lista de la sección 6.6. En resumen:

- **Sin prueba automatizada del criterio** (6): R02NF, R39NF, R18NF, R33NF, R07NF, R08NF.
- **Con cobertura parcial** (3): R09NF, R42F, R40F.
- **Solo CI, no ejecutado** (3): R10NF, R11NF, R17NF.

### 7.4 Acciones priorizadas

**Prioridad 1 (antes de dar el bloque 05 por terminado o de confiar en la suite):**

1. Corregir la falsa-segura IT-Sec-05 con una prueba de `IdentityPasswordHasher` (sal, verificación, no reversible). Tiene impacto directo en seguridad (R09NF).
2. Eliminar el tiempo real de la caché: `TimeProvider` en `MemoryCatalogCache`, prueba de TTL con reloj falso. Corrige IT-Cache-02 y la falta de prueba unitaria del TTL.
3. Aplicar el umbral de cobertura en CI (S-08 y R41NF). Hoy `ci.yml:45-47` no mide cobertura. Antes, resolver la cobertura de Dominio: `Supplier` tiene 0 %. Opciones: una prueba que lo use (por ejemplo, en el mapeo de `ProductResponse` con proveedor), o excluirlo con justificación documentada si el umbral debe cumplirse sin ella.

**Prioridad 2 (cierre del bloque 05 y de los bloques 03 y 04):**

4. Completar la prueba de salud con recuperación a 200 sin reinicio (R42F, R32NF) (IT-Health-01).
5. Añadir una prueba de arquitectura que verifique que las firmas de los controladores solo usan DTOs (R07NF): recorrer los `MethodInfo` de `Catalog.Api` y fallar si aparece un tipo de `Catalog.Domain`. Es una prueba de estructura barata.
6. Añadir una prueba de secretos sobre el repositorio (R08NF), sin copiar los valores en el reporte, por ejemplo con un patrón de búsqueda sobre los archivos versionados.
7. Reforzar IT-Sec-02 (comparar el cuerpo completo) y eliminar o sustituir IT-Schema-01.
8. Fijar la collation del orden por nombre y ampliar los datos de IT-List-12 (observación de collation).

**Prioridad 3 (mejoras de proceso y mantenimiento):**

9. Usar un `LogFileName` distinto por proyecto (`--logger "trx;LogFileName=unit.trx"` e `integration.trx`) para no sobrescribir el TRX. Ver incidente de la sección 3.6.
10. Sustituir `ThrowsAny` por el tipo concreto de excepción en OptionsBindingTests.
11. Añadir un paso de cobertura en CI con `--collect:"XPlat Code Coverage"` y el umbral.
12. Crear los scripts de k6 para R02NF y R39NF cuando se implemente el bloque 06, y registrar su resultado en el documento de verificación.
13. Documentar la caída de la base de datos en la prueba de caché (cómo se comporta la caché cuando la base no responde).

**Prioridad 4 (fuera del alcance de los bloques 01 a 05):**

14. R40NF (límite de tasa): no hay implementación ni prueba. Planificar con el bloque correspondiente.
15. R04I: añadir una prueba de conteo con 100.000 productos cuando exista el bloque 06 (carga masiva) o con un generador de datos directo.

---

## 8. Mediciones de rendimiento con k6 (posteriores a la auditoría)

Esta sección se añadió después de la auditoría. Las secciones 1 a 7 describen el estado auditado; aquí se registra la primera medición de R02NF y R39NF, que allí figuran como pendientes.

### 8.1 Condiciones

| Campo | Valor |
|---|---|
| Fecha | 2026-12-12 |
| Código medido | `main` en `aacfb59` (bloques 01 a 06) |
| Script | `backend/tests/perf/list-products.js` |
| Herramienta | k6 v2.4.0 en contenedor (`grafana/k6`) |
| Carga | 50 usuarios virtuales, 60 s por escenario, sin pausa entre peticiones, escenarios uno tras otro, tamaño de página 20 (S-06) |
| Datos | 100.000 productos generados con `POST /api/products/bulk-loads/generate`, en SERVIDORES y CLOUD; «serv» coincide con 25.107 |
| API | Una réplica en Release, en el anfitrión; entorno `Development` (User Secrets) con registros en `Warning`; sin Nginx |
| Base de datos | PostgreSQL 18.7 en Docker, con `VACUUM ANALYZE` tras la carga |
| Equipo | 12 CPU lógicas; Docker con 8 GB. k6, API y base comparten el equipo |

El equipo es mayor que el de referencia de S-06 (2 vCPU, 4 GB). Es una sola ejecución.

### 8.2 Resultados

| Requisito | Escenario | Peticiones | Mediana | p95 | p99 | Errores | Resultado |
|---|---|---|---|---|---|---|---|
| R02NF | Listado, primera página | 34.450 | 73,59 ms | **169,91 ms** | 231,52 ms | 0 % | Cumple |
| R39NF | Búsqueda «serv» | 11.809 | 237,30 ms | **470,77 ms** | 576,06 ms | 0 % | **No cumple** (+170,77 ms) |
| R39NF | Orden por nombre | 27.321 | 99,64 ms | **208,39 ms** | 270,44 ms | 0 % | Cumple |
| R39NF | Orden por precio | 36.097 | 72,33 ms | **170,50 ms** | 228,29 ms | 0 % | Cumple |
| R39NF | Última página (5.000) | 11.802 | 241,49 ms | **446,35 ms** | 552,59 ms | 0 % | **No cumple** (+146,35 ms) |

**Conclusión:** R02NF cumple. R39NF no cumple en dos de sus cuatro casos. No se corrigió nada.
