# Contexto común de la entrega 1

> Fuente: SRS v0.5. Este archivo acompaña a cada bloque: contiene lo que no cambia entre bloques. Lo que no aparezca en el bloque en curso no se implementa.

## Contexto

API REST de productos y categorías sobre el modelo Northwind (`Products` y `Categories`, más la tabla `Suppliers` sin endpoints), más una SPA en React para el administrador. Negocio: proveedor de tecnología para empresas (servidores y servicios en la nube). El esquema conserva las columnas y la nulabilidad del modelo; las reglas más estrictas van en la API (S-19). La generación masiva es asíncrona: responde 202 y procesa en segundo plano. Las categorías SERVIDORES y CLOUD son obligatorias: los productos generados en masa se reparten al azar entre ellas.

## Stack y versiones (no cambiar)

- **.NET 10** (`net10.0`), fijado con `global.json`. ASP.NET Core **con controladores** (no minimal APIs).
- **EF Core 10 + Npgsql 10** sobre **PostgreSQL**. Los paquetes de Microsoft y Npgsql van en **10.x, nunca 11.x**.
- **Pruebas:** xUnit + Moq (unitarias); `WebApplicationFactory` + Testcontainers.PostgreSql (integración). No usar el proveedor InMemory de EF Core.
- **Front:** React + Vite + TypeScript, React Router, axios, React Hook Form + Zod.
- **Infraestructura:** Docker, Docker Compose, Nginx como entrada única; GitHub Actions.
- **Todo corre en local;** no se usa ningún servicio de nube.

## Arquitectura (reglas que no se rompen)

| Proyecto | Responsabilidad | Puede referenciar |
|---|---|---|
| `Catalog.Domain` | Entidades y reglas de negocio | (nada) |
| `Catalog.Application` | Casos de uso, servicios, DTOs, mapeo explícito, interfaces de repositorio | Domain |
| `Catalog.Infrastructure` | `DbContext`, configuraciones Fluent API, migraciones, repositorios, generación por lotes | Application, Domain |
| `Catalog.Api` | Controladores, autenticación, configuración, `Program.cs` | Application, Infrastructure |
| `Catalog.UnitTests` | Pruebas unitarias con Moq | Application, Domain |
| `Catalog.IntegrationTests` | Prueba de integración con Testcontainers | Api |

- Los controladores **nunca** reciben ni devuelven entidades del Dominio: solo DTOs.
- El mapeo entidad ↔ DTO es **explícito, escrito a mano** (métodos de extensión o clases de mapeo). Sin AutoMapper.
- Las entidades del Dominio no llevan atributos de EF Core: la configuración va con Fluent API en Infrastructure.
- Los errores se devuelven como **Problem Details** (`application/problem+json`). Nunca un 500 por una entrada inválida.
- Los valores configurables se leen de `appsettings` y variables de entorno (patrón Options). Los secretos **solo** por variables de entorno (en desarrollo, también User Secrets, que quedan fuera del repositorio; R08NF).
- La API vive bajo el prefijo `/api` (`UsePathBase`) y lee las cabeceras reenviadas de Nginx (`UseForwardedHeaders`).

## Configuración (valores por defecto, todos configurables)

| Parámetro | Valor |
|---|---|
| Tamaño de página por defecto / máximo | 20 / 100 |
| Máximo de productos por generación | 100.000 |
| Tamaño de lote de inserción | 5.000 |
| Expiración del token JWT | 60 minutos |
| Duración de la caché (categorías y detalle de producto) | 30 segundos |
| Límite de tasa en Nginx | 20 peticiones/s general; 5 por minuto en el login |
| Administrador | Uno solo, sembrado al arrancar, con usuario y contraseña desde variables de entorno y la contraseña guardada como hash |

## Pruebas en todos los bloques

- Cada bloque entrega sus pruebas unitarias (xUnit + Moq) para las reglas de Dominio y los servicios de Aplicación que agregue.
- Las pruebas unitarias no usan base de datos, reloj real ni generador aleatorio real: se reemplazan por dobles de prueba.
- Las pruebas de integración usan un PostgreSQL real con Testcontainers; nunca el proveedor InMemory de EF Core.

## Definición de terminado (para cada tarea)

1. `dotnet build` compila sin errores ni advertencias nuevas.
2. `dotnet test` pasa completo.
3. `dotnet format --verify-no-changes` no reporta cambios.
4. Se cumple el criterio de aceptación de cada requisito citado.
5. No se tocaron proyectos fuera de la capa que corresponde, y no se agregaron dependencias que rompan la tabla de arquitectura.

## Orden de los bloques

Cada bloque deja algo funcionando y demostrable. El orden pone primero lo que más valor entrega, respetando lo que cada bloque necesita de los anteriores.

| Bloque | Título | Valor que entrega | Requisitos |
|---|---|---|---|
| 01 | Base del sistema y modelo de datos | La solución compila con su arquitectura limpia y la base de datos tiene el modelo del enunciado. | 9 |
| 02 | Integración continua | Cada push compila, prueba y revisa el estilo del back; protege todo lo que se construye después. | 3 |
| 03 | Seguridad: inicio de sesión y protección de la API | El administrador inicia sesión y toda operación que modifica datos nace protegida. | 7 |
| 04 | Catálogo: categorías y productos | Se crean SERVIDORES y CLOUD, y un producto se crea, consulta con la imagen de su categoría, actualiza y elimina por la API. | 12 |
| 05 | Listado de productos: paginación, filtros, búsqueda y orden | El catálogo se consulta con paginación, filtros, búsqueda y orden, rápido aun con 100.000 productos. | 9 |
| 06 | Carga masiva asíncrona | Se generan 100.000 productos en segundo plano y se sigue su avance hasta que terminan. | 9 |
| 07 | Prueba de integración del flujo principal | Una prueba automática recorre el flujo completo contra un PostgreSQL real, en local y en el pipeline. | 3 |
| 08 | SPA en React | El administrador opera todo desde el navegador: inicia sesión, crea categorías, gestiona productos y genera la carga con su avance. | 13 |
| 09 | Contenedores, Nginx y escalado horizontal | Todo se levanta con un solo comando desde un clon limpio y la API escala a varias réplicas. | 7 |
| 10 | README | Cualquier persona clona, levanta, prueba y entiende la solución, incluida la estrategia de escalado en la nube. | 1 |

Total: 73 requisitos de la entrega 1.
