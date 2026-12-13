# Descripción de arquitectura — API REST de Productos y Categorías

Conforme a ISO/IEC/IEEE 42010:2022 (*Software, systems and enterprise — Architecture description*).

| Campo | Valor |
|---|---|
| Entidad de interés | Sistema de catálogo de productos: API REST en .NET, SPA en React y PostgreSQL |
| Versión | 0.1 |
| Fecha | 12/12/2026 |
| Autor | Andrés Felipe Garzón Barreto, ingeniero de software |
| Estado | Línea base de la entrega 1 |
| Requisitos de origen | SRS v0.5 (`docs/SRS.md`); los identificadores R..F, R..NF, R..I y S-.. remiten a ese documento |

## 1. Entidad de interés y su contexto

El sistema expone un catálogo de productos y categorías sobre el modelo Northwind del enunciado. Un administrador lo opera desde una SPA o desde la API con sesión; clientes y procesos consumidores leen productos y categorías por la API sin sesión. El negocio supuesto es un proveedor de tecnología para empresas (servidores y servicios en la nube). Todo se ejecuta en un equipo local con Docker; GitHub aloja el código y la integración continua.

```mermaid
flowchart LR
    admin["Administrador<br/>(SPA o API, con sesión)"]
    cliente["Cliente o proceso consumidor<br/>(API, sin sesión)"]
    sistema["Sistema de catálogo<br/>API REST + SPA + PostgreSQL"]
    gh["GitHub<br/>repositorio y Actions"]
    admin -->|gestiona catálogo y cargas| sistema
    cliente -->|consulta productos y categorías| sistema
    gh -->|compila, prueba y verifica estilo| sistema
```

## 2. Partes interesadas y preocupaciones

| Parte interesada | Preocupaciones |
|---|---|
| Equipo evaluador de Asisya | C-01, C-02, C-03, C-04, C-05, C-06, C-07, C-08 |
| Administrador | C-01, C-02, C-05 |
| Cliente o proceso consumidor | C-01, C-02 |
| Desarrollador y mantenedor | C-06, C-07, C-09 |
| Operador (despliegue local) | C-03, C-08, C-10 |

| ID | Preocupación | Característica ISO/IEC 25010 | Requisitos principales |
|---|---|---|---|
| C-01 | ¿El sistema hace lo que pide el enunciado? | Adecuación funcional | R01F–R13F, R28F, R40F |
| C-02 | ¿Responde rápido con 100.000 productos? | Eficiencia de desempeño | R02NF, R39NF, R01NF, R04I |
| C-03 | ¿Cómo escala horizontalmente? | Flexibilidad (escalabilidad) | R03NF, R04NF, R26NF |
| C-04 | ¿Quién puede hacer qué y cómo se protegen los secretos? | Seguridad | R05NF, R08NF, R09NF, R30NF, R37NF, R40NF |
| C-05 | ¿Qué pasa si una carga masiva falla a mitad? | Fiabilidad | R23NF, R32NF, S-18 |
| C-06 | ¿La estructura respeta la arquitectura limpia y usa DTOs? | Mantenibilidad | R13NF, R07NF |
| C-07 | ¿Está probado de forma automática? | Mantenibilidad (capacidad de ser probado) | R12NF, R16NF, R20NF |
| C-08 | ¿Se levanta igual en cualquier equipo con un comando? | Flexibilidad (instalabilidad) | R14NF, R15NF, R33NF |
| C-09 | ¿Cada cambio se verifica antes de integrarse? | Mantenibilidad | R17NF, R11NF, R22NF, R10NF |
| C-10 | ¿El esquema respeta el modelo del enunciado? | Adecuación funcional (corrección) | R01I–R03I, R11I, R17I, S-19 |

## 3. Puntos de vista

| Punto de vista | Preocupaciones | Partes interesadas | Tipo de modelo |
|---|---|---|---|
| PV-01 Contexto | C-01 | Todas | Diagrama de contexto |
| PV-02 Lógico (capas) | C-06, C-07 | Desarrollador, evaluador | Diagrama de capas con dependencias |
| PV-03 Información | C-10, C-02 | Desarrollador, evaluador | Diagrama entidad-relación |
| PV-04 Concurrencia | C-02, C-03, C-05 | Desarrollador, evaluador | Diagrama de secuencia y de estados |
| PV-05 Despliegue | C-03, C-08 | Operador, evaluador | Diagrama de contenedores y red |
| PV-06 Seguridad | C-04 | Evaluador, administrador | Diagrama de zonas de confianza y tabla de acceso |
| PV-07 Desarrollo | C-07, C-09 | Desarrollador | Estructura del repositorio y pipeline |

Convenciones de todos los modelos: diagramas Mermaid; las flechas sólidas son dependencias o llamadas; lo marcado «fase 2» está especificado en el SRS pero no se construye en la entrega 1.

## 4. Vistas

### 4.1 Vista de contexto (PV-01)

Es el diagrama de la sección 1. Las rutas de lectura de productos y categorías son públicas; todo lo demás exige token (R05NF).

### 4.2 Vista lógica (PV-02)

```mermaid
flowchart TB
    api["Catalog.Api<br/>controladores, autenticación, configuración"]
    app["Catalog.Application<br/>casos de uso, DTOs, mapeo, interfaces"]
    dom["Catalog.Domain<br/>entidades y reglas"]
    inf["Catalog.Infrastructure<br/>EF Core, migraciones, repositorios, COPY"]
    ut["Catalog.UnitTests"]
    it["Catalog.IntegrationTests"]
    api --> app
    api --> inf
    inf --> app
    inf --> dom
    app --> dom
    ut --> app
    ut --> dom
    it --> api
```

Reglas de la vista:

- Las dependencias apuntan hacia Domain; Domain no referencia ningún proyecto (R13NF). Al ser un proyecto por capa, el compilador impide romper la regla.
- Application define interfaces (puertos) y Infrastructure las implementa; Api solo conoce a Infrastructure para registrar dependencias.
- Los controladores reciben y devuelven DTOs con mapeo explícito; nunca entidades (R07NF).
- Las entidades no llevan atributos de EF Core: la configuración va con Fluent API en Infrastructure.
- Errores en formato Problem Details (RFC 9457); una entrada inválida nunca produce un 500 (R31NF, R38NF).

### 4.3 Vista de información (PV-03)

Tablas de la entrega 1 y, desde los bloques 11 y 12 de la fase 2, clientes, empleados, transportadoras, órdenes y su detalle; desde el bloque 14, errores de carga, y desde el 15, auditoría (SRS, sección de modelo de dominio).

```mermaid
erDiagram
    CATEGORIES ||--o{ PRODUCTS : clasifica
    SUPPLIERS |o--o{ PRODUCTS : surte
    USERS ||--o{ BULK_LOADS : solicita
    EMPLOYEES |o--o{ EMPLOYEES : "reporta a"
    CUSTOMERS |o--o{ ORDERS : compra
    EMPLOYEES |o--o{ ORDERS : vende
    SHIPPERS |o--o{ ORDERS : envia
    ORDERS ||--o{ ORDER_DETAILS : tiene
    PRODUCTS ||--o{ ORDER_DETAILS : "se vende en"
    ORDERS {
        int OrderId PK
        int CustomerId FK "opcional en la columna"
        int EmployeeId FK "opcional en la columna"
        datetime OrderDate
        int ShipVia FK "al despachar"
        string Status "S-24"
    }
    ORDER_DETAILS {
        int OrderId PK, FK
        int ProductId PK, FK
        decimal UnitPrice "historico"
        short Quantity "mayor que 0"
        decimal Discount "0 a 1"
    }
    CUSTOMERS {
        int CustomerId PK
        string CompanyName "I2, hasta 40"
        string City "I1"
        string PostalCode "I3"
        string Region "I4"
    }
    EMPLOYEES {
        int EmployeeId PK
        string LastName "I1, hasta 20"
        string FirstName "hasta 10"
        string PostalCode "I2"
        int ReportsTo FK "opcional"
    }
    SHIPPERS {
        int ShipperId PK
        string CompanyName "hasta 40"
        string Phone "opcional"
    }
    BULK_LOADS |o--o{ PRODUCTS : crea
    CATEGORIES {
        int CategoryId PK
        string CategoryName UK "U1, hasta 15"
        string Description "opcional"
        string Picture "URL, S-04"
    }
    PRODUCTS {
        int ProductId PK
        string ProductName "I3, hasta 40"
        int CategoryId FK "opcional en la columna"
        int SupplierId FK "opcional"
        string QuantityPerUnit
        decimal UnitPrice "opcional, 0 por defecto"
        short UnitsInStock "opcional, 0 por defecto"
        short UnitsOnOrder "opcional, 0 por defecto"
        short ReorderLevel "opcional, 0 por defecto"
        bool Discontinued "opcional, falso por defecto"
        int BulkLoadId FK "opcional"
    }
    SUPPLIERS {
        int SupplierId PK
        string CompanyName "I1, hasta 40"
        string PostalCode "I2"
    }
    USERS {
        int UserId PK
        string UserName UK
        string PasswordHash
    }
    BULK_LOADS {
        int BulkLoadId PK
        int RequestedBy FK
        int Requested
        int ConfirmedBatches
        string Status
        string ProcessedBy
        string Target "Productos u Ordenes"
        int Failed
    }
    BULK_LOADS ||--o{ BULK_LOAD_ERRORS : "registra"
    AUDIT_LOGS {
        bigint AuditId PK
        int UserId
        string Action
        string EntityType
        string EntityId
        datetime OccurredAt
        json OldValues
        json NewValues
        string Reason
        string Result
    }
    BULK_LOAD_ERRORS {
        bigint ErrorId PK
        int BulkLoadId FK
        int Position
        string Code
    }
```

Reglas de la vista:

- El esquema conserva las tablas, columnas y nulabilidad del modelo; solo lo que está en negrita es obligatorio en la base de datos. Las reglas más estrictas, como exigir la categoría, se aplican en la API (S-15, S-19).
- Tipos y longitudes que el modelo no define toman como referencia el Northwind original; las llaves son enteros generados (S-22) y las imágenes se guardan como URL (S-04).
- Índices: los del modelo, uno por columna aunque el modelo los repita, más un índice de trigramas en `ProductName` para la búsqueda parcial y uno en `UnitPrice` para filtrar y ordenar (S-16).

### 4.4 Vista de concurrencia (PV-04)

La generación masiva es asíncrona: la petición registra la carga y responde de inmediato, y un proceso de fondo en cada réplica la procesa por lotes (S-18).

```mermaid
sequenceDiagram
    participant SPA
    participant N as Nginx
    participant A as API réplica A
    participant B as API réplica B (proceso de fondo)
    participant DB as PostgreSQL
    SPA->>N: POST /api/products/bulk-loads/generate (N productos)
    N->>A: reenvía
    A->>DB: valida categorías e inserta carga Pendiente
    A-->>SPA: 202 + id de la carga
    loop cada pocos segundos
        B->>DB: toma una carga Pendiente con FOR UPDATE SKIP LOCKED
    end
    loop por cada lote de 5.000
        B->>DB: BEGIN, COPY de productos, avance de la carga, COMMIT
    end
    B->>DB: estado Completada
    loop hasta que termine
        SPA->>N: GET /api/products/bulk-loads/{id}
        N->>A: reenvía
        A-->>SPA: estado y avance
    end
```

Reglas de la vista:

- Cualquier réplica puede atender la petición y cualquier otra procesar la carga: la tabla de cargas es la cola, y `SKIP LOCKED` evita que dos réplicas tomen la misma (R26NF).
- Cada lote es una transacción que incluye sus productos y el avance de la carga: si el proceso muere, los lotes confirmados quedan completos y ningún lote queda a medias (R23NF).
- La generación de órdenes usa la misma cola (`Target`): cada lote bloquea sus productos por identificador, reparte las existencias y confirma órdenes, líneas, errores y avance en una sola transacción (R71F, R43NF).
- Estados de la entrega 1: Pendiente → En proceso → Completada o Fallida. Cancelar, reintentar, deshacer y retomar tras una caída son de la fase 2.
- Las consultas del listado usan `async/await` de punta a punta, para no bloquear hilos mientras esperan a la base de datos.

### 4.5 Vista de despliegue (PV-05)

```mermaid
flowchart LR
    nav["Navegador o curl"]
    subgraph compose["Docker Compose en el equipo local"]
        web["web: Nginx<br/>SPA + proxy /api<br/>único puerto publicado"]
        api1["api réplica 1 :8080"]
        api2["api réplica N :8080"]
        mig["migrate<br/>una sola ejecución"]
        db[("db: PostgreSQL<br/>volumen pgdata")]
    end
    nav --> web
    web --> api1
    web --> api2
    api1 --> db
    api2 --> db
    api1 --> csv[("volumen imports<br/>CSV importados")]
    api2 --> csv
    mig --> db
```

Reglas de la vista:

- Orden de arranque: `db` sano (healthcheck `pg_isready`) → `migrate` aplica las migraciones y crea el administrador si no existe → `api` → `web` (R14NF, R15NF). Migrar en un servicio aparte evita que varias réplicas compitan por crear el esquema.
- Único paso previo: copiar `.env.example` a `.env`, porque los secretos no se versionan. La base no publica puerto; para desarrollar sin contenedores, `docker-compose.dev.yml` la publica solo en `127.0.0.1`.
- Nginx es la entrada única: sirve la SPA, reenvía `/api` al upstream de réplicas y aplica el límite de tasa global (R40NF). La API usa `UsePathBase("/api")` y `UseForwardedHeaders`.
- Escalado: `docker compose up -d --scale api=N` y reinicio de `web`, porque Nginx resuelve el nombre del servicio al arrancar. La cabecera `X-Upstream` muestra qué réplica respondió (R03NF).
- Si se agrega TLS, termina en Nginx; la API habla HTTP dentro de la red interna.
- La API no guarda estado entre peticiones: JWT autocontenido, límite de tasa en Nginx, caché en memoria de vida corta (R04NF).
- La API usa el recolector de basura de estación de trabajo (`DOTNET_gcServer=0`): así su memoria depende del tamaño de lote y no de la cantidad de registros (R27NF; se mide con `docker/pruebas/verificar-memoria.sh`).
- PostgreSQL es una sola instancia y el punto que no escala horizontalmente; su evolución se describe en la sección 7.

### 4.6 Vista de seguridad (PV-06)

```mermaid
flowchart LR
    ext["Zona externa<br/>red local o internet"]
    subgraph borde["Borde"]
        ngx["Nginx<br/>límite de tasa, tamaño máximo de petición"]
    end
    subgraph app["Zona de aplicación"]
        api["API<br/>valida JWT, protección por defecto"]
    end
    subgraph datos["Zona de datos (red interna)"]
        db[("PostgreSQL")]
    end
    ext --> ngx --> api --> db
```

| Acceso | Operaciones |
|---|---|
| Público | `POST /auth/login`, `GET /health`, documentación OpenAPI, `GET` de productos y categorías |
| Token JWT | Todo lo demás: crear, actualizar y eliminar; generar y consultar cargas |

Reglas de la vista:

- Protección por defecto: una política exige token en todo endpoint y solo los públicos se marcan como anónimos, de modo que un endpoint nuevo nace protegido (R05NF).
- Un único administrador sembrado; contraseña guardada como hash con sal (R09NF). No hay gestión de usuarios ni roles (S-02).
- Clave de firma, credenciales y cadena de conexión solo por variables de entorno (en desarrollo, también User Secrets, fuera del repositorio); el repositorio lleva un `.env.example` sin valores reales (R08NF).
- La protección de pantallas en la SPA es de experiencia de usuario; la seguridad real se aplica en la API.
- SPA y API comparten origen detrás de Nginx, por lo que CORS queda restringido al origen de la SPA (R37NF). La base de datos no publica su puerto fuera del equipo.
- Consultas siempre parametrizadas y orden solo por una lista de campos permitidos (R06NF). Los registros no contienen contraseñas, tokens ni cadenas de conexión (R30NF).

### 4.7 Vista de desarrollo (PV-07)

```text
Catalog/
├── .editorconfig            reglas de estilo verificadas en CI
├── backend/                 solución .NET de la API
│   ├── global.json          fija el SDK de .NET 10
│   ├── Catalog.sln
│   ├── Directory.Build.props, Directory.Packages.props
│   ├── src/
│   │   ├── Catalog.Domain/
│   │   ├── Catalog.Application/
│   │   ├── Catalog.Infrastructure/
│   │   └── Catalog.Api/
│   └── tests/
│       ├── Catalog.UnitTests/
│       └── Catalog.IntegrationTests/
├── frontend/                SPA en React + Vite + TypeScript
├── docker/                  Dockerfiles y configuración de Nginx
├── docker-compose.yml
├── .env.example
├── .github/workflows/ci.yml
└── docs/                    SRS, esta descripción de arquitectura
```

Pipeline (R17NF): en cada push y pull request compila y prueba el back (unitarias e integración con Testcontainers), verifica el estilo con `dotnet format --verify-no-changes`, revisa dependencias vulnerables, compila la SPA con su verificación de estilo, ejecuta sus pruebas y `npm audit`, y construye las imágenes Docker.

## 5. Correspondencias

| Elemento | Vista lógica | Vista de despliegue | Requisitos |
|---|---|---|---|
| Controladores y autenticación | Catalog.Api | Servicio `api` | R01F–R13F, R28F, R05NF |
| Casos de uso y DTOs | Catalog.Application | Servicio `api` | R07NF, R12NF |
| Entidades y reglas | Catalog.Domain | Servicio `api` | R13NF |
| Persistencia, migraciones, COPY | Catalog.Infrastructure | Servicios `api` y `migrate` | R15NF, R23NF, R01I–R03I |
| Proceso de fondo de cargas | Catalog.Infrastructure | Servicio `api` (cada réplica) | R05F, R26NF |
| SPA | `frontend/` | Servicio `web` | R14F–R21F, R45F, R78F |
| Entrada única y límite de tasa | — | Servicio `web` (Nginx) | R03NF, R40NF |

Reglas de correspondencia:

- Todo componente de la vista lógica se despliega dentro del servicio `api`, salvo la SPA.
- Toda tabla de la vista de información tiene su configuración en Catalog.Infrastructure y su entidad en Catalog.Domain.
- Toda operación de la tabla de acceso de la vista de seguridad corresponde a un endpoint del SRS.

## 6. Decisiones de arquitectura

| ID | Decisión | Alternativas descartadas | Justificación | Trazas |
|---|---|---|---|---|
| AD-01 | Arquitectura limpia con un proyecto por capa | Un solo proyecto con carpetas; cortes verticales | El enunciado la exige y el compilador vigila las dependencias | R13NF |
| AD-02 | .NET 10 LTS, EF Core 10 y Npgsql 10, fijados con `global.json` | .NET 8; .NET 9, sin soporte desde noviembre de 2026 | Versión con soporte largo y misma línea de versiones en todo el stack | R18NF |
| AD-03 | PostgreSQL | MySQL | COPY para inserción masiva, `SKIP LOCKED`, índices de trigramas | R01NF, R10F, R26NF |
| AD-04 | Esquema idéntico al modelo; reglas más estrictas en la API | Volver obligatorias columnas opcionales del modelo | Respeta el enunciado y permite cambiar una regla sin migrar | S-15, S-19 |
| AD-05 | Carga masiva asíncrona: tabla como cola, `SKIP LOCKED`, lotes con COPY y una transacción por lote | Síncrona; cola en memoria; broker externo | Responde sin depender del volumen, no pierde cargas registradas, reparte trabajo entre réplicas y no agrega infraestructura | S-18, R05F, R23NF, R26NF |
| AD-06 | Nginx como entrada única con balanceo y límite de tasa | Exponer la API directamente; límite de tasa en cada réplica | Un solo origen, límite global y escalado sin cambiar la API | R03NF, R40NF, R37NF |
| AD-07 | JWT sin estado y protección por defecto | Sesiones en servidor; marcar endpoint por endpoint | Cualquier réplica valida el token; un olvido no deja un endpoint abierto | R04NF, R05NF |
| AD-08 | Caché en memoria por réplica con expiración de 30 s | Caché distribuida (Redis) | Basta para la entrega 1; el dato viejo dura como máximo 30 s | R36NF |
| AD-09 | Migraciones en un servicio de una sola ejecución | Migrar al arrancar cada réplica | Evita que las réplicas compitan por crear el esquema | R15NF |
| AD-10 | Pruebas unitarias con Moq; integración con Testcontainers | Proveedor InMemory de EF Core | Prueba contra el mismo motor que producción | R16NF, R20NF |
| AD-11 | Imágenes como URL a archivos estáticos | Binarios en la base de datos | El navegador las guarda en caché y Nginx las sirve sin pasar por la API | S-04 |
| AD-12 | Llaves sustitutas enteras | Código de 5 letras en clientes | Nadie inventa códigos y la llave no cambia con el nombre | S-22 |
| AD-13 | Auditoría en la misma transacción que la operación, escrita por la capa de aplicación; si la operación falla, el evento de fallo se guarda aparte | Interceptor de `SaveChanges`; disparadores en la base | El evento conoce al usuario y el motivo, y no hay operación sin evento | R22F, R29NF |
| AD-14 | La API usa un usuario de base de datos sin UPDATE ni DELETE sobre la auditoría; `migrate` es el dueño y lo crea | Un solo usuario; disparador que rechace cambios | El dueño de la tabla podría quitar el disparador | R28NF |
| AD-15 | La carga lee los productos por un puerto de fuente de datos (generador y CSV); el archivo se guarda en un volumen que comparten las réplicas y la exportación se transmite en flujo, sin búfer en Nginx | Condicionales por formato en el proceso de carga; guardar el archivo en la base; armar el CSV en memoria | Un formato nuevo es un adaptador nuevo, cualquier réplica puede retomar la importación y la memoria no depende de la cantidad de registros | R34F, R35F, R24NF, R27NF, R34NF |

## 7. Asuntos abiertos, riesgos y evolución

| ID | Asunto | Tratamiento |
|---|---|---|
| AA-01 | Conexiones a PostgreSQL con varias réplicas: réplicas × tamaño del pool no debe superar `max_connections` (100 por defecto en PostgreSQL; el pool de Npgsql también admite 100 por defecto) | Por decidir: tamaño máximo del pool por réplica como valor configurable |
| AA-02 | Una carga interrumpida por una caída queda En proceso | Resuelto en la fase 2: al vencer el arrendamiento otra réplica (o la misma) la retoma; la semilla regenera los lotes pendientes iguales y la posición única impide duplicados |
| AA-03 | PostgreSQL es una sola instancia | Aceptado en local; en la nube, base de datos administrada con réplicas de lectura |
| AA-04 | La caché es por réplica | Aceptado (AD-08); en la nube, Redis compartido |

Evolución a la nube (descrita en el README, no implementada): imágenes en un registro de contenedores; la API en un servicio de contenedores con autoescalado detrás de un balanceador administrado; PostgreSQL administrado; Redis para caché; almacenamiento de objetos para imágenes y archivos CSV.

## 8. Referencias

1. ISO/IEC/IEEE 42010:2022, *Software, systems and enterprise — Architecture description*.
2. ISO/IEC 25010:2023, *Systems and software engineering — SQuaRE — Product quality model*.
3. RFC 9457, *Problem Details for HTTP APIs*, 2023.
4. SRS v0.5 de este proyecto (`docs/SRS.md`).
