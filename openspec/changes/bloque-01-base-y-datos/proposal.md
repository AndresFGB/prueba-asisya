# Propuesta — Bloque 01: Base del sistema y modelo de datos

## Por qué

El repositorio solo tiene documentación y `global.json`: no hay solución .NET ni base de datos. Todos los bloques siguientes (CI, seguridad, catálogo, carga masiva) necesitan una solución que compile con la arquitectura limpia exigida (R13NF, AD-01) y un esquema PostgreSQL con el modelo Northwind del enunciado (R01I–R03I, R11I, R17I).

## Qué cambia

- Se crea la solución `Catalog` en .NET 10, o se reutiliza si ya existe una creada con Visual Studio (`net10.0`, SDK fijado por el `global.json` existente), con seis proyectos: `Catalog.Domain`, `Catalog.Application`, `Catalog.Infrastructure`, `Catalog.Api`, `Catalog.UnitTests` y `Catalog.IntegrationTests`, con solo las referencias permitidas por la tabla de capas (R13NF, R18NF, AD-02).
- Se agrega una prueba de arquitectura automatizada que falla si una capa referencia hacia afuera (criterio de R13NF).
- Entidades `Product`, `Category` y `Supplier` en Domain, sin atributos de EF Core.
- `CatalogDbContext` y configuraciones Fluent API en Infrastructure con EF Core 10 + Npgsql 10: columnas, longitudes, nulabilidad del modelo (S-19: en Products solo `ProductName` es obligatorio; precio, cantidades y descontinuado son opcionales con 0 o falso por defecto), restricciones `CHECK >= 0` cuando hay valor, llaves foráneas opcionales `CategoryId` y `SupplierId`, e índices de S-16.
- Migración inicial de EF Core guardada en el repositorio; se aplica a mano en desarrollo.
- Servicio `db` de PostgreSQL para desarrollo en un `docker-compose` mínimo, con volumen y puerto publicado solo en `127.0.0.1` (R33NF, S-14).
- Opciones tipadas (patrón Options) para los parámetros de la tabla de configuración: paginación, carga masiva, JWT, caché; leídas de `appsettings` y variables de entorno (R35NF, S-09).
- Cadena de conexión por la variable `ConnectionStrings__Catalog` y, en desarrollo, también por User Secrets (R08NF).
- Corrección de `docs/` (SRS 0.5): nulabilidad de ED-01, criterio de R01I, descripción de R04F, S-19 y R08NF, para que coincidan con las decisiones de este cambio.
- `Catalog.Api` queda como host mínimo con controladores que registra el `DbContext` y las opciones; no expone endpoints de negocio (son de bloques posteriores).

### Fuera de alcance (lo cubren otros bloques)

- Columna `BulkLoadId` y tabla de cargas (bloque 06), aunque R01I la mencione.
- Rechazo por la API de productos sin categoría o con categoría inexistente (parte API de R03I, bloque 04).
- Índice de trigramas en `ProductName` (bloque 05).
- Migración automática al arrancar, compose completo, Nginx y `UsePathBase` (bloque 09); la parte de R33NF que exige `docker compose up` del sistema completo se cierra allí.
- Pipeline de CI (bloque 02), autenticación (bloque 03).

## Capacidades

### Capacidades nuevas

- `arquitectura-solucion`: estructura de la solución .NET, capas, reglas de dependencia, tecnologías obligatorias y aislamiento de las pruebas unitarias (R13NF, R18NF, R20NF).
- `modelo-datos-catalogo`: esquema de productos, categorías y proveedores, con sus restricciones, llaves e índices (R01I, R02I, R03I, R11I, R17I).
- `configuracion-parametros`: parámetros operativos configurables por `appsettings` y variables de entorno, y secretos fuera del repositorio (R35NF, R08NF).
- `entorno-local`: ejecución local sin servicios de nube; base de datos de desarrollo en Docker (R33NF).

### Capacidades modificadas

Ninguna (no hay specs previas).

## Impacto

- Documentación: `docs/SRS.md` (ED-01, diagrama de clases, R01I, R04F, R08NF, S-19, historial 0.5), `docs/ARQUITECTURA.md` (diagrama ER, vista de seguridad), `docs/bloques/00_CONTEXTO.md`, `01_base_y_datos.md`, `03_seguridad.md`, `04_catalogo.md`. El SRS en Word del que se genera `SRS.md` no está en el repositorio y debe actualizarse aparte.
- Código nuevo: `Catalog.sln`, `src/*`, `tests/*`, `docker-compose.yml`, `.env.example`, `.editorconfig`.
- Dependencias: `Microsoft.EntityFrameworkCore` 10.x, `Npgsql.EntityFrameworkCore.PostgreSQL` 10.x, `Microsoft.EntityFrameworkCore.Design` 10.x, xUnit, Moq, `Microsoft.NET.Test.Sdk`; en IntegrationTests `Microsoft.AspNetCore.Mvc.Testing` 10.x y `Testcontainers.PostgreSql`.
- Herramienta local `dotnet-ef` 10.x en un manifiesto `.config/dotnet-tools.json`.
- El equipo tiene instalado también el SDK 11: el `global.json` (10.0.405, `latestFeature`) evita que se use.
