# 2. Especificación del diseño de pruebas

Técnicas de ISO/IEC/IEEE 29119-4 aplicadas en cada área. Los casos concretos están en [3. Casos de prueba](03-casos-de-prueba.md).

| Área | Requisitos | Técnica (29119-4) | Cómo se aplica | Archivos principales |
|---|---|---|---|---|
| Inicio de sesión | R01F, R06I | Partición de equivalencia; adivinación de errores | Credenciales válidas, contraseña errónea y usuario inexistente; las dos inválidas deben ser indistinguibles | `LoginTests.cs`, `AuthServiceTests.cs` |
| Validación de entradas | R02F, R04F, R12F, R31NF | Partición de equivalencia; análisis de valores límite | Textos en el máximo y uno más, precios en el límite de la columna, clases válidas e inválidas de URL | `RequestValidationTests.cs`, `InvalidInputTests.cs` |
| Listado, filtros y orden | R07F–R10F, R36F | Análisis de valores límite; tabla de decisión; prueba combinatoria parcial | Página 1 y siguientes, tamaño máximo y máximo más uno; combinaciones de mínimo y máximo; recorrido de todas las páginas | `ProductListQueryTests.cs`, `ProductListApiTests.cs` |
| Ciclo de vida del producto | R04F, R11F–R13F | Prueba de escenarios | Crear, leer, actualizar, borrar y volver a leer | `ProductApiTests.cs`, `MainFlowTests.cs` |
| Carga masiva | R05F, R06F, R28F, R23NF, R26NF, R09I | Transición de estados; análisis de valores límite; inyección de fallos | Pendiente → En proceso → Completada o Fallida; fallo en el tercer lote; 3 instancias compitiendo | `BulkLoad*Tests.cs` |
| Caché | R36NF | Transición de estados | Sin dato → en caché → invalidado o expirado | `CacheTests.cs` |
| Protección de rutas | R05NF, R37NF | Partición de equivalencia; adivinación de errores | Sin token, manipulado, firmado con otra clave, vencido y válido como control | `ProtectionTests.cs` |
| Inyección | R06NF, R10F | Adivinación de errores | Cadenas de inyección, comodines `%` y `_`, carácter nulo, UTF-8 inválido | `ProductListApiTests.cs`, `InvalidInputTests.cs` |
| Modelo de datos | R01I–R03I, R11I, R17I | Prueba de la estructura: comparación con el modelo; partición de equivalencia | Columnas reales contra el modelo; violaciones de cada restricción | `Schema*Tests.cs` |
| Arquitectura | R13NF, R07NF, R20NF | Prueba estática de la estructura | Referencias de proyectos y paquetes contra una lista permitida | `LayerDependencyTests.cs` |
| Configuración | R35NF | Partición de equivalencia; análisis de valores límite | Valores por defecto, válidos, cero, negativos y ausentes | `OptionsValidatorTests.cs`, `OptionsBindingTests.cs` |
| Pantallas de la SPA | R14F–R21F, R43F–R45F, R78F | Prueba de escenarios; partición de equivalencia | Recorridos del administrador; formularios con datos válidos e inválidos | `*.test.tsx`, `recorrido.mjs` |
| Despliegue y escalado | R14NF, R15NF, R03NF, R04NF, R32NF, R40NF | Prueba de escenarios; inyección de fallos; valores límite | Arranque desde cero, 3 réplicas, parada de la base, peticiones por encima del límite | `verificar-despliegue.sh` |
| Rendimiento | R01NF, R02NF, R39NF, R04I | Prueba de carga y comparativa (tipos de prueba de la 29119-4) | 50 usuarios durante 60 s por escenario; lotes frente a uno por uno | `list-products.js`, `BulkLoadPerformanceTests.cs` |

## Cobertura de las técnicas

- No se usa prueba combinatoria completa (todas las parejas) sobre los parámetros del listado: se cubren los filtros por separado y algunas combinaciones.
- No se usa prueba de mutación.
