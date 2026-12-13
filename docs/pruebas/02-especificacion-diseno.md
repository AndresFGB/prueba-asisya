# 2. Especificación del diseño de pruebas

Técnicas de ISO/IEC/IEEE 29119-4 aplicadas en cada área. Los casos concretos están en [3. Casos de prueba](03-casos-de-prueba.md). La inyección de fallos y la concurrencia se anotan como adivinación de errores, que es la técnica con la que se eligieron esos casos.

## Iteración 1

| Área | Requisitos | Técnica (29119-4) | Cómo se aplica | Archivos principales |
|---|---|---|---|---|
| Inicio de sesión | R01F, R06I, R09NF | Partición de equivalencia; adivinación de errores | Credenciales válidas, contraseña errónea y usuario inexistente (indistinguibles); sal y verificación del hash | `LoginTests.cs`, `PasswordHasherTests.cs`, `AuthServiceTests.cs` |
| Validación de entradas | R02F, R04F, R12F, R31NF, R38NF | Partición de equivalencia; análisis de valores límite | Textos en el máximo y uno más, precios en el límite de la columna, URL válidas e inválidas | `RequestValidationTests.cs`, `InvalidInputTests.cs` |
| Listado, filtros y orden | R07F–R10F, R36F | Análisis de valores límite; tabla de decisión; prueba combinatoria parcial | Primera y última página, tamaño máximo y uno más, mínimo y máximo de precio | `ProductListQueryTests.cs`, `ProductListApiTests.cs` |
| Ciclo de vida del producto | R04F, R11F–R13F, R16NF | Prueba de escenarios | Crear, leer, actualizar, borrar y volver a leer | `ProductApiTests.cs`, `MainFlowTests.cs` |
| Generación masiva | R05F, R06F, R28F, R23NF, R26NF, R05I, R09I | Transición de estados; análisis de valores límite; adivinación de errores | Pendiente → En proceso → Completada o Fallida; cantidades fuera de rango; 3 instancias compitiendo | `BulkLoad*Tests.cs` |
| Caché | R36NF | Transición de estados | Sin dato → en caché → invalidado o expirado, con un reloj falso | `CacheTests.cs` |
| Protección de rutas y CORS | R05NF, R37NF, R30NF | Partición de equivalencia; adivinación de errores | Sin token, manipulado, firmado con otra clave, vencido y válido como control; origen permitido y ajeno | `ProtectionTests.cs` |
| Inyección | R06NF, R10F | Adivinación de errores | Cadenas de inyección, comodines `%` y `_`, carácter nulo, UTF-8 inválido | `ProductListApiTests.cs`, `InvalidInputTests.cs` |
| Modelo de datos | R01I–R03I, R11I, R17I | Partición de equivalencia sobre cada restricción | Columnas reales contra el modelo; violaciones de cada restricción | `Schema*Tests.cs` |
| Arquitectura | R07NF, R13NF, R20NF | Revisión estática (29119-2); no es una técnica de la 29119-4 | Referencias de proyectos y paquetes contra una lista permitida | `LayerDependencyTests.cs` |
| Configuración | R35NF | Partición de equivalencia; análisis de valores límite | Valores por defecto, válidos, cero, negativos y ausentes | `OptionsValidatorTests.cs`, `OptionsBindingTests.cs` |
| Pantallas de la SPA | R14F–R21F, R43F–R45F, R78F | Prueba de escenarios; partición de equivalencia | Recorridos del administrador; formularios con datos válidos e inválidos | `*.test.tsx`, `recorrido.mjs` |
| Despliegue y escalado | R03NF, R04NF, R14NF, R15NF, R32NF, R40NF | Prueba de escenarios; adivinación de errores; valores límite | Arranque desde cero, 3 réplicas, parada de la base, peticiones por encima del límite | `verificar-despliegue.sh` |
| Rendimiento | R01NF, R02NF, R39NF, R04I | Prueba de carga y comparativa (tipos de prueba) | 50 usuarios durante 60 s por escenario; lotes frente a uno por uno | `list-products.js`, `BulkLoadPerformanceTests.cs` |

## Iteración 2

| Área | Requisitos | Técnica (29119-4) | Cómo se aplica | Archivos principales |
|---|---|---|---|---|
| Proveedores, clientes, empleados y transportadoras | R54F–R63F, R11I–R14I | Partición de equivalencia; análisis de valores límite | Datos válidos, sin nombre, identificador inexistente, página por encima del máximo; datos sembrados | `SupplierApiTests.cs`, `CustomerApiTests.cs`, `SeededDataApiTests.cs` |
| Órdenes y existencias | R64F–R68F, R72F, R42NF, R43NF, R15I, R16I | Tabla de decisión; transición de estados; adivinación de errores | Existencias suficientes o no y producto descontinuado; Pendiente → Despachada o Cancelada; 20 órdenes por la última unidad | `OrderApiTests.cs`, `OrderConstraintsTests.cs` |
| Reportes y ventas en masa | R69F–R71F, R44NF | Prueba de escenarios; análisis de valores límite | Resultado contra la suma directa en la base; órdenes canceladas excluidas; 100.000 líneas | `ReportApiTests.cs`, `OrderBulkLoadTests.cs`, `ReportPerformanceTests.cs` |
| Auditoría | R22F–R27F, R28NF, R29NF, R07I, R08I | Prueba de escenarios; tabla de decisión; adivinación de errores | Cada operación produce un evento; con y sin motivo; error tras escribir; escritura con el usuario de la API | `AuditApiTests.cs`, `AuditRoleTests.cs` |
| Concurrencia y categorías | R37F–R39F, R51F, R79F | Transición de estados; partición de equivalencia | Versión vigente y anterior; categoría con y sin productos | `ProductApiTests.cs`, `CategoryApiTests.cs` |
| Control de cargas | R29F–R33F, R73F, R23NF–R26NF, R46NF, R10I | Transición de estados; adivinación de errores | Cancelar, reintentar, deshacer y reanudar desde cada estado; `docker kill` a mitad de carga | `BulkLoadControlTests.cs`, `BulkLoadResumeTests.cs` |
| CSV | R30F, R34F, R35F, R34NF, R45NF | Prueba de sintaxis; partición de equivalencia; análisis de valores límite | Comillas, comas, saltos de línea, BOM, codificación inválida, registro demasiado grande, fila inválida entre 10.000 | `CsvReaderTests.cs`, `CsvImportTests.cs`, `CsvExportTests.cs` |
| Memoria | R27NF | Prueba de volumen (tipo de prueba) | 100.000 contra 1.000.000 en las tres operaciones | `verificar-memoria.sh` |
| Pantallas nuevas de la SPA | R46F–R53F, R74F–R77F | Prueba de escenarios; partición de equivalencia | Cargas, auditoría, conflictos, CSV, órdenes y reportes | `*.test.tsx`, `recorrido.mjs` |

## Cobertura de las técnicas

- Como técnica basada en la estructura se mide la cobertura de líneas (sentencias); en la SPA también de ramas.
- No se usa prueba combinatoria completa (todas las parejas) sobre los parámetros del listado.
- No se usa prueba de mutación.
