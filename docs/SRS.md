# Documento de Requisitos del Sistema (SRS)

**Proyecto:** API REST de Productos y Categorías con SPA en React  
**Contexto:** Prueba técnica Desarrollador II — Asisya  
**Versión del documento:** 1.6  
**Autor:** Andrés Felipe Garzón Barreto (Ingeniero de software)  
**Fecha de entrega:** 14 de diciembre de 2026

> Versión en Markdown del SRS en Word. Mismo contenido, generado de la misma fuente. La estructura sigue la ISO/IEC/IEEE 12207 y las prácticas de la ISO/IEC/IEEE 29148.

## Historial de cambios

| Versión | Fecha | Cambio |
|---|---|---|
| 0.1 | 11/12/2026 | Versión inicial: actores, objetivos y requisitos funcionales, no funcionales y de información. |
| 0.2 | 11/12/2026 | Revisión de cobertura contra el enunciado (Anexo B) y origen de cada requisito (Anexo A). Se agregan: auditoría (quién, qué, cuándo, dónde y por qué); carga masiva por lotes con seguimiento, cancelación, reintento, reversión y recuperación ante caídas; importación CSV y exportación; ordenamiento; CRUD de categorías; concurrencia optimista; robustez, caché, CORS y límite de tasa; ejecución local; rutas descriptivas con alias; pantallas de la SPA para todas las funciones. Se corrigen R04F, R01NF, R02NF y R03NF, y las metas sin base pasan a supuestos explícitos. |
| 0.3 | 12/12/2026 | Se separa el alcance en entrega 1 (lo que exige el enunciado y extras de bajo costo) y fase 2 (flujo de ventas con todas las tablas del modelo, auditoría y control de cargas). La generación masiva de la entrega 1 pasa a ser síncrona. Se dividen las pruebas unitarias (R12NF, Alta) y la cobertura (R41NF, Media). Se agregan supuestos sobre CategoryID, índices del modelo, entregas y generación síncrona, y filas faltantes en la cobertura del enunciado. |
| 0.4 | 12/12/2026 | Se especifica el flujo de ventas de la fase 2 con todas las tablas del modelo (proveedores, clientes, empleados, transportadoras, órdenes y detalle): historias HU-14 a HU-20, requisitos R54F a R77F, R42NF a R44NF y R11I a R18I, modelo de dominio completo y diagramas de casos de uso de ventas y de estados de la orden. Se aclara el nivel de privilegios del cliente. Se agregan R45NF (aislamiento de registros fallidos dentro de un lote) y R46NF (trazabilidad de las interrupciones). La entrega 1 respeta el modelo completo de Products: crea la columna SupplierID y la tabla Suppliers (R11I, R17I); se corrige S-03. |
| 0.5 | 12/12/2026 | El esquema conserva todas las columnas y la nulabilidad del modelo (S-19); las reglas más estrictas pasan a la API (S-15, S-23, R03I) y se completan proveedores, clientes, empleados y órdenes. La generación masiva de la entrega 1 es asíncrona en su versión básica (S-18, R05F, R06F, R09I, R26NF, R28F, R78F). Se precisan la imagen de las categorías (S-04, R02F), los nombres generados (R05I), los índices repetidos del modelo (S-16) y el tipo de CustomerID (S-22). El negocio es un proveedor de tecnología para empresas: se eliminan S-25 y R18I. La pantalla para crear y listar categorías pasa a la entrega 1 (R45F); editarlas y eliminarlas desde la SPA es R79F. S-17 se reformula como ciclo incremental. Producto y Categoría siguen las longitudes y la nulabilidad del modelo (ED-01, ED-02, R01I, R02I), y BulkLoadId pasa a la entrega 1 para contar los productos de cada carga. Se corrige la nulabilidad de ED-01: UnitPrice, UnitsInStock, UnitsOnOrder, ReorderLevel y Discontinued son opcionales en la base de datos, como en el modelo (solo ProductName está en negrita), con 0 o falso por defecto; se ajustan el criterio de R01I, la descripción de R04F (solo nombre y categoría obligatorios) y S-19. R08NF admite User Secrets en desarrollo, además de las variables de entorno. |
| 0.6 | 12/12/2026 | Se fija el contrato de los parámetros de `GET /products` (nombres, tipos, valores por defecto y forma de la respuesta), que consumen la API y la SPA (R07F–R10F, R36F). Antes lo había decidido el diseño del bloque 05. |
| 0.7 | 12/12/2026 | Se fija el contrato de las cargas masivas (cuerpo, respuesta, códigos y valores de estado) y se aclara que en la entrega 1 Fallida incluye cargas con lotes confirmados (R05F, R28F, R09I). |
| 0.8 | 12/12/2026 | Se aclara que el arranque con Docker Compose tiene un único paso previo, copiar `.env.example` a `.env`, porque los secretos no se versionan (R14NF, R08NF). |
| 0.9 | 12/12/2026 | La carga por lotes debe ser al menos 5 veces (antes 10) más rápida que la inserción uno por uno: en el runner de integración continua la razón medida no alcanzaba 10 (R01NF). |
| 1.0 | 13/12/2026 | La carga masiva guarda su destino (Target: Productos u Ordenes) para que la generación de ventas reutilice cola, seguimiento y errores; se consulta en `GET /products/bulk-loads/{id}` (R71F, ED-05). |
| 1.1 | 13/12/2026 | El motivo de R25F y R26F viaja en el parámetro `reason` de la consulta (hasta 200 caracteres), y CreatedBy y CreatedAt admiten vacío en los productos anteriores a la fase 2 (ED-01). |
| 1.2 | 13/12/2026 | Contrato de la concurrencia optimista: productos y categorías devuelven `version`; los PUT la exigen en el cuerpo (400 si falta) y, si está desactualizada, responden 409 con `type` `urn:catalog:stale-data`. `Cache-Control: no-cache` con token lee sin caché (R39F, R51F, ED-02). |
| 1.3 | 13/12/2026 | Control de las cargas: contrato de listar, cancelar, reintentar y deshacer; estados Parcial, Cancelada y Deshecha; un lote fallido ya no detiene la carga; ED-05 guarda los lotes confirmados (DoneBatches) y la auditoría suma la acción Reanudar. |
| 1.4 | 13/12/2026 | Contrato del CSV de importación y exportación: campo `file`, columnas, formato, errores por línea y tope de 100 MB (R34F, R35F). |
| 1.5 | 13/12/2026 | Los productos generados tienen precios en pesos colombianos: de 100.000 a 99.999.999, sin centavos (antes de 1,00 a 10.000,00). |
| 1.6 | 13/12/2026 | Datos de ejemplo de clientes y proveedores (S-25); la SPA muestra el máximo por carga (R46F), la foto de la categoría al editar (R20F) y los precios en pesos sin centavos (R18F). |

## 1. Introducción

**Propósito.** Especificar los requisitos funcionales, no funcionales y de información de la API REST de Productos y Categorías y de la SPA que la consume, para que desarrollo y evaluación compartan qué se construye y cómo se comprueba.

**Alcance.** La API expone productos y categorías a clientes y procesos internos; la SPA en React es la herramienta del administrador. Incluye autenticación JWT, CRUD de productos, generación masiva de 100.000 productos, listado con paginación, filtros, búsqueda y ordenamiento, y detalle con la imagen de la categoría. La auditoría, el control de cargas, la importación y exportación CSV y el flujo de ventas con todas las tablas del modelo son de la fase 2.

**Fuera de alcance:** gestión de usuarios y roles, servicios de nube (solo se describen en el README) y formatos de importación distintos de CSV.

## 2. Descripción global

### 2.1 Actores

| ID | Actor | Descripción |
|---|---|---|
| A1 | Cliente / proceso consumidor | Aplicación externa, proceso interno o persona que consulta productos y categorías directamente por la API, sin iniciar sesión. Solo realiza operaciones de lectura y no usa la SPA, cuyas pantallas exigen sesión (R17F). |
| A2 | Administrador | Único usuario autenticado, con acceso total: gestiona productos y categorías, lanza y controla cargas masivas, exporta el catálogo y consulta la auditoría, desde la SPA o la API. |

### 2.2 Objetivos

| ID | Objetivo |
|---|---|
| OBJ-01 | Exponer la información de productos y categorías mediante una API REST. |
| OBJ-02 | Permitir crear, consultar, actualizar y eliminar productos y categorías. |
| OBJ-03 | Cargar 100.000 productos de forma eficiente. |
| OBJ-04 | Proteger el sistema con autenticación JWT en las operaciones críticas y mitigar los riesgos de seguridad aplicables (OWASP). |
| OBJ-05 | Ofrecer una SPA desde la que el administrador opere el sistema. |
| OBJ-06 | Permitir el escalado horizontal y un despliegue repetible, con calidad verificable mediante pruebas e integración continua. |
| OBJ-07 | Mantener la trazabilidad de las operaciones: quién hizo qué, cuándo, desde dónde y por qué. |
| OBJ-08 | Controlar las cargas masivas (seguimiento, cancelación, reintento y reversión) sin perder ni duplicar datos ante fallos. |
| OBJ-09 | Registrar el flujo de ventas del modelo: quién compra, quién vende, quién envía y qué se vendió, con existencias consistentes. |

### 2.3 Historias de usuario

| ID | Actor | Historia |
|---|---|---|
| HU-01 | A2 | Como administrador, quiero iniciar y cerrar sesión con usuario y contraseña, para acceder a las operaciones protegidas. |
| HU-02 | A2 | Como administrador, quiero crear, editar y eliminar categorías, para clasificar los productos. |
| HU-03 | A2 | Como administrador, quiero crear un producto, para agregarlo al catálogo. |
| HU-04 | A2 | Como administrador, quiero generar productos aleatorios en forma masiva, para poblar el catálogo con 100.000 registros. |
| HU-05 | A1, A2 | Como cliente o proceso consumidor (por la API, sin sesión) o como administrador (desde la SPA, con sesión), quiero listar, filtrar, buscar y ordenar productos con paginación, para encontrar la información que necesito. |
| HU-06 | A1, A2 | Como cliente o proceso consumidor (por la API, sin sesión) o como administrador (desde la SPA, con sesión), quiero consultar el detalle de un producto con la imagen de su categoría, para conocer sus características. |
| HU-07 | A2 | Como administrador, quiero actualizar un producto, para corregir su información. |
| HU-08 | A2 | Como administrador, quiero eliminar un producto indicando el motivo, para retirarlo del catálogo dejando constancia. |
| HU-09 | A2 | Como administrador, quiero seguir el avance de una carga masiva y ver sus errores, para saber qué falló y por qué. |
| HU-10 | A2 | Como administrador, quiero cancelar, reintentar o deshacer una carga, para controlarla sin perder ni duplicar datos. |
| HU-11 | A2 | Como administrador, quiero consultar quién hizo qué, cuándo, desde dónde y por qué, para responder por cada cambio del catálogo. |
| HU-12 | A2 | Como administrador, quiero importar productos desde un archivo CSV, para cargar datos reales además de los generados. |
| HU-13 | A2 | Como administrador, quiero descargar los productos en un archivo CSV, para obtener el catálogo completo sin bloquear el sistema. |
| HU-14 | A2 | Como administrador, quiero gestionar proveedores y asignarlos a los productos, para saber quién surte cada producto. |
| HU-15 | A2 | Como administrador, quiero gestionar clientes, para registrar a quién se le vende. |
| HU-16 | A2 | Como administrador, quiero registrar una orden de compra con su cliente, su vendedor y sus productos, para vender descontando existencias. |
| HU-17 | A2 | Como administrador, quiero despachar o cancelar una orden, para seguir su ciclo de vida. |
| HU-18 | A2 | Como administrador, quiero consultar las órdenes y su detalle, para revisar las ventas. |
| HU-19 | A2 | Como administrador, quiero ver los productos más vendidos y las ventas por vendedor, para tomar decisiones. |
| HU-20 | A2 | Como administrador, quiero generar ventas aleatorias en masa, para tener datos con que probar los reportes. |

### 2.4 Endpoints

Base: `http://localhost:8080/api` (todo entra por Nginx). Las rutas del enunciado se conservan como alias.

| Método | Ruta | Acceso | Requisitos | Entrega |
|---|---|---|---|---|
| POST | /auth/login | Público | R01F, R23F | 1 |
| GET | /health | Público | R42F | 1 |
| POST | /categories  (alias: POST /Category) | Token | R02F, R40F | 1 |
| GET | /categories | Público | R03F | 1 |
| PUT | /categories/{id} | Token | R37F, R39F | F2 |
| DELETE | /categories/{id} | Token | R38F, R25F | F2 |
| POST | /products | Token | R04F | 1 |
| GET | /products | Público | R07F–R10F, R36F | 1 |
| GET | /products/{id} | Público | R11F | 1 |
| PUT | /products/{id} | Token | R12F, R39F | 1 |
| DELETE | /products/{id} | Token | R13F, R25F | 1 |
| GET | /products/export | Token | R35F | F2 |
| POST | /products/bulk-loads/generate  (alias: POST /Product) | Token | R05F, R06F, R40F | 1 |
| POST | /products/bulk-loads/import | Token | R34F | F2 |
| GET | /products/bulk-loads | Token | R29F | F2 |
| GET | /products/bulk-loads/{id} | Token | R28F | 1 |
| POST | /products/bulk-loads/{id}/cancel | Token | R31F | F2 |
| POST | /products/bulk-loads/{id}/retry | Token | R32F | F2 |
| DELETE | /products/bulk-loads/{id} | Token | R33F, R25F | F2 |
| GET | /audit | Token | R27F | F2 |
| POST | /suppliers | Token | R54F | F2 |
| GET | /suppliers | Token | R55F | F2 |
| PUT | /suppliers/{id} | Token | R56F | F2 |
| POST | /customers | Token | R59F | F2 |
| GET | /customers | Token | R60F | F2 |
| PUT | /customers/{id} | Token | R61F | F2 |
| GET | /employees | Token | R62F | F2 |
| GET | /shippers | Token | R63F | F2 |
| POST | /orders | Token | R64F, R42NF, R43NF | F2 |
| GET | /orders | Token | R65F | F2 |
| GET | /orders/{id} | Token | R66F | F2 |
| POST | /orders/{id}/ship | Token | R67F | F2 |
| POST | /orders/{id}/cancel | Token | R68F, R42NF | F2 |
| POST | /orders/bulk-loads/generate | Token | R71F | F2 |
| GET | /reports/top-products | Token | R69F, R44NF | F2 |
| GET | /reports/sales-by-employee | Token | R70F, R44NF | F2 |

### 2.5 Software

| Producto | Descripción | Versión | Propósito |
|---|---|---|---|
| .NET SDK y ASP.NET Core | Plataforma de desarrollo y ejecución del back (C#). | 7 o superior (se usa 10 LTS) | Implementar la API REST. |
| Entity Framework Core y Npgsql | Acceso a datos y proveedor para PostgreSQL. | Compatible con la versión de .NET | Persistencia y carga por lotes. |
| PostgreSQL | Motor de base de datos relacional (forma parte del sistema). | 14 o superior | Almacenar productos, categorías, cargas, auditoría y usuario. |
| React | Biblioteca para construir la SPA. | 18 o superior | Interfaz web. |
| Node.js | Entorno de ejecución para compilar la SPA. | 20 LTS o superior | Construcción del front. |
| Nginx | Servidor web y balanceador de carga. | Vigente | Servir la SPA y repartir peticiones entre réplicas. |
| Docker y Docker Compose | Contenedores y orquestación local (Docker Desktop con WSL2 en Windows). | Compose v2; 4 GB de RAM asignados | Empaquetar y ejecutar el sistema. |
| Herramientas de prueba | xUnit, Moq, Testcontainers y k6. | Vigentes | Pruebas unitarias, de integración y de carga. |
| GitHub y GitHub Actions | Repositorio público y servicio de integración continua. | No aplica | Entrega y verificación automática. |
| Navegador web | Chrome, Firefox o Edge en versiones vigentes. | Vigente | Usar la SPA y la documentación de la API. |

### 2.6 Modelo de dominio

Del modelo Northwind del enunciado (ocho tablas), la entrega 1 usa Products y Categories completas, incluida la tabla Suppliers a la que apunta SupplierID (sin endpoints); la fase 2 agrega el flujo de ventas (ED-07 a ED-12) y el control de cargas y auditoría. Índices y restricciones del modelo: `ProductName` (I3) y `CategoryId` (I1, I2) indexados, `CategoryName` único (U1).

```mermaid
classDiagram
    class Category {
      int CategoryId
      string CategoryName
      string? Description
      string? Picture
    }
    class Product {
      int ProductId
      string ProductName
      int? CategoryId
      string? QuantityPerUnit
      decimal? UnitPrice
      short? UnitsInStock
      short? UnitsOnOrder
      short? ReorderLevel
      bool? Discontinued
      int? SupplierId
      int? BulkLoadId
    }
    class User {
      int UserId
      string UserName
      string PasswordHash
    }
    class BulkLoad {
      int BulkLoadId
      int RequestedBy
      int Requested
      int ConfirmedBatches
      string Status
    }
    class BulkLoadError {
      <<fase 2>>
    }
    class AuditEntry {
      <<fase 2>>
    }
    class Supplier {
      int SupplierId
      string CompanyName
    }
    class Customer {
      <<fase 2>>
      int CustomerId
      string CompanyName
    }
    class Employee {
      <<fase 2>>
      int EmployeeId
      int ReportsTo
    }
    class Shipper {
      <<fase 2>>
      int ShipperId
      string CompanyName
    }
    class Order {
      <<fase 2>>
      int OrderId
      int CustomerId
      int EmployeeId
      int ShipVia
      string Status
    }
    class OrderDetail {
      <<fase 2>>
      int OrderId
      int ProductId
      decimal UnitPrice
      short Quantity
      decimal Discount
    }
    Category "1" --> "0..*" Product : clasifica
    Supplier "0..1" --> "0..*" Product : surte
    Product "1" --> "0..*" OrderDetail : se vende en
    Order "1" --> "1..*" OrderDetail : contiene
    Customer "1" --> "0..*" Order : compra
    Employee "1" --> "0..*" Order : vende
    Shipper "0..1" --> "0..*" Order : envía
    Employee "0..1" --> "0..*" Employee : reporta a
    User "1" --> "0..*" BulkLoad : solicita
    BulkLoad "0..1" --> "0..*" Product : crea
    BulkLoad "1" --> "0..*" BulkLoadError : registra
    User "1" --> "0..*" AuditEntry : realiza
```

#### ED-01 — Producto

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
| BulkLoadId | int? | Carga masiva que lo creó; vacío si se creó individualmente. Permite contar los productos de cada carga. |
| CreatedBy | int? | Usuario que lo creó; vacío en los productos anteriores a la fase 2. |
| CreatedAt | datetime? | Fecha y hora de creación, en UTC; vacía en los productos anteriores a la fase 2. |
| UpdatedBy | int? | Usuario de la última modificación; vacío si no se ha modificado (fase 2). |
| UpdatedAt | datetime? | Fecha y hora de la última modificación, en UTC (fase 2). |
| LoadPosition | int? | Posición dentro de la carga; única junto con BulkLoadId (fase 2). |
| Version | uint | Versión para la concurrencia optimista (columna de sistema xmin de PostgreSQL) (fase 2). |

**Objetivo:** Representar los productos que se consultan, se gestionan y se cargan de forma masiva.

#### ED-02 — Categoría

Agrupación de productos. Existe para clasificar el catálogo y mostrar la imagen de la categoría en el detalle del producto.

| Atributo | Tipo | Descripción |
|---|---|---|
| CategoryId | int | Identificador único, generado por la base de datos. |
| CategoryName | string | Nombre único de la categoría; obligatorio, hasta 15 caracteres (restricción U1 del modelo). |
| Description | string? | Descripción de la categoría; opcional, sin límite de longitud. |
| Picture | string? | Dirección URL de la imagen de la categoría; opcional, hasta 500 caracteres (S-04). |
| Version | uint | Versión para la concurrencia optimista (columna de sistema xmin de PostgreSQL) (fase 2). |

**Objetivo:** Clasificar los productos; se crean al menos SERVIDORES y CLOUD.

#### ED-03 — Usuario (administrador)

Persona autorizada a operar el sistema. Existe para autenticar y emitir el token JWT.

| Atributo | Tipo | Descripción |
|---|---|---|
| UserId | int | Identificador único, generado por la base de datos. |
| UserName | string | Nombre de usuario único; obligatorio, hasta 50 caracteres. |
| PasswordHash | string | Hash con sal de la contraseña; nunca la contraseña en claro. |

**Objetivo:** Soportar el inicio de sesión del administrador.

#### ED-04 — Registro de auditoría

Evento que deja constancia de una operación. Existe para responder quién hizo qué, cuándo, desde dónde y por qué.

| Atributo | Tipo | Descripción |
|---|---|---|
| AuditId | long | Identificador único, generado por la base de datos. |
| UserId | int? | Usuario que realizó la acción; vacío en un inicio de sesión fallido. |
| UserName | string | Nombre de usuario usado. |
| Action | string | Acción: Crear, Actualizar, Eliminar, Generar, Importar, Cancelar, Reintentar, Deshacer, Reanudar o IniciarSesión. |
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

**Objetivo:** Dar trazabilidad y no repudio, a nivel de cuenta, a las operaciones.

#### ED-05 — Carga masiva

Proceso que genera o importa productos por lotes en segundo plano. Existe para seguir su avance y, en la fase 2, cancelarla, reintentarla, deshacerla y reanudarla.

| Atributo | Tipo | Descripción |
|---|---|---|
| BulkLoadId | int | Identificador único, generado por la base de datos. |
| RequestedBy | int | Usuario que la solicitó. |
| RequestedAt | datetime | Fecha y hora de la solicitud, en UTC. |
| SourceIp | string | IP desde la que se solicitó (fase 2). |
| Source | string | Origen de los datos: Generador; en la fase 2, también CSV. |
| Target | string | Qué genera la carga: Productos u Ordenes (fase 2). |
| FilePath | string? | Ruta del archivo en el volumen local; solo para CSV (fase 2). |
| Requested | int | Cantidad de productos solicitada (en la fase 2, también filas del archivo). |
| BatchSize | int | Tamaño de lote usado. |
| Seed | int? | Semilla del generador, para regenerar un lote igual al reanudar (fase 2). |
| TotalBatches | int | Cantidad total de lotes. |
| ConfirmedBatches | int | Lotes confirmados. |
| DoneBatches | int[] | Números de los lotes confirmados, para reintentar o reanudar solo los que faltan (fase 2). |
| Inserted | int | Productos insertados. |
| Failed | int | Registros fallidos (fase 2). |
| Status | string | Estado según la figura de estados de la carga; en la entrega 1: Pendiente, En proceso, Completada o Fallida. |
| CancelRequested | bool | Indica que se pidió cancelar (fase 2). |
| ProcessedBy | string? | Réplica que la procesa. |
| LeaseUntil | datetime? | Hasta cuándo la réplica tiene asignada la carga (fase 2). |
| StartedAt | datetime? | Inicio del procesamiento, en UTC. |
| FinishedAt | datetime? | Fin del procesamiento, en UTC. |
| ResumeCount | int | Veces que la carga se reanudó tras una caída; cada reanudación queda en la auditoría con el lote interrumpido y su rango de filas (fase 2). |

**Objetivo:** Controlar las cargas masivas sin perder ni duplicar datos.

#### ED-06 — Error de carga

Registro que falló dentro de una carga. Existe para saber cuál falló y por qué.

| Atributo | Tipo | Descripción |
|---|---|---|
| ErrorId | long | Identificador único, generado por la base de datos. |
| BulkLoadId | int | Carga a la que pertenece. |
| Position | int | Posición absoluta del registro en la carga; en un CSV, el número de línea del archivo. |
| BatchNumber | int | Lote al que pertenece el registro. |
| Field | string? | Campo con el error; vacío si el error es del lote completo. |
| Code | string | Código del error. |
| Message | string | Descripción del error. |

**Objetivo:** Responder cuál registro falló y por qué.

#### ED-07 — Proveedor

Empresa que surte productos a la tienda. Existe para saber quién provee cada producto. La entrega 1 crea la tabla; su gestión es de la fase 2.

| Atributo | Tipo | Descripción |
|---|---|---|
| SupplierId | int | Identificador único, generado por la base de datos. |
| CompanyName | string | Nombre de la empresa; obligatorio, hasta 40 caracteres (índice I1 del modelo). |
| ContactName | string? | Nombre del contacto; hasta 30 caracteres. |
| ContactTitle | string? | Cargo del contacto; hasta 30 caracteres. |
| Address | string? | Dirección; hasta 60 caracteres. |
| City | string? | Ciudad; hasta 15 caracteres. |
| Region | string? | Región o departamento; hasta 15 caracteres. |
| PostalCode | string? | Código postal; hasta 10 caracteres (índice I2 del modelo). |
| Country | string? | País; hasta 15 caracteres. |
| Phone | string? | Teléfono; hasta 24 caracteres. |
| Fax | string? | Fax; hasta 24 caracteres. |
| HomePage | string? | Página web. |

**Objetivo:** Relacionar productos con su proveedor.

#### ED-08 — Cliente (fase 2)

Empresa o persona que compra. Existe para registrar a quién se le vende.

| Atributo | Tipo | Descripción |
|---|---|---|
| CustomerId | int | Identificador único, generado por la base de datos (S-22). |
| CompanyName | string | Nombre de la empresa o de la persona; obligatorio, hasta 40 caracteres (índice I2 del modelo). |
| ContactName | string? | Nombre del contacto; hasta 30 caracteres. |
| ContactTitle | string? | Cargo del contacto; hasta 30 caracteres. |
| Address | string? | Dirección; hasta 60 caracteres. |
| City | string? | Ciudad; hasta 15 caracteres (índice I1 del modelo). |
| Region | string? | Región o departamento; hasta 15 caracteres (índice I4 del modelo). |
| PostalCode | string? | Código postal; hasta 10 caracteres (índice I3 del modelo). |
| Country | string? | País; hasta 15 caracteres. |
| Phone | string? | Teléfono; hasta 24 caracteres. |
| Fax | string? | Fax; hasta 24 caracteres. |

**Objetivo:** Identificar al comprador de cada orden.

#### ED-09 — Empleado (fase 2)

Persona que vende. Existe para saber quién registró cada venta y a quién reporta.

| Atributo | Tipo | Descripción |
|---|---|---|
| EmployeeId | int | Identificador único. |
| LastName | string | Apellidos; obligatorio, hasta 20 caracteres (índice I1 del modelo). |
| FirstName | string | Nombres; obligatorio, hasta 10 caracteres. |
| Title | string? | Cargo (por ejemplo, Jefe de ventas o Vendedor); hasta 30 caracteres. |
| TitleOfCourtesy | string? | Tratamiento (Sr., Sra., Dr.); hasta 25 caracteres. |
| BirthDate | date? | Fecha de nacimiento. |
| HireDate | date? | Fecha de ingreso. |
| Address | string? | Dirección; hasta 60 caracteres. |
| City | string? | Ciudad; hasta 15 caracteres. |
| Region | string? | Región o departamento; hasta 15 caracteres. |
| PostalCode | string? | Código postal; hasta 10 caracteres (índice I2 del modelo). |
| Country | string? | País; hasta 15 caracteres. |
| HomePhone | string? | Teléfono de la casa; hasta 24 caracteres. |
| Extension | string? | Extensión; hasta 4 caracteres. |
| Photo | string? | Dirección URL de la foto (S-04). |
| Notes | string? | Notas. |
| ReportsTo | int? | Jefe del empleado (relación con la misma tabla). |

**Objetivo:** Identificar al vendedor de cada orden y su jerarquía.

#### ED-10 — Transportadora (fase 2)

Empresa que envía las órdenes. Existe para registrar quién despacha.

| Atributo | Tipo | Descripción |
|---|---|---|
| ShipperId | int | Identificador único. |
| CompanyName | string | Nombre de la empresa; obligatorio. |
| Phone | string? | Teléfono. |

**Objetivo:** Asignar quién envía cada orden.

#### ED-11 — Orden de compra (fase 2)

Venta registrada. Existe para seguir quién compró, quién vendió, cómo se envió y en qué estado está.

| Atributo | Tipo | Descripción |
|---|---|---|
| OrderId | int | Identificador único. |
| CustomerId | int? | Cliente que compra; opcional en el esquema, como en el modelo, y obligatorio en la API (S-23). |
| EmployeeId | int? | Vendedor; opcional en el esquema, como en el modelo, y obligatorio en la API (S-23). |
| OrderDate | datetime | Fecha y hora de la orden, en UTC. |
| RequiredDate | datetime? | Fecha en que el cliente necesita el pedido. |
| ShippedDate | datetime? | Fecha de envío; se asigna al despachar. |
| ShipVia | int? | Transportadora; se asigna al despachar. |
| Freight | decimal | Valor del flete; mayor o igual a 0. |
| ShipName | string? | Nombre de quien recibe. |
| ShipAddress | string? | Dirección de envío; hasta 60 caracteres. |
| ShipCity | string? | Ciudad de envío; hasta 15 caracteres. |
| ShipRegion | string? | Región de envío; hasta 15 caracteres. |
| ShipPostalCode | string? | Código postal de envío; hasta 10 caracteres (índice I8 del modelo). |
| ShipCountry | string? | País de envío; hasta 15 caracteres. |
| Status | string | Pendiente, Despachada o Cancelada (agregado al modelo, S-24). |

**Objetivo:** Registrar cada venta y su ciclo de vida.

#### ED-12 — Detalle de la orden (fase 2)

Línea de una orden. Existe para saber qué producto se vendió, en qué cantidad y a qué precio.

| Atributo | Tipo | Descripción |
|---|---|---|
| OrderId | int | Orden a la que pertenece; parte de la llave. |
| ProductId | int | Producto vendido; parte de la llave. |
| UnitPrice | decimal | Precio unitario al momento de la venta (precio histórico). |
| Quantity | short | Cantidad vendida; mayor que 0. |
| Discount | decimal | Descuento entre 0 y 1. |

**Objetivo:** Registrar las líneas de cada venta con su precio histórico.

#### Estados de una carga masiva (fase 2)

```mermaid
stateDiagram-v2
    [*] --> Pendiente : solicitar
    Pendiente --> EnProceso : tomar (réplica)
    Pendiente --> Cancelada : cancelar
    EnProceso --> Completada : todos los lotes OK
    EnProceso --> Parcial : algún lote falló
    EnProceso --> Fallida : ningún lote OK
    EnProceso --> Cancelada : cancelar
    Parcial --> EnProceso : reintentar
    Fallida --> EnProceso : reintentar
    Completada --> Deshecha : deshacer
    Parcial --> Deshecha : deshacer
    Fallida --> Deshecha : deshacer
    Cancelada --> Deshecha : deshacer
```

#### Estados de una orden de compra (fase 2)

```mermaid
stateDiagram-v2
    [*] --> Pendiente : registrar (descuenta existencias)
    Pendiente --> Despachada : despachar (transportadora y fecha)
    Pendiente --> Cancelada : cancelar (devuelve existencias)
```

### 2.7 Supuestos

| ID | Supuesto | Base | Si resulta falso |
|---|---|---|---|
| S-01 | Solo la lectura de productos y categorías es pública; todo lo demás (escrituras, cargas, exportación y auditoría) exige token. | El enunciado pide asegurar los endpoints críticos (§5) y exponer el catálogo a clientes y procesos (introducción). | Se protegen también las lecturas; es un cambio de configuración de las rutas. |
| S-02 | Existe un único administrador, sembrado al inicializar la base de datos; no hay gestión de usuarios ni roles. | El enunciado no pide usuarios ni roles, y crear usuarios exigiría a alguien con permisos para hacerlo. | Gestión de usuarios y roles (requisito futuro). Limitación: la auditoría atribuye cada acción a la cuenta, no a una persona. |
| S-03 | Del modelo del enunciado, la entrega 1 implementa Products y Categories completas, incluida la columna SupplierID y la tabla Suppliers a la que apunta; los endpoints de proveedores y el resto de tablas (ventas) son de la fase 2. | El modelo incluye SupplierID como llave foránea opcional (no está en negrita), pero el enunciado solo pide endpoints de productos y categorías. | Se adelantan los endpoints de proveedores sin cambiar el esquema. |
| S-04 | Las imágenes (Categories.Picture y Employees.Photo) se guardan como dirección URL. En la entrega 1, las imágenes de las categorías son archivos estáticos con licencia libre, incluidos en el repositorio y servidos por Nginx (por ejemplo, /img/categorias/servidores.webp). | El modelo no define el tipo de Picture. Una URL evita guardar binarios en la base de datos, deja que el navegador guarde la imagen en caché y que Nginx la sirva sin pasar por la API. | Se agrega la subida de imágenes a un volumen local compartido por las réplicas. |
| S-05 | SERVIDORES y CLOUD se crean antes de generar, y los productos se reparten entre ellas al azar. | El enunciado no define el reparto. | El reparto pasa a ser configurable. |
| S-06 | Escenario de carga: 50 usuarios virtuales durante 60 s sobre 100.000 productos. | No se conoce la demanda real y no hay a quién preguntar. Es la carga que un equipo de desarrollo (2 vCPU, 4 GB) genera y mide de forma repetible; sirve para comparar, no para dimensionar. | Se agregan réplicas (R03NF, R04NF); la arquitectura no cambia. |
| S-07 | Tiempo de respuesta del listado: p95 ≤ 300 ms. | Hasta 1 s el usuario no pierde el hilo [15]; 300 ms deja margen para la red y el dibujo en la SPA. | Se ajusta la meta; las palancas son los índices y la caché. |
| S-08 | Cobertura mínima de pruebas unitarias: 70 % en Dominio y Aplicación. | Meta del equipo; el enunciado no fija una cifra. | Se ajusta el umbral en el pipeline. |
| S-09 | Valores iniciales: lote de 5.000; máximo de 100.000 por carga; tope de 1.000 errores; página máxima de 100; token de 60 min; caché de 30 s. | Valores iniciales del equipo, que se calibran con la medición. | Se cambian por configuración sin recompilar (R35NF). |
| S-10 | La auditoría no se borra en esta versión. | No hay política de retención; borrar evidencia es irreversible y guardarla no. | Política de retención configurable (requisito futuro). |
| S-11 | Los términos de Angular del enunciado (Reactive Forms, AuthGuard, AppRoutingModule) se implementan con sus equivalentes en React. | El enunciado pide React. | No aplica. |
| S-12 | No hay un cliente disponible: las necesidades se toman solo del enunciado y del mensaje de la evaluación. | Prueba técnica sin interlocutor para entrevistas. | Los supuestos se revisan con el interlocutor que aparezca. |
| S-13 | Las rutas principales son descriptivas y en inglés; las del enunciado se conservan como alias. | Legibilidad del contrato; el enunciado usa inglés. | Se invierte: las rutas del enunciado pasan a ser las principales. |
| S-14 | Todo se ejecuta en un equipo local; solo GitHub está fuera de él. | Restricción del entorno del autor. | La estrategia de nube del README se implementa en un entorno real. |
| S-15 | CategoryID es obligatorio en la API al crear o editar un producto; en la base de datos la columna es opcional, como en el modelo. | El enunciado exige asociar los productos generados a SERVIDORES o CLOUD y mostrar la foto de la categoría en el detalle. | Se acepta un producto sin categoría y el detalle muestra «sin categoría». |
| S-16 | Los índices y restricciones salen del modelo del enunciado: ProductName (I3) y CategoryID indexados, CategoryName único (U1) y campos en negrita obligatorios. Donde el modelo repite índices sobre la misma columna (I1 e I2 en CategoryID; I4 e I5 en SupplierID), se crea uno solo. | El diagrama del enunciado los indica con su leyenda (PK, FK, U, I y negrita). Un índice repetido no acelera las consultas y sí hace más lenta cada inserción. | Se ajustan según la medición de R39NF. |
| S-17 | El producto se construye por incrementos: la entrega 1 cubre todo lo que exige el enunciado (prioridad Alta) y extras de bajo costo; la fase 2 cubre el resto, ordenado por prioridad. | Ciclo de vida incremental (ISO/IEC/IEEE 12207): primero lo exigido, completo y probado, antes que todo el alcance a medias. | Se reordena el alcance de cada entrega según la prioridad de los requisitos. |
| S-18 | En la entrega 1 la generación masiva es asíncrona en su versión básica: la solicitud registra la carga y responde de inmediato; un proceso de fondo en cada réplica toma las cargas pendientes de la tabla de cargas, que funciona como cola. Cancelar, reintentar, deshacer y retomar una carga tras una caída son de la fase 2: si la API se detiene durante una carga, los lotes confirmados se conservan y la carga queda En proceso. | Responder de inmediato no depende del volumen: una carga de un millón de registros superaría el tiempo de espera del proxy (60 s por defecto en Nginx) si el cliente esperara la respuesta. Retomar tras una caída exige arrendamiento y semilla, que son de la fase 2. | Se adelanta la recuperación tras una caída (R24NF). |
| S-19 | El esquema conserva todas las tablas y columnas del modelo del enunciado, y su nulabilidad: solo lo que está en negrita es obligatorio en la base de datos (en Products, solo ProductName; las demás columnas son opcionales, con 0 o falso por defecto). Las reglas más estrictas se aplican en la API y se documentan como supuestos (S-15, S-23). Solo se agregan columnas que una función exige (S-24, auditoría y cargas). Los tipos y longitudes, que el modelo no define, toman como referencia el Northwind original con su equivalente en PostgreSQL y .NET (money como decimal con dos decimales, smallint como short), salvo CustomerID (S-22) y las imágenes, que se guardan como URL (S-04). | El modelo es parte del enunciado. Separar el esquema de las reglas permite cambiar una regla sin migrar la base de datos. | Se ajusta el esquema con una migración. |
| S-20 | Empleados y transportadoras son datos sembrados, sin pantallas de gestión. | Se necesitan para registrar órdenes, pero gestionarlos no aporta al flujo de ventas. | Se agrega su CRUD. |
| S-21 | Con una sola cuenta, el vendedor de la orden se elige en el formulario; la auditoría registra la cuenta que la creó. | Hay un único administrador (S-02). | Con gestión de usuarios, cada vendedor inicia sesión con su propia cuenta. |
| S-22 | CustomerID es un entero generado por la base de datos, no el código de 5 letras del Northwind original (por ejemplo, ALFKI). | El modelo del enunciado no define tipos. Una llave generada no obliga a inventar un código único al crear el cliente, no cambia si cambia el nombre de la empresa y es consistente con las demás llaves. | Se cambia a código de 5 caracteres, validando que sea único (409 si se repite). |
| S-23 | CustomerID y EmployeeID son obligatorios en la API al crear una orden; en la base de datos son opcionales, como en el modelo. ShipVia se asigna al despachar. | Toda venta registrada tiene comprador y vendedor. | Se vuelven opcionales en la API. |
| S-24 | Se agrega Status a Orders (Pendiente, Despachada, Cancelada), que el modelo no tiene. | Sin estado no se puede cancelar una orden ni impedir despachar una cancelada. | Se deriva el estado de ShippedDate y se elimina la cancelación. |
| S-25 | Al arrancar con Docker Compose se cargan unos pocos clientes y proveedores ficticios, solo si esas tablas están vacías. | Permite registrar órdenes sin crear antes los datos maestros. | Se quita `Database__SeedSampleData` y las tablas empiezan vacías. |

### 2.8 Dependencias

| ID | Dependencia |
|---|---|
| D-01 | .NET SDK 7 o superior (se usa 10 LTS), PostgreSQL, Node.js y Docker (Docker Desktop con WSL2 en Windows, con al menos 4 GB de RAM asignados) en el equipo de desarrollo y de evaluación. |
| D-02 | Disponibilidad de GitHub y GitHub Actions para el repositorio público y el pipeline. |

### 2.9 Distribución por módulo

| Módulo | Responsabilidad | Requisitos |
|---|---|---|
| Dominio | Entidades Producto, Categoría, Usuario, Carga masiva, Error de carga y Registro de auditoría, con sus reglas. | R13NF, R01I, R02I, R03I, R08I, R11I, R12I, R13I, R14I, R15I, R16I, R17I |
| Aplicación | Casos de uso, servicios, mapeo explícito entre entidades y DTOs, y puertos (interfaces) hacia la infraestructura. | R12NF, R20NF, R34NF, R41NF, R05I |
| Infraestructura | Persistencia en PostgreSQL, migraciones, índices, caché y configuración. | R02NF, R06NF, R15NF, R32NF, R35NF, R36NF, R39NF, R04I |
| API | Controladores REST, DTOs, validación de entrada, formato de errores y documentación OpenAPI. | R02F, R03F, R04F, R07F, R08F, R09F, R10F, R11F, R12F, R13F, R25F, R26F, R35F, R36F, R37F, R38F, R39F, R40F, R41F, R42F, R04NF, R07NF, R31NF, R38NF |
| Seguridad | Autenticación, tokens JWT, contraseñas, secretos, CORS y límite de tasa. | R01F, R05NF, R08NF, R09NF, R30NF, R37NF, R06I |
| Carga masiva | Generación e importación por lotes, seguimiento, cancelación, reintento, reversión y recuperación. | R05F, R06F, R28F, R29F, R30F, R31F, R32F, R33F, R34F, R01NF, R23NF, R24NF, R25NF, R26NF, R27NF, R45NF, R46NF, R09I, R10I |
| Auditoría | Registro y consulta de quién hizo qué, cuándo, desde dónde y por qué. | R22F, R23F, R24F, R27F, R28NF, R29NF, R07I |
| Ventas | Proveedores, clientes, empleados, transportadoras, órdenes de compra y reportes de ventas (fase 2). | R54F, R55F, R56F, R57F, R58F, R59F, R60F, R61F, R62F, R63F, R64F, R65F, R66F, R67F, R68F, R69F, R70F, R71F, R72F, R73F, R42NF, R43NF, R44NF |
| SPA | Aplicación web en React desde la que el administrador opera el sistema. | R14F, R15F, R16F, R17F, R18F, R19F, R20F, R21F, R43F, R44F, R45F, R46F, R47F, R48F, R49F, R50F, R51F, R52F, R53F, R74F, R75F, R76F, R77F, R78F, R79F |
| DevOps | Docker, docker-compose, pipeline de GitHub Actions, README y entrega. | R03NF, R10NF, R11NF, R14NF, R17NF, R19NF, R21NF, R22NF, R40NF |
| Todos | Requisitos que afectan a todo el sistema. | R16NF, R18NF, R33NF |

### 2.10 Entregas

| Entrega | Qué incluye | Requisitos |
|---|---|---|
| Entrega 1 (14 de diciembre de 2026) | Todo lo que exige el enunciado (prioridad Alta) y extras de bajo costo: generación masiva en segundo plano con seguimiento del avance, ordenamiento, OpenAPI, salud, cierre de sesión, escalado con Nginx, caché, índices, errores estándar, límite de tasa y parámetros configurables. | R01F, R02F, R03F, R04F, R05F, R06F, R07F, R08F, R09F, R10F, R11F, R12F, R13F, R14F, R15F, R16F, R17F, R18F, R19F, R20F, R21F, R28F, R36F, R40F, R41F, R42F, R43F, R44F, R45F, R78F, R01NF, R02NF, R03NF, R04NF, R05NF, R06NF, R07NF, R08NF, R09NF, R10NF, R11NF, R12NF, R13NF, R14NF, R15NF, R16NF, R17NF, R18NF, R19NF, R20NF, R21NF, R22NF, R23NF, R26NF, R30NF, R31NF, R32NF, R33NF, R35NF, R36NF, R37NF, R38NF, R39NF, R40NF, R01I, R02I, R03I, R04I, R05I, R06I, R09I, R11I, R17I |
| Fase 2 | Auditoría, control de cargas (errores por registro, cancelación, reintento, reversión y recuperación tras una caída), importación CSV, exportación, CRUD completo de categorías, concurrencia optimista, pantallas adicionales de la SPA y cobertura mínima. Además, el flujo de ventas con todas las tablas del modelo: proveedores, clientes, empleados, transportadoras, órdenes y reportes. | R22F, R23F, R24F, R25F, R26F, R27F, R29F, R30F, R31F, R32F, R33F, R34F, R35F, R37F, R38F, R39F, R46F, R47F, R48F, R49F, R50F, R51F, R52F, R53F, R54F, R55F, R56F, R57F, R58F, R59F, R60F, R61F, R62F, R63F, R64F, R65F, R66F, R67F, R68F, R69F, R70F, R71F, R72F, R73F, R74F, R75F, R76F, R77F, R79F, R24NF, R25NF, R27NF, R28NF, R29NF, R34NF, R41NF, R42NF, R43NF, R44NF, R45NF, R46NF, R07I, R08I, R10I, R12I, R13I, R14I, R15I, R16I |

### 2.11 Requisitos futuros

| Requisito futuro | Descripción |
|---|---|
| Gestión de usuarios y roles | Crear usuarios con roles; permite el no repudio por persona y no solo por cuenta. |
| Importación desde JSON y otros formatos | Nuevos adaptadores del puerto de fuentes de datos (R34NF). |
| Subidas reanudables | Retomar la subida de un archivo grande interrumpida a mitad. |
| Cola y caché distribuidas | Cola durable externa (por ejemplo RabbitMQ) y caché compartida entre réplicas (Redis). |
| Firma asimétrica y auditoría encadenada | Tokens firmados con RS256 y encadenamiento por hash de los eventos para detectar manipulación. |
| Política de retención de la auditoría | Definir cuánto tiempo se conservan los eventos. |
| Avance en tiempo real | Notificar el avance de las cargas con SignalR en lugar de consulta periódica. |
| Paginación por cursor | Mantener el tiempo de respuesta en páginas muy profundas con millones de registros. |
| Observabilidad | Métricas, trazas y registros centralizados. |

## 3. Requisitos específicos

**Prioridades:**

| Prioridad | Significado |
|---|---|
| Alta | Imprescindible: sin este requisito la solución no cumple lo que exige la prueba o no es utilizable. |
| Media | Necesario para completar la funcionalidad, pero la solución puede demostrarse sin él en el corto plazo. |
| Baja | Deseable: aporta calidad o comodidad y puede aplazarse a una versión posterior. |

### 3.1 Requisitos funcionales

#### R01F — Autenticar al administrador

- **Tipo:** Funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** Seguridad
- **Origen:** Enunciado §5 y Frontend · **Objetivo(s):** OBJ-04 · **Historias:** HU-01 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** El sistema debe permitir que el administrador se autentique enviando usuario y contraseña (`POST /auth/login`) y debe responder con un token JWT que tenga tiempo de expiración.
- **Razón:** La prueba exige autenticación basada en JWT (§5) y el front debe obtener el token desde la API.
- **Criterio de aceptación:** Con credenciales válidas responde 200 y un token firmado que el sistema acepta; con credenciales inválidas responde 401 sin entregar token.

#### R02F — Crear categorías

- **Tipo:** Funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** API
- **Origen:** Enunciado §2 y §3 · **Objetivo(s):** OBJ-02 · **Historias:** HU-02 · **Versión:** 0.5 (12/12/2026)
- **Descripción:** El sistema debe permitir crear una categoría con nombre, descripción e imagen mediante `POST /categories`. La imagen es una ruta relativa que empieza con «/» o una URL http o https (S-04).
- **Razón:** Endpoint exigido por el enunciado (`POST /Category`, §3); las categorías SERVIDORES y CLOUD se crean por esta vía (§2). La ruta del enunciado se conserva como alias (R40F).
- **Criterio de aceptación:** Una solicitud válida responde 201 con la categoría creada; un nombre repetido responde 409; un nombre vacío o una imagen con otro formato responde 400.

#### R03F — Listar categorías

- **Tipo:** Funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** API
- **Origen:** Derivado de R19F · **Objetivo(s):** OBJ-02 · **Historias:** HU-02, HU-03, HU-07 · **Versión:** 0.2 (11/12/2026)
- **Descripción:** El sistema debe devolver la lista de categorías existentes mediante `GET /categories`.
- **Razón:** Requisito derivado: los formularios de producto de la SPA necesitan elegir la categoría (R19F, R20F).
- **Criterio de aceptación:** Tras crear SERVIDORES y CLOUD, la consulta devuelve ambas con identificador, nombre, descripción e imagen.

#### R04F — Crear un producto

- **Tipo:** Funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** API
- **Origen:** Derivado de R19F · **Objetivo(s):** OBJ-02 · **Historias:** HU-03 · **Versión:** 0.5 (12/12/2026)
- **Descripción:** El sistema debe permitir crear un producto individual, con sus datos y una categoría existente, mediante `POST /products`. Solo el nombre y la categoría son obligatorios; los valores numéricos que se omitan toman 0 y el indicador de descontinuado, falso.
- **Razón:** El enunciado pide formularios para crear productos en la SPA (R19F) pero no define su endpoint; el `POST /Product` del enunciado se reserva para la generación masiva (R05F).
- **Criterio de aceptación:** Datos válidos responden 201 con el producto creado; datos inválidos (por ejemplo precio negativo o categoría inexistente) responden 400 con el detalle del error.

**Contrato de las cargas masivas (entrega 1, versión 0.7).**

Cuerpo de `POST /products/bulk-loads/generate` (alias `POST /Product`):

| Campo | Tipo | Obligatorio | Restricción |
|---|---|---|---|
| `count` | entero | sí | de 1 al máximo configurado (100.000) |

Respuesta de la solicitud y de la consulta:

| Campo | Tipo | Descripción |
|---|---|---|
| `bulkLoadId` | entero | Identificador de la carga. |
| `status` | texto | Estado de la carga. |
| `source` | texto | Origen de la carga; en la entrega 1, `Generador`. |
| `requested` | entero | Cantidad de productos solicitada. |
| `batchSize` | entero | Tamaño de cada lote. |
| `totalBatches` | entero | Lotes necesarios para cubrir `requested`. |
| `confirmedBatches` | entero | Lotes confirmados hasta el momento. |
| `inserted` | entero | Productos insertados hasta el momento. |
| `processedBy` | texto | Réplica que procesó la carga; vacío mientras está Pendiente. |
| `requestedBy` | entero | Usuario que solicitó la carga. |
| `requestedAt` | fecha y hora | Momento de la solicitud, en UTC. |
| `startedAt` | fecha y hora | Inicio del procesamiento; vacío mientras está Pendiente. |
| `finishedAt` | fecha y hora | Fin del procesamiento; vacío mientras no termina. |

Códigos: 202 con `Location: /api/products/bulk-loads/{id}`; 400 si el cuerpo es inválido o `count` supera el máximo; 401 sin token; 409 si falta SERVIDORES o CLOUD; 404 en la consulta si la carga no existe.

Valores de `status`: `Pendiente`, `EnProceso`, `Completada`, `Fallida`.

En la entrega 1, Fallida incluye el caso con lotes ya confirmados; el estado Parcial es de la fase 2.

**Control de las cargas (fase 2, versión 1.3).** Los estados suman `Parcial` (algunos lotes confirmados), `Cancelada` y `Deshecha`; un lote fallido no detiene los demás. La respuesta añade `target`, `failed`, `cancelRequested`, `resumeCount` y `errors` (`position`, `batchNumber`, `field`, `code`, `message`; hasta 1.000 por carga, solo en la consulta por id).

| Ruta | Respuesta |
|---|---|
| `GET /products/bulk-loads?page=&pageSize=` | 200 con `items` (de la más reciente a la más antigua), `page`, `pageSize`, `totalCount`, `totalPages` y `maxProducts` (máximo admitido por carga); 400 si la página es inválida. |
| `POST /products/bulk-loads/{id}/cancel` | 200 con la carga; 404 si no existe; 409 si no está Pendiente ni En proceso. La carga termina `Cancelada` al acabar el lote en curso. |
| `POST /products/bulk-loads/{id}/retry` | 202 con la carga; 404; 409 si no está Parcial ni Fallida. |
| `DELETE /products/bulk-loads/{id}?reason=` | 200 con `load`, `deleted` y `discontinued` (los productos vendidos se descontinúan); 400 sin motivo; 404; 409 si no ha terminado, ya está Deshecha o es de órdenes. |

#### R05F — Generar productos aleatorios en forma masiva

- **Tipo:** Funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** Carga masiva
- **Origen:** Enunciado §2 y §3 · **Objetivo(s):** OBJ-03 · **Historias:** HU-04 · **Versión:** 0.5 (12/12/2026)
- **Descripción:** El sistema debe registrar una carga de N productos aleatorios mediante `POST /products/bulk-loads/generate` y responder 202 con el identificador de la carga y la ruta para consultarla. La generación ocurre en segundo plano e inserta por lotes. N admite hasta el máximo configurado (por defecto 100.000).
- **Razón:** El enunciado exige cargar 100.000 productos desde la API con `POST /Product`, que debe generar productos aleatorios y soportar carga masiva, y menciona el procesamiento asíncrono entre las estrategias para cargas altas (§2, §3, §4). Responder de inmediato evita que una carga grande supere el tiempo de espera del proxy o del cliente (S-18). La ruta del enunciado se conserva como alias (R40F).
- **Criterio de aceptación:** Con N = 100.000 responde 202 en menos de 1 s con el identificador; al consultar la carga hasta que termine, su estado final es Completada y el conteo de productos aumentó exactamente en 100.000. Un N de 0, negativo o mayor que el máximo responde 400.

#### R06F — Asociar los productos generados a SERVIDORES y CLOUD

- **Tipo:** Funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** Carga masiva
- **Origen:** Enunciado §2 · **Objetivo(s):** OBJ-03 · **Historias:** HU-04 · **Versión:** 0.5 (12/12/2026)
- **Descripción:** El sistema debe asociar cada producto generado a una de las categorías SERVIDORES o CLOUD, previamente creadas mediante `POST /categories`.
- **Razón:** La prueba exige asociar los productos a las categorías SERVIDORES y CLOUD (§2).
- **Criterio de aceptación:** Tras la generación, la suma de los productos generados en SERVIDORES y CLOUD es igual a N y ninguno queda sin categoría; si falta alguna de las dos categorías, la solicitud responde 409 y no registra la carga.

**Contrato de `GET /products` (entrega 1, versión 0.6).** Nombres, tipos y valores por defecto de los parámetros de consulta que usan la API, la especificación OpenAPI y la SPA. Cambiar un nombre es un cambio de contrato y se hace aquí primero.

| Parámetro | Tipo | Por defecto | Reglas |
|---|---|---|---|
| `page` | entero | 1 | Mayor o igual que 1. |
| `pageSize` | entero | 20 | Entre 1 y el máximo configurado (100 por defecto); mayor responde 400. |
| `categoryId` | entero | sin filtro | Identificador de categoría; una inexistente responde 200 con lista vacía. |
| `minPrice` | decimal | sin filtro | Mayor o igual que 0; inclusive. |
| `maxPrice` | decimal | sin filtro | Mayor o igual que 0; inclusive; no puede ser menor que `minPrice`. |
| `search` | texto | sin filtro | Hasta 40 caracteres, sin carácter nulo; sin distinguir mayúsculas; el texto vacío no filtra. |
| `sortBy` | `name` o `price` | `id` | Lista cerrada; sin distinguir mayúsculas. |
| `sortDirection` | `asc` o `desc` | `asc` | Aplica a `sortBy`. |

La respuesta es `{ items, page, pageSize, totalCount, totalPages }`, en camelCase. Cada elemento de `items` tiene la forma de `GET /products/{id}` (R11F). Un parámetro fuera de estas reglas responde 400 con Problem Details que indica el parámetro.

#### R07F — Listar productos con paginación

- **Tipo:** Funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** API
- **Origen:** Enunciado §3 · **Objetivo(s):** OBJ-01 · **Historias:** HU-05 · **Versión:** 0.3 (12/12/2026)
- **Descripción:** El sistema debe listar productos con paginación mediante `GET /products`, recibiendo número y tamaño de página y devolviendo el total de registros.
- **Razón:** El enunciado exige listado con paginación (§3). El tamaño máximo de página impide pedir los 100.000 registros en una sola respuesta; para obtenerlos todos queda la exportación de la fase 2 (R35F).
- **Criterio de aceptación:** Con página 2 y tamaño 20 devuelve los registros 21 a 40 y el total; el tamaño por defecto es 20 y el máximo es 100 (configurable); un tamaño mayor responde 400.

#### R08F — Filtrar productos por categoría

- **Tipo:** Funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** API
- **Origen:** Enunciado §3 (criterio: equipo) · **Objetivo(s):** OBJ-01 · **Historias:** HU-05 · **Versión:** 0.2 (11/12/2026)
- **Descripción:** El sistema debe permitir filtrar el listado de productos por categoría.
- **Razón:** La prueba exige filtros en el listado (§3); el criterio de filtrado lo define el equipo.
- **Criterio de aceptación:** Con el filtro SERVIDORES todos los productos devueltos pertenecen a esa categoría y el total coincide con el conteo en la base de datos.

#### R09F — Filtrar productos por rango de precio

- **Tipo:** Funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** API
- **Origen:** Enunciado §3 (criterio: equipo) · **Objetivo(s):** OBJ-01 · **Historias:** HU-05 · **Versión:** 0.2 (11/12/2026)
- **Descripción:** El sistema debe permitir filtrar el listado de productos por precio mínimo y/o máximo.
- **Razón:** La prueba exige filtros en el listado (§3); el criterio de filtrado lo define el equipo.
- **Criterio de aceptación:** Con mínimo 100 y máximo 500 todos los productos devueltos tienen un precio entre 100 y 500, inclusive.

#### R10F — Buscar productos por nombre

- **Tipo:** Funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** API
- **Origen:** Enunciado §3 · **Objetivo(s):** OBJ-01 · **Historias:** HU-05 · **Versión:** 0.2 (11/12/2026)
- **Descripción:** El sistema debe permitir buscar productos por coincidencia parcial del nombre, sin distinguir mayúsculas de minúsculas.
- **Razón:** La prueba exige búsqueda en el listado (§3).
- **Criterio de aceptación:** Buscar «serv» devuelve los productos cuyo nombre contiene esa cadena en cualquier combinación de mayúsculas; un texto con caracteres especiales no produce error 500.

#### R11F — Consultar el detalle de un producto con la imagen de su categoría

- **Tipo:** Funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** API
- **Origen:** Enunciado §3 · **Objetivo(s):** OBJ-01 · **Historias:** HU-06 · **Versión:** 0.2 (11/12/2026)
- **Descripción:** El sistema debe devolver todos los datos de un producto, junto con el nombre y la imagen de su categoría, mediante `GET /products/{id}`.
- **Razón:** La prueba exige el detalle de producto con la foto de la categoría (§3).
- **Criterio de aceptación:** Para un identificador existente responde 200 con los datos del producto y la imagen de la categoría; para uno inexistente responde 404.

#### R12F — Actualizar un producto

- **Tipo:** Funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** API
- **Origen:** Enunciado §3 · **Objetivo(s):** OBJ-02 · **Historias:** HU-07 · **Versión:** 0.2 (11/12/2026)
- **Descripción:** El sistema debe permitir actualizar los datos de un producto existente mediante `PUT /products/{id}`.
- **Razón:** La prueba exige DELETE o PUT para actualizar o borrar productos (§3); se implementan ambos.
- **Criterio de aceptación:** Con datos válidos responde 200 y la consulta posterior refleja los cambios; con identificador inexistente responde 404; con datos inválidos responde 400.

#### R13F — Eliminar un producto

- **Tipo:** Funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** API
- **Origen:** Enunciado §3 · **Objetivo(s):** OBJ-02 · **Historias:** HU-08 · **Versión:** 0.3 (12/12/2026)
- **Descripción:** El sistema debe permitir eliminar un producto existente mediante `DELETE /products/{id}`.
- **Razón:** La prueba exige DELETE o PUT para actualizar o borrar productos (§3); se implementan ambos. El motivo obligatorio (R25F) se agrega en la fase 2.
- **Criterio de aceptación:** Responde 204 y la consulta posterior del mismo identificador responde 404; un identificador inexistente responde 404.

#### R14F — SPA: iniciar sesión

- **Tipo:** Funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** SPA
- **Origen:** Enunciado, Frontend · **Objetivo(s):** OBJ-05, OBJ-04 · **Historias:** HU-01 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** La SPA debe ofrecer una pantalla de inicio de sesión que envíe el usuario y la contraseña a la API.
- **Razón:** La prueba exige login con usuario y contraseña en el frontend.
- **Criterio de aceptación:** Con credenciales válidas la SPA navega al listado de productos; con credenciales inválidas muestra un mensaje de error y permanece en el inicio de sesión.

#### R15F — SPA: guardar el token en localStorage

- **Tipo:** Funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** SPA
- **Origen:** Enunciado, Frontend · **Objetivo(s):** OBJ-05, OBJ-04 · **Historias:** HU-01 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** La SPA debe guardar en `localStorage` el token JWT recibido al iniciar sesión.
- **Razón:** La prueba exige guardar el token en `localStorage` (frontend).
- **Criterio de aceptación:** Tras iniciar sesión la clave del token existe en `localStorage` con el valor entregado por la API.

#### R16F — SPA: adjuntar el token en cada petición

- **Tipo:** Funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** SPA
- **Origen:** Enunciado, Frontend · **Objetivo(s):** OBJ-05, OBJ-04 · **Historias:** HU-03, HU-07, HU-08 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** La SPA debe adjuntar el token en el encabezado `Authorization` (esquema Bearer) de cada petición a la API mediante un interceptor.
- **Razón:** La prueba exige un interceptor que agregue el token a cada request (frontend).
- **Criterio de aceptación:** Toda petición saliente a la API contiene el encabezado `Authorization: Bearer <token>` mientras exista un token guardado.

#### R17F — SPA: proteger las pantallas

- **Tipo:** Funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** SPA
- **Origen:** Enunciado, Frontend · **Objetivo(s):** OBJ-04, OBJ-05 · **Historias:** HU-05 · **Versión:** 0.3 (12/12/2026)
- **Descripción:** La SPA debe impedir el acceso a todas sus pantallas, excepto el inicio de sesión, cuando no hay sesión, y redirigir al inicio de sesión.
- **Razón:** El enunciado exige proteger las rutas de productos con un guard (frontend); en React se implementa como ruta protegida, y se extiende a todas las pantallas, incluidas las que se agreguen en la fase 2.
- **Criterio de aceptación:** Al abrir cualquier pantalla sin token el usuario es redirigido al inicio de sesión; con token válido accede a ella.

#### R18F — SPA: listado de productos con filtros y ordenamiento

- **Tipo:** Funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** SPA
- **Origen:** Enunciado, Frontend; mensaje de la evaluación · **Objetivo(s):** OBJ-05 · **Historias:** HU-05 · **Versión:** 0.2 (11/12/2026)
- **Descripción:** La SPA debe mostrar el listado paginado de productos y permitir aplicar la búsqueda, los filtros de categoría y rango de precio y el ordenamiento. Los precios se muestran en pesos colombianos, con separador de miles y sin centavos; el valor guardado no cambia.
- **Razón:** La prueba exige una página de listado de productos (frontend) y la evaluación indica listado con filtros.
- **Criterio de aceptación:** Cambiar la búsqueda, un filtro o el orden actualiza la tabla con los resultados que devuelve la API, y la paginación permite navegar entre páginas.

#### R19F — SPA: crear un producto con formulario validado

- **Tipo:** Funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** SPA
- **Origen:** Enunciado, Frontend · **Objetivo(s):** OBJ-05 · **Historias:** HU-03 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** La SPA debe ofrecer un formulario para crear un producto que valide los campos antes de enviarlos: nombre obligatorio, categoría obligatoria, precio y existencias no negativos.
- **Razón:** La prueba exige formularios de creación con validaciones (frontend); en React se usan formularios controlados con una librería de validación en lugar de Reactive Forms.
- **Criterio de aceptación:** Con campos inválidos el formulario no envía la solicitud y muestra el mensaje junto al campo; con datos válidos el producto se crea y aparece en el listado.

#### R20F — SPA: editar un producto con formulario validado

- **Tipo:** Funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** SPA
- **Origen:** Enunciado, Frontend · **Objetivo(s):** OBJ-05 · **Historias:** HU-07 · **Versión:** 0.2 (11/12/2026)
- **Descripción:** La SPA debe ofrecer un formulario para editar un producto existente, con las mismas validaciones del formulario de creación. Al editar muestra la foto de la categoría elegida, si la tiene.
- **Razón:** La prueba exige formularios de edición con validaciones (frontend).
- **Criterio de aceptación:** El formulario carga los datos actuales del producto; con campos inválidos no envía la solicitud; con datos válidos el listado muestra los cambios.

#### R21F — SPA: navegación entre pantallas

- **Tipo:** Funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** SPA
- **Origen:** Enunciado, Frontend · **Objetivo(s):** OBJ-05 · **Historias:** HU-05 · **Versión:** 0.2 (11/12/2026)
- **Descripción:** La SPA debe organizar sus pantallas (inicio de sesión, listado, creación y edición) en rutas modulares, con navegación sin recargar la página.
- **Razón:** La prueba exige enrutamiento modular (AppRoutingModule en Angular); en React se implementa con React Router.
- **Criterio de aceptación:** Cada pantalla tiene una ruta propia, navegar entre ellas no recarga la página y el botón «atrás» del navegador funciona.

#### R22F — Registrar la auditoría de las operaciones

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Auditoría
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-07 · **Historias:** HU-02, HU-03, HU-04, HU-07, HU-08, HU-10, HU-11 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** El sistema debe registrar un evento por cada operación de escritura (crear, actualizar y eliminar productos y categorías; lanzar, cancelar, reintentar y deshacer cargas) con: usuario, acción, entidad e identificador afectados, fecha y hora en UTC, IP de origen, cliente (user agent), identificador de correlación, réplica que la atendió y resultado. Una carga genera eventos por operación, no uno por producto.
- **Razón:** Responde quién hizo qué, cuándo, desde dónde y por qué. Base: ISO/IEC 25010, Seguridad (no repudio y responsabilidad) [4]; OWASP Top 10, A09: fallas de registro y monitoreo [13].
- **Criterio de aceptación:** Tras ejecutar cada tipo de operación existe exactamente un evento con todos sus campos diligenciados; tras una carga de 100.000 productos existen los eventos de la carga, no 100.000.

#### R23F — Registrar los inicios de sesión

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Auditoría
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-07, OBJ-04 · **Historias:** HU-01, HU-11 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** El sistema debe registrar cada intento de inicio de sesión, exitoso o fallido, con el nombre de usuario usado, la fecha y hora, la IP de origen y el resultado, sin guardar la contraseña.
- **Razón:** Los intentos fallidos repetidos son la señal de un ataque de fuerza bruta. Base: OWASP Top 10, A07 y A09 [13].
- **Criterio de aceptación:** Un inicio de sesión fallido y uno exitoso producen un evento cada uno, con resultado distinto, y ninguno contiene la contraseña.

#### R24F — Registrar los valores anteriores y nuevos

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Auditoría
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-07 · **Historias:** HU-07, HU-08, HU-11 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** Al actualizar o eliminar un producto o una categoría, el evento de auditoría debe incluir los valores anteriores y, en la actualización, los nuevos.
- **Razón:** Permite saber qué cambió exactamente y reconstruir el estado anterior.
- **Criterio de aceptación:** Tras cambiar el precio de un producto de 100 a 150, el evento muestra 100 como valor anterior y 150 como nuevo.

#### R25F — Exigir motivo en toda eliminación

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** API
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-07 · **Historias:** HU-02, HU-08, HU-10 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** Las eliminaciones (de productos, de categorías y la acción de deshacer una carga) deben exigir un motivo en el parámetro de consulta `reason`, de hasta 200 caracteres y no vacío, que queda registrado en el evento de auditoría.
- **Razón:** Eliminar no se puede revertir; el motivo responde «por qué» en la auditoría.
- **Criterio de aceptación:** Una eliminación sin motivo responde 400 y no elimina; con motivo, elimina y el evento contiene el motivo. La documentación OpenAPI muestra el motivo como obligatorio.

#### R26F — Registrar un motivo opcional al actualizar

- **Tipo:** Funcional · **Prioridad:** Baja · **Entrega:** Fase 2 · **Módulo:** API
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-07 · **Historias:** HU-07 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** Las actualizaciones deben aceptar un motivo opcional, que se registra en el evento de auditoría cuando se envía.
- **Razón:** Completa el «por qué» sin obligar a escribirlo en cada edición.
- **Criterio de aceptación:** Una actualización con motivo lo registra en el evento; una sin motivo se aplica normalmente con el motivo vacío.

#### R27F — Consultar la auditoría

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Auditoría
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-07 · **Historias:** HU-11 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** El sistema debe permitir consultar los eventos de auditoría mediante `GET /audit`, con paginación y filtros por acción, entidad y rango de fechas.
- **Razón:** Sin consulta, el registro no sirve para responder quién hizo qué.
- **Criterio de aceptación:** Filtrar por la acción «Eliminar» y por la fecha de hoy devuelve solo esos eventos; sin token responde 401.

#### R28F — Consultar el estado de una carga

- **Tipo:** Funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** Carga masiva
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-08 · **Historias:** HU-09 · **Versión:** 0.5 (12/12/2026)
- **Descripción:** El sistema debe devolver, mediante `GET /products/bulk-loads/{id}`, el estado de una carga, sus lotes confirmados sobre el total, los productos insertados, la réplica que la procesa y sus fechas de inicio y fin.
- **Razón:** La carga se procesa en segundo plano (R05F); la única forma de saber cómo va es consultarla.
- **Criterio de aceptación:** Durante una carga, consultas sucesivas muestran un avance creciente; al terminar muestran el estado final; un identificador inexistente responde 404.

#### R29F — Listar las cargas

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Carga masiva
- **Origen:** Derivado de R47F · **Objetivo(s):** OBJ-08 · **Historias:** HU-09 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** El sistema debe listar las cargas, de la más reciente a la más antigua, con su estado y avance, mediante `GET /products/bulk-loads`.
- **Razón:** La pantalla de cargas de la SPA (R47F) necesita la lista.
- **Criterio de aceptación:** Tras lanzar dos cargas, la lista muestra ambas con la más reciente primero.

#### R30F — Registrar los errores por registro de una carga

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Carga masiva
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-08 · **Historias:** HU-09 · **Versión:** 0.5 (12/12/2026)
- **Descripción:** Por cada registro que falle en una carga, el sistema debe guardar su posición, su lote, el campo y el motivo del error, hasta un tope configurable (por defecto 1.000), además del conteo total de fallos. Los errores se devuelven en la consulta de la carga (R28F).
- **Razón:** Responde cuál registro falló y por qué. El tope evita que una falla general llene la base de datos (supuesto S-09).
- **Criterio de aceptación:** Una importación con 3 filas inválidas registra 3 errores con su posición y motivo; una con 5.000 filas inválidas registra 1.000 errores y un conteo de 5.000.

#### R31F — Cancelar una carga

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Carga masiva
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-08 · **Historias:** HU-10 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** El sistema debe permitir cancelar una carga Pendiente o En proceso mediante `POST /products/bulk-loads/{id}/cancel`. La carga se detiene al terminar el lote en curso y conserva los lotes ya confirmados.
- **Razón:** Una carga puede lanzarse por error o necesitar detenerse. Cancelar frena la carga; retirar lo ya cargado es deshacer (R33F).
- **Criterio de aceptación:** Al cancelar a mitad de una carga, termina Cancelada con exactamente lotes confirmados × tamaño de lote productos; cancelar una carga Completada responde 409.

#### R32F — Reintentar una carga

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Carga masiva
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-08 · **Historias:** HU-10 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** El sistema debe permitir reintentar una carga Parcial o Fallida mediante `POST /products/bulk-loads/{id}/retry`, procesando solo los lotes que no se confirmaron.
- **Razón:** Con volúmenes grandes no conviene repetir lo que ya entró.
- **Criterio de aceptación:** Tras reintentar una carga con un lote fallido, la carga queda Completada con exactamente N productos y sin duplicados.

#### R33F — Deshacer una carga

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Carga masiva
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-08 · **Historias:** HU-10 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** El sistema debe permitir deshacer una carga terminada (Completada, Parcial, Fallida o Cancelada) mediante `DELETE /products/bulk-loads/{id}`, eliminando todos los productos que esa carga creó.
- **Razón:** Da el efecto «todo o nada» cuando se necesita, sin una única transacción gigante. Exige motivo (R25F).
- **Criterio de aceptación:** Tras deshacer, no queda ningún producto de esa carga y su estado es Deshecha; deshacer una carga En proceso responde 409 (primero se cancela).

**Contrato del CSV (versión 1.4).** UTF-8 (con o sin marca de orden de bytes), separado por comas y con comillas según RFC 4180; la primera línea es el encabezado. Columnas obligatorias: `ProductName` y `CategoryId`. Opcionales: `SupplierId`, `QuantityPerUnit`, `UnitPrice` (punto decimal), `UnitsInStock`, `UnitsOnOrder`, `ReorderLevel` y `Discontinued` (`true` o `false`); las demás se ignoran. Cada fila cumple las reglas de `POST /products`; la que no, queda en los errores de la carga con su número de línea. Una línea tiene como máximo 64 KiB.

- `POST /products/bulk-loads/import`: `multipart/form-data` con el archivo `.csv` en el campo `file`, hasta 100 MB. Responde 202 con la carga (origen `CSV`) o 400 si el archivo no sirve, no tiene filas o supera el máximo por carga.
- `GET /products/export`: acepta los parámetros de `GET /products` e ignora `page` y `pageSize`. Responde `text/csv` como adjunto `productos.csv`, con las columnas `ProductId`, `ProductName`, `CategoryId`, `CategoryName`, `SupplierId`, `SupplierName`, `QuantityPerUnit`, `UnitPrice`, `UnitsInStock`, `UnitsOnOrder`, `ReorderLevel` y `Discontinued`. Un texto que una hoja de cálculo ejecutaría como fórmula (empieza con `=`, `+`, `-`, `@`, tabulador o retorno) sale con un apóstrofo delante, que la importación quita.

#### R34F — Importar productos desde un archivo CSV

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Carga masiva
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-03, OBJ-08 · **Historias:** HU-12 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** El sistema debe permitir cargar productos desde un archivo CSV mediante `POST /products/bulk-loads/import`, con el mismo procesamiento por lotes, seguimiento y control que la generación.
- **Razón:** Permite cargar datos reales además de los generados. El archivo se guarda en un volumen local antes de procesarse, para poder reanudar (R24NF).
- **Criterio de aceptación:** Un CSV de 10.000 filas válidas produce una carga Completada con 10.000 productos; un archivo que no es CSV o no tiene las columnas esperadas responde 400.

#### R35F — Exportar los productos a CSV

- **Tipo:** Funcional · **Prioridad:** Baja · **Entrega:** Fase 2 · **Módulo:** API
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-01 · **Historias:** HU-13 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** El sistema debe permitir descargar todos los productos, con los filtros del listado, en un archivo CSV mediante `GET /products/export`, enviado por partes (streaming) sin cargarlo completo en memoria.
- **Razón:** Es la forma controlada de obtener los 100.000 registros, porque el listado los limita por página (R07F).
- **Criterio de aceptación:** La exportación de 100.000 productos produce un archivo de 100.001 líneas (encabezado y datos) y cumple R27NF.

#### R36F — Ordenar el listado de productos

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Entrega 1 · **Módulo:** API
- **Origen:** Enunciado, Objetivos («consulta avanzada») · **Objetivo(s):** OBJ-01 · **Historias:** HU-05 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** El sistema debe permitir ordenar el listado por nombre o por precio, ascendente o descendente, usando el identificador como criterio de desempate.
- **Razón:** Refina la «consulta avanzada» del enunciado. El desempate evita que un producto aparezca en dos páginas o en ninguna cuando hay valores iguales.
- **Criterio de aceptación:** Ordenado por precio ascendente, cada producto tiene un precio mayor o igual al anterior; recorrer todas las páginas devuelve cada producto exactamente una vez.

#### R37F — Editar una categoría

- **Tipo:** Funcional · **Prioridad:** Baja · **Entrega:** Fase 2 · **Módulo:** API
- **Origen:** Enunciado, Objetivos («CRUD básicas») · **Objetivo(s):** OBJ-02 · **Historias:** HU-02 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** El sistema debe permitir actualizar el nombre, la descripción y la imagen de una categoría mediante `PUT /categories/{id}`.
- **Razón:** Completa las operaciones CRUD básicas del enunciado para las categorías.
- **Criterio de aceptación:** Con datos válidos responde 200 y la consulta refleja el cambio; un nombre repetido responde 409; un identificador inexistente responde 404.

#### R38F — Eliminar una categoría

- **Tipo:** Funcional · **Prioridad:** Baja · **Entrega:** Fase 2 · **Módulo:** API
- **Origen:** Enunciado, Objetivos («CRUD básicas») · **Objetivo(s):** OBJ-02 · **Historias:** HU-02 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** El sistema debe permitir eliminar una categoría sin productos mediante `DELETE /categories/{id}`.
- **Razón:** Completa las operaciones CRUD básicas. Eliminar una categoría con productos los dejaría sin categoría, lo que viola R03I.
- **Criterio de aceptación:** Una categoría sin productos se elimina (204); una con productos responde 409 y no se elimina.

#### R39F — Rechazar ediciones sobre datos desactualizados

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** API
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-02 · **Historias:** HU-02, HU-07 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** Al actualizar un producto o una categoría, el sistema debe rechazar la solicitud si el registro cambió desde que el cliente lo leyó (concurrencia optimista).
- **Razón:** Evita que una edición borre sin aviso la de otra pestaña, otro proceso o una carga.
- **Criterio de aceptación:** Dos actualizaciones del mismo producto enviadas con la misma versión: la primera responde 200 y la segunda 409 y no se aplica.

#### R40F — Conservar las rutas del enunciado

- **Tipo:** Funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** API
- **Origen:** Enunciado §2 y §3 · **Objetivo(s):** OBJ-01 · **Historias:** HU-02, HU-04 · **Versión:** 0.5 (12/12/2026)
- **Descripción:** Las rutas `POST /Category` y `POST /Product` del enunciado deben responder igual que `POST /categories` y `POST /products/bulk-loads/generate`. Las demás rutas del enunciado ya coinciden, porque ASP.NET Core no distingue mayúsculas en las rutas.
- **Razón:** El enunciado nombra estas rutas; conservarlas como alias cumple el contrato pedido, y las rutas descriptivas hacen el contrato legible (supuesto S-13).
- **Criterio de aceptación:** La misma solicitud enviada a la ruta del enunciado y a la descriptiva produce el mismo resultado; el README incluye la tabla de equivalencias.

#### R41F — Publicar la documentación OpenAPI

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Entrega 1 · **Módulo:** API
- **Origen:** Enunciado, introducción · **Objetivo(s):** OBJ-01 · **Historias:** HU-05, HU-06 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** La API debe publicar su especificación OpenAPI y una interfaz interactiva (Swagger) con cada ruta, sus parámetros, sus respuestas y cuáles exigen token.
- **Razón:** El enunciado expone la información a clientes y procesos internos, que necesitan saber cómo consumirla.
- **Criterio de aceptación:** La documentación responde 200 y contiene todas las rutas de la tabla de endpoints con sus códigos de respuesta.

#### R42F — Informar el estado de salud

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Entrega 1 · **Módulo:** API
- **Origen:** Derivado de R03NF y R32NF · **Objetivo(s):** OBJ-06 · **Historias:** Transversal · **Versión:** 0.1 (11/12/2026)
- **Descripción:** La API debe exponer `GET /health`, que indica si está operativa y si alcanza la base de datos.
- **Razón:** Lo necesitan el balanceador, para no enviar tráfico a una réplica caída, y R32NF, para comprobar la recuperación.
- **Criterio de aceptación:** Con la base de datos disponible responde 200; con la base de datos detenida responde 503.

#### R43F — SPA: cerrar sesión

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Entrega 1 · **Módulo:** SPA
- **Origen:** Derivado de R14F · **Objetivo(s):** OBJ-05, OBJ-04 · **Historias:** HU-01 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** La SPA debe permitir cerrar sesión, lo que borra el token de `localStorage` y vuelve al inicio de sesión.
- **Razón:** Una sesión sin cierre queda abierta en equipos compartidos.
- **Criterio de aceptación:** Tras cerrar sesión, el token no existe en `localStorage` y abrir una pantalla protegida redirige al inicio de sesión.

#### R44F — SPA: manejar la sesión vencida

- **Tipo:** Funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** SPA
- **Origen:** Derivado de R15F y R16F · **Objetivo(s):** OBJ-05, OBJ-04 · **Historias:** HU-01 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** Cuando la API responda 401, la SPA debe borrar el token, avisar que la sesión venció y volver al inicio de sesión.
- **Razón:** El token expira (R01F); sin este manejo, la SPA queda fallando sin explicación.
- **Criterio de aceptación:** Con un token vencido, la siguiente acción muestra el aviso y lleva al inicio de sesión.

#### R45F — SPA: crear y listar categorías

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Entrega 1 · **Módulo:** SPA
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-05 · **Historias:** HU-02 · **Versión:** 0.5 (12/12/2026)
- **Descripción:** La SPA debe ofrecer una pantalla para crear categorías (nombre, descripción e imagen, con validación) y listarlas con su imagen.
- **Razón:** SERVIDORES y CLOUD deben existir antes de generar productos (R06F); sin esta pantalla habría que crearlas desde Swagger.
- **Criterio de aceptación:** Desde la pantalla se crean SERVIDORES y CLOUD, aparecen en el listado con su imagen y en el selector del formulario de producto.

#### R46F — SPA: lanzar una generación masiva

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** SPA
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-05, OBJ-03 · **Historias:** HU-04 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** La SPA debe permitir lanzar una generación indicando la cantidad de productos, validada entre 1 y el máximo configurado. La pantalla muestra el máximo de productos por carga que informa la API.
- **Razón:** Todo lo que hace la API se opera desde la interfaz.
- **Criterio de aceptación:** Lanzar 100.000 muestra la nueva carga en la pantalla de cargas; una cantidad fuera de rango no se envía y muestra el error.

#### R47F — SPA: seguir las cargas

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** SPA
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-05, OBJ-08 · **Historias:** HU-09 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** La SPA debe mostrar las cargas con su estado y avance, actualizándolos cada pocos segundos mientras haya cargas en curso, y el detalle de errores de cada una.
- **Razón:** El avance de una carga en segundo plano solo se conoce consultándolo; la consulta periódica es lo más simple (el tiempo real queda como requisito futuro).
- **Criterio de aceptación:** Durante una carga, el avance aumenta sin recargar la página; al terminar, la consulta periódica se detiene.

#### R48F — SPA: controlar una carga

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** SPA
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-05, OBJ-08 · **Historias:** HU-10 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** La SPA debe permitir cancelar, reintentar y deshacer una carga, mostrando solo las acciones válidas según su estado; deshacer pide confirmación y motivo.
- **Razón:** Evita acciones inválidas y errores por un clic accidental.
- **Criterio de aceptación:** Una carga Completada muestra solo «Deshacer»; una En proceso, solo «Cancelar»; deshacer sin motivo no se envía.

#### R49F — SPA: eliminar un producto con motivo

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** SPA
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-05 · **Historias:** HU-08 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** La SPA debe permitir eliminar un producto desde el listado, pidiendo confirmación y motivo.
- **Razón:** Aplica R25F en la interfaz.
- **Criterio de aceptación:** Sin motivo no se envía la solicitud; con motivo, el producto desaparece del listado.

#### R50F — SPA: consultar la auditoría

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** SPA
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-05, OBJ-07 · **Historias:** HU-11 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** La SPA debe mostrar los eventos de auditoría con filtros por acción, entidad y fechas, y el detalle de cada evento con sus valores anteriores y nuevos.
- **Razón:** Hace visible el quién, qué, cuándo, dónde y por qué sin entrar a la base de datos.
- **Criterio de aceptación:** Tras editar un producto, su evento aparece con el usuario, la fecha, la IP y los valores antes y después.

#### R51F — SPA: avisar de un conflicto de edición

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** SPA
- **Origen:** Derivado de R39F · **Objetivo(s):** OBJ-05 · **Historias:** HU-07 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** Si al guardar una edición la API responde 409 por datos desactualizados, la SPA debe avisarlo y ofrecer recargar los datos actuales.
- **Razón:** Aplica R39F en la interfaz.
- **Criterio de aceptación:** Con el producto modificado en otra pestaña, guardar muestra el aviso y no sobrescribe el cambio ajeno.

#### R52F — SPA: importar un CSV

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** SPA
- **Origen:** Derivado de R34F · **Objetivo(s):** OBJ-05, OBJ-08 · **Historias:** HU-12 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** La SPA debe permitir seleccionar un archivo CSV, subirlo y seguir la carga resultante en la pantalla de cargas.
- **Razón:** Aplica R34F en la interfaz.
- **Criterio de aceptación:** Al subir un CSV válido aparece la nueva carga; un archivo con otra extensión no se envía.

#### R53F — SPA: descargar la exportación

- **Tipo:** Funcional · **Prioridad:** Baja · **Entrega:** Fase 2 · **Módulo:** SPA
- **Origen:** Derivado de R35F · **Objetivo(s):** OBJ-05 · **Historias:** HU-13 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** La SPA debe ofrecer un botón que descargue el CSV de los productos con los filtros aplicados en el listado.
- **Razón:** Descargar un archivo evita pintar 100.000 filas en el navegador.
- **Criterio de aceptación:** Con el filtro SERVIDORES, el archivo descargado contiene solo productos de esa categoría.

#### R54F — Crear proveedores

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Ventas
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-09 · **Historias:** HU-14 · **Versión:** 0.5 (12/12/2026)
- **Descripción:** El sistema debe permitir crear un proveedor con nombre de la empresa (obligatorio) y los demás datos del modelo (contacto, cargo, dirección completa, teléfono, fax y página web) mediante `POST /suppliers`.
- **Razón:** Usa la tabla Suppliers del modelo del enunciado con todas sus columnas (S-19).
- **Criterio de aceptación:** Datos válidos responden 201 con el proveedor creado; sin nombre de la empresa responde 400.

#### R55F — Listar proveedores

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Ventas
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-09 · **Historias:** HU-14 · **Versión:** 0.1 (12/12/2026)
- **Descripción:** El sistema debe listar los proveedores con paginación y búsqueda por nombre mediante `GET /suppliers`.
- **Razón:** Necesario para asignar proveedores a los productos y para filtrar.
- **Criterio de aceptación:** Buscar «tec» devuelve solo los proveedores cuyo nombre contiene esa cadena, sin distinguir mayúsculas.

#### R56F — Editar un proveedor

- **Tipo:** Funcional · **Prioridad:** Baja · **Entrega:** Fase 2 · **Módulo:** Ventas
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-09 · **Historias:** HU-14 · **Versión:** 0.1 (12/12/2026)
- **Descripción:** El sistema debe permitir actualizar los datos de un proveedor mediante `PUT /suppliers/{id}`.
- **Razón:** Completa la gestión de proveedores.
- **Criterio de aceptación:** Con datos válidos responde 200 y la consulta refleja el cambio; un identificador inexistente responde 404.

#### R57F — Asignar un proveedor a un producto

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Ventas
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-09 · **Historias:** HU-14 · **Versión:** 0.1 (12/12/2026)
- **Descripción:** Al crear o editar un producto, el sistema debe aceptar un proveedor opcional, que debe existir.
- **Razón:** En el modelo del enunciado, Products.SupplierID es una llave foránea opcional hacia Suppliers.
- **Criterio de aceptación:** Un producto con un proveedor existente se guarda con él; con un proveedor inexistente responde 400; sin proveedor se guarda vacío.

#### R58F — Filtrar productos por proveedor

- **Tipo:** Funcional · **Prioridad:** Baja · **Entrega:** Fase 2 · **Módulo:** Ventas
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-09 · **Historias:** HU-05, HU-14 · **Versión:** 0.1 (12/12/2026)
- **Descripción:** El listado de productos debe permitir filtrar por proveedor.
- **Razón:** Aprovecha la relación del modelo para la consulta avanzada.
- **Criterio de aceptación:** Con el filtro de un proveedor, todos los productos devueltos pertenecen a ese proveedor.

#### R59F — Crear clientes

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Ventas
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-09 · **Historias:** HU-15 · **Versión:** 0.5 (12/12/2026)
- **Descripción:** El sistema debe permitir crear un cliente con nombre de la empresa (obligatorio) y los demás datos del modelo (contacto, cargo, dirección completa, teléfono y fax) mediante `POST /customers`.
- **Razón:** Usa la tabla Customers del modelo del enunciado con todas sus columnas (S-19, S-22).
- **Criterio de aceptación:** Datos válidos responden 201 con el cliente creado; sin nombre responde 400.

#### R60F — Listar clientes

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Ventas
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-09 · **Historias:** HU-15 · **Versión:** 0.1 (12/12/2026)
- **Descripción:** El sistema debe listar los clientes con paginación y búsqueda por nombre mediante `GET /customers`.
- **Razón:** Necesario para elegir el cliente de una orden.
- **Criterio de aceptación:** Buscar parte del nombre devuelve solo los clientes que lo contienen.

#### R61F — Editar un cliente

- **Tipo:** Funcional · **Prioridad:** Baja · **Entrega:** Fase 2 · **Módulo:** Ventas
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-09 · **Historias:** HU-15 · **Versión:** 0.1 (12/12/2026)
- **Descripción:** El sistema debe permitir actualizar los datos de un cliente mediante `PUT /customers/{id}`.
- **Razón:** Completa la gestión de clientes.
- **Criterio de aceptación:** Con datos válidos responde 200 y la consulta refleja el cambio; un identificador inexistente responde 404.

#### R62F — Listar empleados

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Ventas
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-09 · **Historias:** HU-16 · **Versión:** 0.1 (12/12/2026)
- **Descripción:** El sistema debe listar los empleados sembrados, con su cargo y su jefe, mediante `GET /employees`.
- **Razón:** Usa la tabla Employees del modelo, incluida la jerarquía ReportsTo. Los empleados son datos sembrados, sin CRUD (S-20).
- **Criterio de aceptación:** La lista muestra al jefe y a los vendedores, y cada vendedor indica a quién reporta.

#### R63F — Listar transportadoras

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Ventas
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-09 · **Historias:** HU-17 · **Versión:** 0.1 (12/12/2026)
- **Descripción:** El sistema debe listar las transportadoras sembradas mediante `GET /shippers`.
- **Razón:** Usa la tabla Shippers del modelo. Son datos sembrados, sin CRUD (S-20).
- **Criterio de aceptación:** La lista devuelve las transportadoras sembradas con su nombre y teléfono.

#### R64F — Registrar una orden de compra

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Ventas
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-09 · **Historias:** HU-16 · **Versión:** 0.1 (12/12/2026)
- **Descripción:** El sistema debe registrar una orden con su cliente, su vendedor y una o más líneas (producto y cantidad) mediante `POST /orders`: guarda Orders y Order Details con el precio actual de cada producto y descuenta las existencias, todo en una sola transacción.
- **Razón:** Es el centro del flujo de ventas del modelo y la transacción de varias tablas que muestra ACID en la práctica (R42NF, R43NF).
- **Criterio de aceptación:** Una orden válida responde 201 y las existencias bajan en la cantidad vendida; si a una línea no le alcanzan las existencias o el producto está descontinuado, responde 409 y no se guarda nada.

#### R65F — Listar órdenes

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Ventas
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-09 · **Historias:** HU-18 · **Versión:** 0.1 (12/12/2026)
- **Descripción:** El sistema debe listar las órdenes con paginación y filtros por cliente, vendedor, estado y rango de fechas mediante `GET /orders`.
- **Razón:** Permite revisar las ventas.
- **Criterio de aceptación:** Con el filtro de un vendedor y de un mes, todas las órdenes devueltas son de ese vendedor y de ese mes.

#### R66F — Consultar el detalle de una orden

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Ventas
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-09 · **Historias:** HU-18 · **Versión:** 0.1 (12/12/2026)
- **Descripción:** El sistema debe devolver una orden con su cliente, su vendedor, su transportadora, sus líneas y su total mediante `GET /orders/{id}`.
- **Razón:** Muestra la orden completa a partir de las tablas relacionadas.
- **Criterio de aceptación:** El total devuelto es la suma de cantidad × precio × (1 − descuento) de sus líneas; un identificador inexistente responde 404.

#### R67F — Despachar una orden

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Ventas
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-09 · **Historias:** HU-17 · **Versión:** 0.1 (12/12/2026)
- **Descripción:** El sistema debe permitir despachar una orden pendiente mediante `POST /orders/{id}/ship`, asignando la transportadora y la fecha de envío.
- **Razón:** Usa ShipVia y ShippedDate del modelo.
- **Criterio de aceptación:** Una orden pendiente queda Despachada con transportadora y fecha; despachar una orden ya despachada o cancelada responde 409.

#### R68F — Cancelar una orden

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Ventas
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-09 · **Historias:** HU-17 · **Versión:** 0.1 (12/12/2026)
- **Descripción:** El sistema debe permitir cancelar una orden pendiente mediante `POST /orders/{id}/cancel`, devolviendo sus existencias en una sola transacción.
- **Razón:** Las existencias deben volver a su valor si la venta no se concreta (S-24).
- **Criterio de aceptación:** Al cancelar, la orden queda Cancelada y las existencias vuelven a su valor anterior; cancelar una orden despachada responde 409.

#### R69F — Reporte de productos más vendidos

- **Tipo:** Funcional · **Prioridad:** Baja · **Entrega:** Fase 2 · **Módulo:** Ventas
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-09 · **Historias:** HU-19 · **Versión:** 0.1 (12/12/2026)
- **Descripción:** El sistema debe devolver los N productos con más unidades vendidas, con filtros por categoría, proveedor y rango de fechas, mediante `GET /reports/top-products`.
- **Razón:** Consulta avanzada sobre tres tablas (Order Details, Orders y Products) con agrupación y suma.
- **Criterio de aceptación:** El resultado está ordenado por unidades vendidas de mayor a menor y coincide con la suma calculada directamente en la base de datos; no incluye órdenes canceladas.

#### R70F — Reporte de ventas por vendedor

- **Tipo:** Funcional · **Prioridad:** Baja · **Entrega:** Fase 2 · **Módulo:** Ventas
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-09 · **Historias:** HU-19 · **Versión:** 0.1 (12/12/2026)
- **Descripción:** El sistema debe devolver el total vendido y la cantidad de órdenes por vendedor en un rango de fechas mediante `GET /reports/sales-by-employee`.
- **Razón:** Usa la relación entre Orders y Employees.
- **Criterio de aceptación:** El total de cada vendedor coincide con la suma de sus órdenes no canceladas en el rango.

#### R71F — Generar ventas aleatorias en masa

- **Tipo:** Funcional · **Prioridad:** Baja · **Entrega:** Fase 2 · **Módulo:** Ventas
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-09 · **Historias:** HU-20 · **Versión:** 0.1 (12/12/2026)
- **Descripción:** El sistema debe generar N órdenes aleatorias mediante `POST /orders/bulk-loads/generate`, reutilizando el procesamiento por lotes, el seguimiento y el registro de errores de las cargas masivas.
- **Razón:** Da volumen a los reportes y produce errores reales por registro (por ejemplo, existencias insuficientes) que ejercitan R30F.
- **Criterio de aceptación:** Tras generar 1.000 órdenes, las exitosas más las fallidas suman 1.000, cada fallida tiene su motivo registrado y ninguna existencia queda negativa.

#### R72F — Impedir eliminar productos con ventas

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Ventas
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-09 · **Historias:** HU-08 · **Versión:** 0.1 (12/12/2026)
- **Descripción:** El sistema debe rechazar la eliminación de un producto que aparece en alguna orden, e indicar que se marque como descontinuado.
- **Razón:** Borrarlo rompería el historial de ventas; para eso existe Discontinued en el modelo.
- **Criterio de aceptación:** Eliminar un producto con ventas responde 409 con la indicación; el producto y sus ventas siguen intactos.

#### R73F — Deshacer una carga con productos vendidos

- **Tipo:** Funcional · **Prioridad:** Baja · **Entrega:** Fase 2 · **Módulo:** Ventas
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-09 · **Historias:** HU-10 · **Versión:** 0.1 (12/12/2026)
- **Descripción:** Al deshacer una carga, los productos de esa carga que ya tienen ventas deben marcarse como descontinuados en lugar de eliminarse.
- **Razón:** Mantiene el historial de ventas sin bloquear la reversión del resto de la carga (R33F).
- **Criterio de aceptación:** Tras deshacer una carga con 3 productos vendidos, esos 3 quedan descontinuados, el resto se elimina y el resultado informa ambos conteos.

#### R74F — SPA: gestionar proveedores y clientes

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** SPA
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-05, OBJ-09 · **Historias:** HU-14, HU-15 · **Versión:** 0.1 (12/12/2026)
- **Descripción:** La SPA debe ofrecer pantallas para crear, listar y editar proveedores y clientes, y un selector de proveedor en el formulario de producto.
- **Razón:** Todo lo que hace la API se opera desde la interfaz.
- **Criterio de aceptación:** Desde la SPA se crea un proveedor, se asigna a un producto y aparece en el detalle del producto.

#### R75F — SPA: registrar una orden

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** SPA
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-05, OBJ-09 · **Historias:** HU-16 · **Versión:** 0.1 (12/12/2026)
- **Descripción:** La SPA debe ofrecer un formulario de orden con selector de cliente y de vendedor, líneas de producto con cantidad y el total calculado, validando que las cantidades sean mayores que cero.
- **Razón:** Permite vender desde la interfaz.
- **Criterio de aceptación:** Con una cantidad mayor que las existencias, la SPA muestra el error que devuelve la API y no da la orden por creada.

#### R76F — SPA: consultar y gestionar órdenes

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** SPA
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-05, OBJ-09 · **Historias:** HU-17, HU-18 · **Versión:** 0.1 (12/12/2026)
- **Descripción:** La SPA debe mostrar el listado de órdenes con filtros, su detalle, y las acciones despachar y cancelar según su estado.
- **Razón:** Hace visible el ciclo de vida de la orden.
- **Criterio de aceptación:** Una orden pendiente muestra «Despachar» y «Cancelar»; una despachada no muestra ninguna de las dos.

#### R77F — SPA: reportes de ventas

- **Tipo:** Funcional · **Prioridad:** Baja · **Entrega:** Fase 2 · **Módulo:** SPA
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-05, OBJ-09 · **Historias:** HU-19 · **Versión:** 0.1 (12/12/2026)
- **Descripción:** La SPA debe mostrar los reportes de productos más vendidos y de ventas por vendedor, con sus filtros.
- **Razón:** Presenta la consulta avanzada de ventas.
- **Criterio de aceptación:** Cambiar el rango de fechas actualiza ambos reportes con los datos de la API.

#### R78F — SPA: generar productos y ver el avance

- **Tipo:** Funcional · **Prioridad:** Media · **Entrega:** Entrega 1 · **Módulo:** SPA
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-05 · **Historias:** HU-04, HU-09 · **Versión:** 0.1 (12/12/2026)
- **Descripción:** La SPA debe ofrecer una pantalla para generar N productos y mostrar el avance de la carga, consultando su estado cada pocos segundos hasta que termine.
- **Razón:** La generación es asíncrona (S-18): sin esta pantalla, el avance solo se vería consultando la API a mano.
- **Criterio de aceptación:** Al generar 100.000 productos, la barra de progreso llega a 100 % sin recargar la página y la pantalla muestra el estado final y la cantidad insertada.

#### R79F — SPA: editar y eliminar categorías

- **Tipo:** Funcional · **Prioridad:** Baja · **Entrega:** Fase 2 · **Módulo:** SPA
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-05 · **Historias:** HU-02 · **Versión:** 0.1 (12/12/2026)
- **Descripción:** La pantalla de categorías debe permitir editar y eliminar una categoría; la eliminación pide motivo.
- **Razón:** Completa la gestión de categorías desde la interfaz sobre los endpoints de edición y eliminación (R37F, R38F).
- **Criterio de aceptación:** Editar una categoría se refleja en el listado y en el selector del formulario de producto; si la API rechaza una eliminación, la pantalla muestra su motivo.

### 3.2 Requisitos no funcionales

#### R01NF — Eficiencia de la carga masiva

- **Tipo:** No funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** Carga masiva
- **Origen:** Enunciado §2 y §4 · **Objetivo(s):** OBJ-03 · **Historias:** HU-04 · **Versión:** 0.9 (12/12/2026)
- **Descripción:** La generación por lotes debe ser al menos 5 veces más rápida que insertar los productos uno por uno.
- **Razón:** El enunciado exige carga eficiente (§2) y sugiere inserciones por lotes (§4), pero no fija un tiempo; por eso se mide contra la alternativa ingenua, y una diferencia de 5 veces ya la hace evidente. La meta es 5 y no 10 porque la ventaja depende de cuánto tarde el disco en confirmar cada transacción: en el runner de GitHub Actions, que confirma rápido, se midió entre 7 y 10 veces; en el equipo de desarrollo, más de 19. ISO/IEC 25010: Eficiencia de desempeño.
- **Criterio de aceptación:** Con 10.000 productos en el mismo entorno, el tiempo por lotes es como máximo la quinta parte del de insertar uno por uno (una transacción por producto). Se reporta además el tiempo de 100.000, sin meta.

#### R02NF — Tiempo de respuesta del listado en el escenario de prueba

- **Tipo:** No funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** Infraestructura
- **Origen:** Enunciado §4; supuestos S-06 y S-07 · **Objetivo(s):** OBJ-06 · **Historias:** HU-05 · **Versión:** 0.2 (11/12/2026)
- **Descripción:** En el escenario de prueba del supuesto S-06, el listado paginado debe responder con un percentil 95 menor o igual a 300 ms.
- **Razón:** El enunciado pide soportar cargas altas (§4) sin dar cifras. El escenario y la meta son supuestos declarados (S-06, S-07), no una promesa de capacidad real. ISO/IEC 25010: Eficiencia de desempeño.
- **Criterio de aceptación:** Prueba de carga con 50 usuarios virtuales durante 60 s sobre 100.000 productos: p95 menor o igual a 300 ms y 0 % de errores.

#### R03NF — Escalado horizontal demostrable

- **Tipo:** No funcional · **Prioridad:** Media · **Entrega:** Entrega 1 · **Módulo:** DevOps
- **Origen:** Enunciado §4 · **Objetivo(s):** OBJ-06 · **Historias:** Transversal · **Versión:** 0.2 (11/12/2026)
- **Descripción:** La API debe poder ejecutarse con varias réplicas detrás de un balanceador local, sin cambios de código.
- **Razón:** El enunciado pide demostrar cómo escalar horizontalmente (§4). Se demuestra en local, porque la solución no usa nube (R33NF), y la estrategia en la nube se describe en el README (R19NF). No se promete un número de usuarios. ISO/IEC 25010: Flexibilidad (escalabilidad).
- **Criterio de aceptación:** Con `docker compose up --scale api=2` y Nginx delante, 100 peticiones alternadas responden sin errores y los registros muestran que ambas réplicas atendieron.

#### R04NF — API sin estado

- **Tipo:** No funcional · **Prioridad:** Media · **Entrega:** Entrega 1 · **Módulo:** API
- **Origen:** Derivado de R03NF · **Objetivo(s):** OBJ-06 · **Historias:** Transversal · **Versión:** 0.1 (11/12/2026)
- **Descripción:** Ninguna petición debe depender de la memoria local de una réplica; la autenticación se valida solo con el contenido del token.
- **Razón:** Condición para escalar horizontalmente (§4). ISO/IEC 25010: Flexibilidad (escalabilidad).
- **Criterio de aceptación:** Un token emitido por una réplica es aceptado por otra, y las peticiones alternadas entre 2 réplicas no fallan.

#### R05NF — Protección de las operaciones críticas

- **Tipo:** No funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** Seguridad
- **Origen:** Enunciado §5 · **Objetivo(s):** OBJ-04 · **Historias:** HU-02, HU-03, HU-04, HU-07, HU-08, HU-09, HU-10, HU-11, HU-12, HU-13 · **Versión:** 0.2 (11/12/2026)
- **Descripción:** Todas las operaciones, excepto el inicio de sesión, la salud, la documentación y la lectura de productos y categorías, deben exigir un token JWT válido: escrituras, cargas, exportación y auditoría.
- **Razón:** El enunciado exige asegurar los endpoints críticos con JWT (§5). Base: OWASP Top 10, A01: control de acceso roto [13]. ISO/IEC 25010: Seguridad.
- **Criterio de aceptación:** Sin token, con token manipulado o con token vencido, cada operación protegida responde 401 y no modifica datos.

#### R06NF — Resistencia a inyección

- **Tipo:** No funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** Infraestructura
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-04 · **Historias:** HU-05 · **Versión:** 0.2 (11/12/2026)
- **Descripción:** Los datos de entrada (búsqueda, filtros, formularios y archivos importados) deben tratarse como parámetros y nunca concatenarse en consultas.
- **Razón:** Base: OWASP Top 10, A03: inyección [13]. ISO/IEC 25010: Seguridad (integridad).
- **Criterio de aceptación:** Una búsqueda con la cadena `' OR 1=1 --` devuelve 0 resultados o 400, sin alterar ni exponer datos adicionales.

#### R07NF — Uso exclusivo de DTOs con mapeo explícito

- **Tipo:** No funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** API
- **Origen:** Enunciado §1 · **Objetivo(s):** OBJ-06 · **Historias:** Transversal · **Versión:** 0.2 (11/12/2026)
- **Descripción:** La API debe recibir y devolver únicamente DTOs, y la conversión entre entidades y DTOs debe hacerse con código de mapeo explícito.
- **Razón:** La prueba exige DTOs y mapeo explícito, sin exponer entidades (§1). ISO/IEC 25010: Mantenibilidad (modularidad).
- **Criterio de aceptación:** En la revisión del código y del esquema OpenAPI ningún controlador recibe ni devuelve tipos del Dominio, y cada conversión está en un método de mapeo escrito a mano y cubierto por pruebas unitarias.

#### R08NF — Secretos fuera del repositorio

- **Tipo:** No funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** Seguridad
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-04 · **Historias:** Transversal · **Versión:** 0.5 (12/12/2026)
- **Descripción:** La clave de firma del JWT, las credenciales y las cadenas de conexión deben leerse de variables de entorno (en desarrollo, también de User Secrets, que quedan fuera del repositorio) y no guardarse en el repositorio.
- **Razón:** El repositorio será público (§8). Base: CWE-798, uso de credenciales embebidas [14]. ISO/IEC 25010: Seguridad (confidencialidad).
- **Criterio de aceptación:** Un análisis de secretos sobre el repositorio no reporta hallazgos y los archivos de ejemplo usan valores ficticios.

#### R09NF — Contraseñas almacenadas con hash

- **Tipo:** No funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** Seguridad
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-04 · **Historias:** HU-01 · **Versión:** 0.2 (11/12/2026)
- **Descripción:** Las contraseñas deben almacenarse solo como hash con sal, mediante un algoritmo adecuado (por ejemplo PBKDF2 o bcrypt), nunca en texto claro.
- **Razón:** Base: OWASP Top 10, A02: fallas criptográficas [13]. ISO/IEC 25010: Seguridad (confidencialidad).
- **Criterio de aceptación:** La columna de contraseña de la tabla de usuarios contiene solo hashes, y el código no compara contraseñas en texto claro.

#### R10NF — Dependencias sin vulnerabilidades graves

- **Tipo:** No funcional · **Prioridad:** Media · **Entrega:** Entrega 1 · **Módulo:** DevOps
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-04, OBJ-06 · **Historias:** Transversal · **Versión:** 0.2 (11/12/2026)
- **Descripción:** Las dependencias del proyecto no deben tener vulnerabilidades conocidas de severidad alta o crítica.
- **Razón:** Base: OWASP Top 10, A06: componentes vulnerables y desactualizados [13]; seguridad de la cadena de suministro, ISO/IEC/IEEE 32675 [8].
- **Criterio de aceptación:** `dotnet list package --vulnerable --include-transitive` y `npm audit` no reportan hallazgos altos ni críticos, y se ejecutan en el pipeline.

#### R11NF — Estilo de código del back verificable

- **Tipo:** No funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** DevOps
- **Origen:** Enunciado, notas adicionales · **Objetivo(s):** OBJ-06 · **Historias:** Transversal · **Versión:** 0.2 (11/12/2026)
- **Descripción:** El código del back debe cumplir las reglas de formato del proyecto, verificadas automáticamente.
- **Razón:** La prueba pide validación de estilo en el pipeline (notas adicionales). ISO/IEC 25010: Mantenibilidad (analizabilidad).
- **Criterio de aceptación:** El comando `dotnet format --verify-no-changes` termina sin diferencias y se ejecuta en el pipeline.

#### R12NF — Pruebas unitarias automatizadas

- **Tipo:** No funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** Aplicación
- **Origen:** Enunciado §6 · **Objetivo(s):** OBJ-06 · **Historias:** Transversal · **Versión:** 0.3 (12/12/2026)
- **Descripción:** Las reglas del Dominio y los servicios de Aplicación deben tener pruebas unitarias automatizadas, ejecutadas en el pipeline.
- **Razón:** El enunciado exige pruebas unitarias (§6). La cobertura mínima, que es una meta del equipo, se separa en R41NF. ISO/IEC 25010: Mantenibilidad (capacidad de ser probado).
- **Criterio de aceptación:** El pipeline ejecuta las pruebas unitarias en cada push y todas pasan; cada servicio de Aplicación tiene al menos una prueba.

#### R13NF — Arquitectura limpia

- **Tipo:** No funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** Dominio
- **Origen:** Enunciado §1 · **Objetivo(s):** OBJ-06 · **Historias:** Transversal · **Versión:** 0.1 (11/12/2026)
- **Descripción:** Las dependencias entre proyectos deben apuntar hacia el dominio: Dominio no depende de ningún otro proyecto y Aplicación depende solo de Dominio.
- **Razón:** La prueba exige arquitectura limpia (§1). ISO/IEC 25010: Mantenibilidad (modularidad).
- **Criterio de aceptación:** La revisión de las referencias de proyecto, o una prueba de arquitectura automatizada, no encuentra dependencias hacia afuera.

#### R14NF — Despliegue repetible con docker-compose

- **Tipo:** No funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** DevOps
- **Origen:** Enunciado §7 · **Objetivo(s):** OBJ-06 · **Historias:** Transversal · **Versión:** 0.8 (12/12/2026)
- **Descripción:** El comando `docker compose up` debe levantar la base de datos, la API y la SPA sin pasos manuales adicionales, salvo copiar antes `.env.example` a `.env`, que aporta los secretos (R08NF).
- **Razón:** La prueba exige Dockerfile y docker-compose.yml (§7). ISO/IEC 25010: Flexibilidad (instalabilidad); ISO/IEC/IEEE 32675.
- **Criterio de aceptación:** Desde un clon limpio, tras copiar `.env.example` a `.env` y ejecutar el comando, la SPA carga en el navegador y la documentación de la API responde 200.

#### R15NF — Base de datos creada e inicializada automáticamente

- **Tipo:** No funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** Infraestructura
- **Origen:** Enunciado §2 · **Objetivo(s):** OBJ-06 · **Historias:** HU-01 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** En el primer arranque el sistema debe crear el esquema de la base de datos y el usuario administrador, sin pasos manuales.
- **Razón:** La prueba exige crear e inicializar la base de datos relacional (§2). ISO/IEC 25010: Flexibilidad (instalabilidad).
- **Criterio de aceptación:** Con un volumen de datos vacío, tras el arranque existen las tablas y el administrador puede iniciar sesión.

#### R16NF — Prueba de integración del flujo principal

- **Tipo:** No funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** Todos
- **Origen:** Enunciado §6 · **Objetivo(s):** OBJ-06 · **Historias:** Transversal · **Versión:** 0.1 (11/12/2026)
- **Descripción:** Debe existir al menos una prueba de integración automatizada que recorra el flujo iniciar sesión, crear categoría, crear producto y consultarlo, contra una base de datos real en contenedor.
- **Razón:** La prueba exige al menos una prueba de integración, con Testcontainers o equivalente (§6). ISO/IEC/IEEE 29119.
- **Criterio de aceptación:** La prueba pasa en el pipeline sin depender de una base de datos instalada en la máquina.

#### R17NF — Integración continua

- **Tipo:** No funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** DevOps
- **Origen:** Enunciado §7 y notas adicionales · **Objetivo(s):** OBJ-06 · **Historias:** Transversal · **Versión:** 0.2 (11/12/2026)
- **Descripción:** Debe existir un pipeline en `.github/workflows` que, en cada push y pull request, compile y pruebe el back, compile la SPA y verifique el estilo (R11NF, R22NF).
- **Razón:** La prueba exige un pipeline mínimo de GitHub Actions (§7 y notas adicionales). ISO/IEC/IEEE 32675.
- **Criterio de aceptación:** La pestaña Actions del repositorio muestra la ejecución en verde para el último commit.

#### R18NF — Tecnologías obligatorias

- **Tipo:** No funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** Todos
- **Origen:** Enunciado §1, §2 y Frontend · **Objetivo(s):** OBJ-06 · **Historias:** Transversal · **Versión:** 0.1 (11/12/2026)
- **Descripción:** El back debe desarrollarse en C# sobre .NET 7 o superior con base de datos relacional (PostgreSQL), y el front como SPA en React.
- **Razón:** La prueba exige .NET 7 o superior (§1), MySQL o PostgreSQL (§2) y React (frontend).
- **Criterio de aceptación:** Los archivos de proyecto declaran un `TargetFramework` net7.0 o superior, la cadena de conexión apunta a PostgreSQL y el front es una aplicación React.

#### R19NF — Repositorio público y README

- **Tipo:** No funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** DevOps
- **Origen:** Enunciado §1, §4 y §8 · **Objetivo(s):** OBJ-06 · **Historias:** Transversal · **Versión:** 0.1 (11/12/2026)
- **Descripción:** El código debe estar en un repositorio público de GitHub con un README que explique cómo clonar, construir y ejecutar, y que documente las decisiones arquitectónicas y el escalado horizontal en la nube.
- **Razón:** La prueba exige entrega en repositorio público e instrucciones claras (§1, §4 y §8). ISO/IEC/IEEE 42010.
- **Criterio de aceptación:** Una persona ajena al proyecto logra ejecutar el sistema siguiendo solo el README.

#### R20NF — Aislamiento de dependencias en las pruebas unitarias

- **Tipo:** No funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** Aplicación
- **Origen:** Enunciado §6 · **Objetivo(s):** OBJ-06 · **Historias:** Transversal · **Versión:** 0.1 (11/12/2026)
- **Descripción:** Las pruebas unitarias deben reemplazar las dependencias externas (base de datos, reloj y generador aleatorio) por dobles de prueba (mocks o stubs).
- **Razón:** El enunciado pide mock de dependencias (§6). Permite probar la lógica sin infraestructura. ISO/IEC 25010: Mantenibilidad (capacidad de ser probado).
- **Criterio de aceptación:** El proyecto de pruebas unitarias se ejecuta completo sin Docker ni base de datos disponibles.

#### R21NF — Construcción de las imágenes Docker en el pipeline

- **Tipo:** No funcional · **Prioridad:** Baja · **Entrega:** Entrega 1 · **Módulo:** DevOps
- **Origen:** Enunciado, notas adicionales (opcional) · **Objetivo(s):** OBJ-06 · **Historias:** Transversal · **Versión:** 0.1 (11/12/2026)
- **Descripción:** El pipeline debe construir las imágenes Docker de la API y de la SPA.
- **Razón:** El enunciado lo menciona como opcional; detecta un Dockerfile roto antes de la entrega. ISO/IEC/IEEE 32675 [8].
- **Criterio de aceptación:** El paso de construcción de imágenes aparece en verde en la pestaña Actions.

#### R22NF — Estilo de código de la SPA verificable

- **Tipo:** No funcional · **Prioridad:** Media · **Entrega:** Entrega 1 · **Módulo:** DevOps
- **Origen:** Enunciado, notas adicionales · **Objetivo(s):** OBJ-06 · **Historias:** Transversal · **Versión:** 0.1 (11/12/2026)
- **Descripción:** El código de la SPA debe cumplir las reglas de ESLint del proyecto, verificadas en el pipeline.
- **Razón:** Las notas adicionales piden validar el estilo del proyecto, que incluye el front. ISO/IEC 25010: Mantenibilidad (analizabilidad).
- **Criterio de aceptación:** `npm run lint` termina sin errores y se ejecuta en el pipeline.

#### R23NF — Transacción por lote

- **Tipo:** No funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** Carga masiva
- **Origen:** Decisión del equipo (refina §4) · **Objetivo(s):** OBJ-08, OBJ-03 · **Historias:** HU-04, HU-12 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** Cada lote de una carga debe confirmarse en una transacción que incluya sus productos y la actualización del avance de la carga.
- **Razón:** «Lote confirmado» y «filas guardadas» nunca discrepan, y un lote interrumpido no deja filas a medias (atomicidad). Las transacciones cortas, en lugar de una gigante, permiten escalar a millones de registros. ISO/IEC 25010: Fiabilidad.
- **Criterio de aceptación:** Al interrumpir una carga, el número de productos de la carga es exactamente lotes confirmados × tamaño de lote.

#### R24NF — Recuperación tras una caída

- **Tipo:** No funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Carga masiva
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-08 · **Historias:** HU-09 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** Si la API se detiene durante una carga, al reiniciarse debe retomarla desde el lote siguiente al último confirmado.
- **Razón:** Las transacciones protegen los datos, pero no el trabajo pendiente; la tabla de cargas actúa como cola durable. ISO/IEC 25010: Fiabilidad (recuperabilidad).
- **Criterio de aceptación:** Durante una carga de 100.000 se ejecuta `docker kill` sobre la API y luego se reinicia: la carga termina Completada con exactamente 100.000 productos y sin duplicados.

#### R25NF — Sin duplicados al reintentar o reanudar

- **Tipo:** No funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Carga masiva
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-08 · **Historias:** HU-09, HU-10 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** Reintentar o reanudar una carga nunca debe crear productos duplicados: la base de datos debe rechazar dos productos con la misma carga y la misma posición.
- **Razón:** Es la defensa final si fallan las demás protecciones (idempotencia).
- **Criterio de aceptación:** Forzar el reproceso de un lote ya confirmado no aumenta el conteo de la carga.

#### R26NF — Exclusión entre réplicas

- **Tipo:** No funcional · **Prioridad:** Baja · **Entrega:** Entrega 1 · **Módulo:** Carga masiva
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-06, OBJ-08 · **Historias:** HU-09 · **Versión:** 0.5 (12/12/2026)
- **Descripción:** Con varias réplicas, cada carga debe ser procesada por una sola réplica a la vez.
- **Razón:** Con la tabla de cargas como cola, `FOR UPDATE SKIP LOCKED` hace que cada réplica tome una carga distinta sin bloquear a las demás (S-18).
- **Criterio de aceptación:** Con 3 réplicas y 3 cargas registradas a la vez, cada carga muestra una sola réplica en ProcessedBy y el conteo final de cada una es exacto.

#### R27NF — Memoria acotada en cargas y exportaciones

- **Tipo:** No funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Carga masiva
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-06 · **Historias:** HU-04, HU-13 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** La memoria que usa la API durante una carga o una exportación debe depender del tamaño de lote, no de la cantidad total de registros.
- **Razón:** Permite pasar de 100.000 a millones de registros sin que la API se quede sin memoria. ISO/IEC 25010: Eficiencia de desempeño (utilización de recursos).
- **Criterio de aceptación:** Con el mismo tamaño de lote, el pico de memoria de la API con N = 1.000.000 difiere en menos del 20 % del pico con N = 100.000 (margen para el ruido de la medición).

#### R28NF — Registro de auditoría inalterable

- **Tipo:** No funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Auditoría
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-07 · **Historias:** HU-11 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** La API no debe poder modificar ni borrar eventos de auditoría: su usuario de base de datos solo tiene permiso de insertar y consultar en esa tabla.
- **Razón:** Un registro que se puede alterar no sirve como evidencia. Base: ISO/IEC 25010, Seguridad (integridad y no repudio) [4].
- **Criterio de aceptación:** Un UPDATE o DELETE sobre la tabla de auditoría ejecutado con el usuario de la API es rechazado por la base de datos.

#### R29NF — Atomicidad entre operación y auditoría

- **Tipo:** No funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Auditoría
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-07 · **Historias:** HU-11 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** Cada operación exitosa y su evento de auditoría deben guardarse en la misma transacción; si la operación falla, se revierte y el evento de fallo se guarda en una transacción aparte.
- **Razón:** No hay cambios sin rastro ni rastros de cambios que no ocurrieron, y el rollback no borra la evidencia del fallo.
- **Criterio de aceptación:** Al forzar un error después de escribir un producto, no queda el producto ni un evento de éxito, pero sí un evento de fallo.

#### R30NF — Registros sin datos sensibles

- **Tipo:** No funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** Seguridad
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-04, OBJ-07 · **Historias:** HU-11 · **Versión:** 0.2 (12/12/2026)
- **Descripción:** Los registros de la aplicación, y los eventos de auditoría cuando existan, no deben contener contraseñas, tokens ni cadenas de conexión.
- **Razón:** Base: OWASP Top 10, A09 [13]. ISO/IEC 25010: Seguridad (confidencialidad).
- **Criterio de aceptación:** Tras ejecutar la batería de pruebas, buscar la contraseña y el token de prueba en los registros de la aplicación (y en la tabla de auditoría, cuando exista) no da resultados.

#### R31NF — Entradas inválidas sin error 500

- **Tipo:** No funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** API
- **Origen:** Enunciado, introducción («robusta»), refinado · **Objetivo(s):** OBJ-06 · **Historias:** Transversal · **Versión:** 0.1 (11/12/2026)
- **Descripción:** Ante entradas inválidas o mal formadas, la API debe responder con un código 4xx y un mensaje que indique el problema, nunca con 500.
- **Razón:** Concreta el «robusta» del enunciado de forma verificable. ISO/IEC 25010: Fiabilidad (tolerancia a fallos).
- **Criterio de aceptación:** Una batería de pruebas con valores límite y entradas mal formadas (JSON inválido, tipos erróneos, identificadores negativos, textos excesivos) produce 0 respuestas 500.

#### R32NF — Degradación controlada ante caída de la base de datos

- **Tipo:** No funcional · **Prioridad:** Media · **Entrega:** Entrega 1 · **Módulo:** Infraestructura
- **Origen:** Enunciado, introducción («robusta»), refinado · **Objetivo(s):** OBJ-06 · **Historias:** Transversal · **Versión:** 0.1 (11/12/2026)
- **Descripción:** Si la base de datos deja de estar disponible, la API debe responder 503 sin caerse, y volver a funcionar sin reiniciarse cuando la base de datos regrese.
- **Razón:** Concreta el «robusta» del enunciado. ISO/IEC 25010: Fiabilidad (tolerancia a fallos y recuperabilidad).
- **Criterio de aceptación:** Al detener el contenedor de la base de datos, `GET /health` y el listado responden 503; al levantarlo, responden 200 sin reiniciar la API.

#### R33NF — Ejecución completamente local

- **Tipo:** No funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** Todos
- **Origen:** Restricción del entorno del autor · **Objetivo(s):** OBJ-06 · **Historias:** Transversal · **Versión:** 0.1 (11/12/2026)
- **Descripción:** La solución debe ejecutarse completamente en un equipo local, sin servicios de nube; solo se usa GitHub para el repositorio y el pipeline que exige el enunciado.
- **Razón:** Restricción del entorno del autor (supuesto S-14). La nube solo se describe en el README.
- **Criterio de aceptación:** Con las imágenes ya descargadas y sin conexión a internet, `docker compose up` levanta el sistema y todas sus funciones operan.

#### R34NF — Fuentes de datos intercambiables

- **Tipo:** No funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Aplicación
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-06 · **Historias:** HU-04, HU-12 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** La carga masiva debe recibir los productos a través de una interfaz (puerto) común, de modo que un formato nuevo solo requiera un adaptador nuevo, sin cambiar Dominio ni Aplicación.
- **Razón:** El generador y el CSV son adaptadores del mismo puerto; JSON u otros formatos quedan como extensión. ISO/IEC 25010: Mantenibilidad (modificabilidad); principio abierto/cerrado.
- **Criterio de aceptación:** El servicio de carga depende solo de la interfaz de fuente de datos, y el generador y el importador CSV la implementan sin condicionales por formato en el servicio.

#### R35NF — Parámetros configurables

- **Tipo:** No funcional · **Prioridad:** Media · **Entrega:** Entrega 1 · **Módulo:** Infraestructura
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-06 · **Historias:** Transversal · **Versión:** 0.1 (11/12/2026)
- **Descripción:** Los valores supuestos deben leerse de la configuración: tamaño de lote, cantidad máxima por carga, tope de errores, tamaño máximo de página, expiración del token, duración de la caché y límite de tasa.
- **Razón:** Si un supuesto resulta falso (S-09), se cambia una variable de entorno en lugar del código.
- **Criterio de aceptación:** Cambiar el tamaño máximo de página por variable de entorno y reiniciar cambia el límite sin recompilar.

#### R36NF — Caché de consultas frecuentes

- **Tipo:** No funcional · **Prioridad:** Media · **Entrega:** Entrega 1 · **Módulo:** Infraestructura
- **Origen:** Enunciado §4 · **Objetivo(s):** OBJ-06 · **Historias:** HU-02, HU-06 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** Las consultas de categorías y del detalle de producto deben servirse desde una caché en memoria con expiración corta, que se invalida en la réplica que realiza una escritura.
- **Razón:** El enunciado sugiere caché para cargas altas (§4). Con varias réplicas, otra réplica puede mostrar un dato anterior hasta que la caché expire (por defecto 30 s); se acepta y documenta, y una caché compartida (Redis) queda como camino de escalado.
- **Criterio de aceptación:** La segunda consulta del mismo detalle no llega a la base de datos (visible en los registros); tras actualizar el producto en la misma réplica, la consulta devuelve el dato nuevo.

#### R37NF — CORS restringido al origen de la SPA

- **Tipo:** No funcional · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** Seguridad
- **Origen:** Derivado de R14F · **Objetivo(s):** OBJ-04, OBJ-05 · **Historias:** Transversal · **Versión:** 0.1 (11/12/2026)
- **Descripción:** La API debe aceptar llamadas desde el navegador solo cuando provienen del origen configurado de la SPA.
- **Razón:** La SPA y la API corren en orígenes distintos: sin CORS el navegador bloquea las llamadas, y con CORS abierto cualquier sitio podría usar la API. Base: OWASP Top 10, A05: configuración de seguridad incorrecta [13].
- **Criterio de aceptación:** Una llamada desde el origen de la SPA funciona; una desde otro origen es bloqueada por el navegador.

#### R38NF — Errores en formato estándar

- **Tipo:** No funcional · **Prioridad:** Media · **Entrega:** Entrega 1 · **Módulo:** API
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-01 · **Historias:** Transversal · **Versión:** 0.1 (11/12/2026)
- **Descripción:** Todas las respuestas de error deben usar el formato Problem Details (RFC 9457), con el detalle de cada campo inválido cuando aplique.
- **Razón:** Los clientes y procesos que consumen la API pueden tratar todos los errores de la misma forma [17].
- **Criterio de aceptación:** Las respuestas 400, 401, 404, 409 y 503 de la batería de pruebas tienen el tipo de contenido `application/problem+json`.

#### R39NF — Búsqueda, ordenamiento y páginas profundas dentro de la meta

- **Tipo:** No funcional · **Prioridad:** Media · **Entrega:** Entrega 1 · **Módulo:** Infraestructura
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-06 · **Historias:** HU-05 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** La búsqueda por nombre, el ordenamiento y las últimas páginas del listado deben cumplir la misma meta de tiempo de R02NF.
- **Razón:** Sin índices, la búsqueda parcial y el ordenamiento recorren los 100.000 registros. El diseño usa un índice de trigramas para la búsqueda y B-tree para categoría, precio y nombre (ADR). La paginación por cursor queda como mejora para millones de registros.
- **Criterio de aceptación:** El escenario de R02NF repetido buscando «serv», ordenando por nombre y por precio, y pidiendo la última página: p95 ≤ 300 ms.

#### R40NF — Límite de tasa de peticiones

- **Tipo:** No funcional · **Prioridad:** Media · **Entrega:** Entrega 1 · **Módulo:** DevOps
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-04, OBJ-06 · **Historias:** Transversal · **Versión:** 0.2 (12/12/2026)
- **Descripción:** La API debe limitar la cantidad de peticiones por cliente en un intervalo, con un límite más estricto para el inicio de sesión.
- **Razón:** Evita que un cliente agote los recursos o pruebe contraseñas por fuerza bruta. Se aplica en Nginx, para que el límite sea uno solo aunque haya varias réplicas. Base: OWASP API Security Top 10, API4: consumo de recursos sin restricción [16].
- **Criterio de aceptación:** Al superar el límite configurado, las peticiones siguientes responden 429 hasta que termina el intervalo.

#### R41NF — Cobertura mínima de pruebas unitarias

- **Tipo:** No funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Aplicación
- **Origen:** Decisión del equipo (supuesto S-08) · **Objetivo(s):** OBJ-06 · **Historias:** Transversal · **Versión:** 0.1 (12/12/2026)
- **Descripción:** Las pruebas unitarias deben cubrir al menos el 70 % de las líneas de Dominio y Aplicación.
- **Razón:** El enunciado no fija una cobertura; el 70 % es una meta del equipo (S-08). ISO/IEC 25010: Mantenibilidad (capacidad de ser probado).
- **Criterio de aceptación:** El reporte de cobertura del pipeline muestra 70 % o más en Dominio y Aplicación.

#### R42NF — Atomicidad de la orden de compra

- **Tipo:** No funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Ventas
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-09 · **Historias:** HU-16, HU-17 · **Versión:** 0.1 (12/12/2026)
- **Descripción:** Registrar o cancelar una orden debe ser una sola transacción que incluya la orden, sus líneas y las existencias de todos sus productos.
- **Razón:** Nunca debe quedar una orden sin descuento de existencias ni un descuento sin orden. ISO/IEC 25010: Fiabilidad.
- **Criterio de aceptación:** Al forzar un error en la última línea de una orden de 3 líneas, no queda la orden ni cambia ninguna existencia.

#### R43NF — Existencias nunca negativas con concurrencia

- **Tipo:** No funcional · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Ventas
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-09 · **Historias:** HU-16, HU-20 · **Versión:** 0.1 (12/12/2026)
- **Descripción:** Cuando varias órdenes compiten por las mismas unidades, el descuento debe hacerse con una actualización condicional que solo resta si alcanzan las existencias.
- **Razón:** Evita vender más de lo que hay sin bloquear la tabla completa. ISO/IEC 25010: Fiabilidad.
- **Criterio de aceptación:** Con 20 órdenes simultáneas por la última unidad de un producto, exactamente 1 tiene éxito, las demás responden 409 y las existencias quedan en 0.

#### R44NF — Tiempo de respuesta de los reportes

- **Tipo:** No funcional · **Prioridad:** Baja · **Entrega:** Fase 2 · **Módulo:** Ventas
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-09 · **Historias:** HU-19 · **Versión:** 0.1 (12/12/2026)
- **Descripción:** Los reportes de ventas deben responder con un percentil 95 menor o igual a 1 s sobre 100.000 líneas de detalle.
- **Razón:** Hasta 1 s el usuario no pierde el hilo [15]. Requiere índices en OrderDetails.ProductID y Orders.OrderDate. ISO/IEC 25010: Eficiencia de desempeño.
- **Criterio de aceptación:** Con 100.000 líneas generadas (R71F), 20 consultas de cada reporte dan un p95 ≤ 1 s.

#### R45NF — Aislamiento de registros fallidos dentro de un lote

- **Tipo:** No funcional · **Prioridad:** Baja · **Entrega:** Fase 2 · **Módulo:** Carga masiva
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-08 · **Historias:** HU-09, HU-12 · **Versión:** 0.1 (12/12/2026)
- **Descripción:** Si la base de datos rechaza un lote por los datos de alguno de sus registros, el sistema debe reprocesar ese lote en partes más pequeñas hasta aislar los registros que fallan, guardar los válidos y registrar los inválidos con su posición exacta.
- **Razón:** Una fila mala no debe descartar las otras 4.999 del lote, y el error debe decir exactamente en qué fila está (R30F).
- **Criterio de aceptación:** Un CSV de 10.000 filas con una fila inválida en la posición 7.342 termina con 9.999 productos guardados y un único error registrado en la posición 7.342.

#### R46NF — Trazabilidad de las interrupciones

- **Tipo:** No funcional · **Prioridad:** Baja · **Entrega:** Fase 2 · **Módulo:** Carga masiva
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-08, OBJ-07 · **Historias:** HU-09 · **Versión:** 0.1 (12/12/2026)
- **Descripción:** Cada vez que una carga se reanuda tras una caída, el sistema debe registrar un evento con el lote interrumpido y su rango de filas, y aumentar el contador de reanudaciones.
- **Razón:** Una caída no la causa una fila: lo que hay que saber es qué lote se revirtió y desde dónde se siguió.
- **Criterio de aceptación:** Tras un `docker kill` durante el lote 5 con lotes de 5.000, existe un evento que indica «lote 5, filas 20.001 a 25.000» y el contador de reanudaciones vale 1.

### 3.3 Requisitos de información

#### R01I — Datos del producto

- **Tipo:** Información · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** Dominio
- **Origen:** Enunciado (modelo de datos) · **Objetivo(s):** OBJ-02 · **Historias:** HU-03 · **Versión:** 0.5 (12/12/2026)
- **Descripción:** El sistema debe almacenar de cada producto: identificador, nombre, categoría, cantidad por unidad, precio unitario, unidades en existencia, unidades en pedido, nivel de reorden, indicador de descontinuado, proveedor (opcional) y la carga masiva que lo creó (opcional) (atributos y tipos en la Tabla ED-01).
- **Razón:** Modelo de datos del enunciado (tabla Products de Northwind) con todos sus atributos. SupplierID es una llave foránea opcional (no está en negrita en el modelo); la entrega 1 crea la columna y la deja vacía (S-03). ProductName y CategoryID están indexados en el modelo (I3, I1, I2) (supuesto S-16).
- **Criterio de aceptación:** El esquema de la base de datos contiene las columnas y restricciones del elemento ED-01: nombre obligatorio de hasta 40 caracteres; precio, existencias, pedido, reorden y descontinuado opcionales, como en el modelo, con 0 o falso por defecto, y los valores numéricos mayores o iguales a 0 cuando existen.

#### R02I — Datos de la categoría

- **Tipo:** Información · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** Dominio
- **Origen:** Enunciado (modelo de datos) · **Objetivo(s):** OBJ-02 · **Historias:** HU-02 · **Versión:** 0.4 (12/12/2026)
- **Descripción:** El sistema debe almacenar de cada categoría: identificador, nombre único, descripción opcional e imagen como dirección URL (atributos y tipos en la Tabla ED-02).
- **Razón:** Modelo de datos del enunciado (tabla Categories de Northwind), donde CategoryName tiene restricción única (U1); la imagen se guarda como URL para no almacenar binarios (S-04, S-16).
- **Criterio de aceptación:** El esquema contiene las columnas y restricciones del elemento ED-02: nombre único de hasta 15 caracteres, descripción sin límite de longitud y URL de hasta 500.

#### R03I — Relación entre producto y categoría

- **Tipo:** Información · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** Dominio
- **Origen:** Enunciado (modelo de datos) · **Objetivo(s):** OBJ-02 · **Historias:** HU-03, HU-04 · **Versión:** 0.5 (12/12/2026)
- **Descripción:** Cada producto debe referenciar una categoría existente: la base de datos rechaza una categoría inexistente (llave foránea) y la API rechaza un producto sin categoría o con una categoría inexistente.
- **Razón:** Integridad referencial del modelo del enunciado (Products.CategoryID hacia Categories.CategoryID). El modelo permite CategoryID nulo y la columna lo conserva; la obligatoriedad es una regla de la API (S-15, S-19).
- **Criterio de aceptación:** Insertar en la base de datos un producto con una categoría inexistente es rechazado por la llave foránea; crear por la API un producto sin categoría o con una categoría inexistente responde 400.

#### R04I — Volumen de datos

- **Tipo:** Información · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** Infraestructura
- **Origen:** Enunciado §2 · **Objetivo(s):** OBJ-03 · **Historias:** HU-04 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** El sistema debe almacenar y consultar al menos 100.000 productos sin superar los tiempos definidos en R02NF.
- **Razón:** La prueba exige cargar 100.000 productos (§2).
- **Criterio de aceptación:** Con 100.000 productos cargados el conteo total es 100.000 y se cumple el criterio de medición de R02NF.

#### R05I — Valores de los productos generados

- **Tipo:** Información · **Prioridad:** Media · **Entrega:** Entrega 1 · **Módulo:** Aplicación
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-03 · **Historias:** HU-04 · **Versión:** 0.5 (12/12/2026)
- **Descripción:** Los productos aleatorios deben tener valores verosímiles: nombre coherente con su categoría (equipos para SERVIDORES, como «Servidor rack 2U 64 GB»; servicios mensuales para CLOUD, como «Máquina virtual 4 vCPU»), precio en pesos colombianos, sin centavos, entre 100.000 y 99.999.999, existencias entre 0 y 1.000, unidades en pedido entre 0 y 100, nivel de reorden entre 0 y 50 y descontinuado falso en al menos el 90 % de los casos.
- **Razón:** La prueba pide generar productos aleatorios (§3); los rangos los define el equipo para que los filtros y las pruebas sean significativos.
- **Criterio de aceptación:** Una consulta de agregados sobre los 100.000 productos generados confirma que todos los valores están dentro de los rangos, y una muestra de 20 productos por categoría tiene nombres del tipo de su categoría.

#### R06I — Datos del usuario administrador

- **Tipo:** Información · **Prioridad:** Alta · **Entrega:** Entrega 1 · **Módulo:** Seguridad
- **Origen:** Derivado de R01F · **Objetivo(s):** OBJ-04 · **Historias:** HU-01 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** El sistema debe almacenar el usuario administrador con identificador, nombre de usuario único y hash de contraseña (atributos en ED-03).
- **Razón:** Necesario para el login con JWT (§5); no se gestionan usuarios adicionales en esta versión.
- **Criterio de aceptación:** Tras el primer arranque existe exactamente un usuario administrador con nombre de usuario único.

#### R07I — Datos del evento de auditoría

- **Tipo:** Información · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Auditoría
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-07 · **Historias:** HU-11 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** El sistema debe almacenar de cada evento: usuario, acción, entidad e identificador, fecha y hora en UTC, IP, cliente, identificador de correlación, réplica, valores anteriores y nuevos, motivo y resultado (atributos en ED-04).
- **Razón:** Soporta R22F a R27F.
- **Criterio de aceptación:** El esquema contiene las columnas del elemento ED-04; la fecha se guarda en UTC y los valores anteriores y nuevos en formato JSON.

#### R08I — Autoría y control del producto

- **Tipo:** Información · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Dominio
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-07, OBJ-08 · **Historias:** HU-03, HU-04, HU-07 · **Versión:** 0.4 (12/12/2026)
- **Descripción:** Cada producto debe guardar quién lo creó y cuándo, quién lo modificó por última vez y cuándo, su posición dentro de la carga que lo creó, y una versión para la concurrencia optimista (atributos en ED-01).
- **Razón:** Cada producto dice quién lo hizo sin crear un evento por producto en las cargas; la carga y la posición permiten deshacer y evitar duplicados (R33F, R25NF).
- **Criterio de aceptación:** Tras una carga, todos sus productos tienen creador, fecha y una posición única dentro de la carga.

#### R09I — Datos de la carga masiva

- **Tipo:** Información · **Prioridad:** Media · **Entrega:** Entrega 1 · **Módulo:** Carga masiva
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-08 · **Historias:** HU-09, HU-10 · **Versión:** 0.5 (12/12/2026)
- **Descripción:** El sistema debe guardar de cada carga: quién la solicitó y cuándo, el origen, la cantidad, el tamaño de lote, los lotes totales y confirmados, los productos insertados, el estado, la réplica que la procesa y sus fechas de inicio y fin (atributos en la Tabla ED-05, sin los marcados como fase 2).
- **Razón:** La carga es un proceso con estado propio que se procesa en segundo plano y se consulta (S-18).
- **Criterio de aceptación:** En la entrega 1 el estado solo toma los valores Pendiente, En proceso, Completada o Fallida, y solo cambia por las transiciones de el diagrama de estados de la carga.

#### R10I — Datos de los errores de carga

- **Tipo:** Información · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Carga masiva
- **Origen:** Decisión del equipo · **Objetivo(s):** OBJ-08 · **Historias:** HU-09 · **Versión:** 0.1 (11/12/2026)
- **Descripción:** De cada error de carga se debe guardar la carga, la posición del registro, el lote, el campo, un código y el mensaje (atributos en ED-06).
- **Razón:** Responde cuál registro falló y por qué (R30F).
- **Criterio de aceptación:** El esquema contiene las columnas del elemento ED-06 y cada error referencia una carga existente.

#### R11I — Datos del proveedor

- **Tipo:** Información · **Prioridad:** Media · **Entrega:** Entrega 1 · **Módulo:** Dominio
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-09 · **Historias:** HU-14 · **Versión:** 0.5 (12/12/2026)
- **Descripción:** El sistema debe almacenar de cada proveedor: identificador, nombre de la empresa, contacto, cargo del contacto, dirección, ciudad, región, código postal, país, teléfono, fax y página web (atributos en ED-07).
- **Razón:** Tabla Suppliers del modelo del enunciado, con todas sus columnas (S-19), a la que apunta Products.SupplierID. En la entrega 1 se crea la tabla sin endpoints ni pantallas (S-03).
- **Criterio de aceptación:** El esquema contiene las columnas del elemento ED-07, con el nombre de la empresa obligatorio.

#### R12I — Datos del cliente

- **Tipo:** Información · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Dominio
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-09 · **Historias:** HU-15 · **Versión:** 0.5 (12/12/2026)
- **Descripción:** El sistema debe almacenar de cada cliente: identificador, nombre de la empresa, contacto, cargo del contacto, dirección, ciudad, región, código postal, país, teléfono y fax (atributos en ED-08).
- **Razón:** Tabla Customers del modelo del enunciado, con todas sus columnas (S-19, S-22).
- **Criterio de aceptación:** El esquema contiene las columnas del elemento ED-08, con el nombre obligatorio.

#### R13I — Datos del empleado y su jerarquía

- **Tipo:** Información · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Dominio
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-09 · **Historias:** HU-16 · **Versión:** 0.5 (12/12/2026)
- **Descripción:** El sistema debe almacenar de cada empleado: identificador, apellidos, nombres, cargo, tratamiento, fechas de nacimiento y de ingreso, dirección, ciudad, región, código postal, país, teléfono de la casa, extensión, foto, notas y jefe (ReportsTo), y sembrar un jefe y al menos tres vendedores (atributos en ED-09).
- **Razón:** Tabla Employees del modelo del enunciado, con todas sus columnas (S-19) y su relación consigo misma (S-20). La foto se guarda como URL (S-04).
- **Criterio de aceptación:** Tras el primer arranque existen el jefe y los vendedores, y cada vendedor referencia al jefe.

#### R14I — Datos de la transportadora

- **Tipo:** Información · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Dominio
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-09 · **Historias:** HU-17 · **Versión:** 0.1 (12/12/2026)
- **Descripción:** El sistema debe almacenar de cada transportadora su identificador, nombre y teléfono, y sembrar al menos tres con nombres ficticios (atributos en ED-10).
- **Razón:** Tabla Shippers del modelo (S-20).
- **Criterio de aceptación:** Tras el primer arranque existen al menos tres transportadoras.

#### R15I — Datos de la orden

- **Tipo:** Información · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Dominio
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-09 · **Historias:** HU-16, HU-17 · **Versión:** 0.5 (12/12/2026)
- **Descripción:** El sistema debe almacenar de cada orden: cliente, vendedor, fechas de orden, requerida y de envío, transportadora, flete, nombre, dirección, ciudad, región, código postal y país de envío, y estado (atributos en ED-11).
- **Razón:** Tabla Orders del modelo del enunciado, con todas sus columnas (S-19) y un estado agregado para poder cancelar (S-23, S-24).
- **Criterio de aceptación:** El esquema contiene las columnas del elemento ED-11; el estado solo toma los valores Pendiente, Despachada o Cancelada.

#### R16I — Datos del detalle de la orden

- **Tipo:** Información · **Prioridad:** Media · **Entrega:** Fase 2 · **Módulo:** Dominio
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-09 · **Historias:** HU-16 · **Versión:** 0.1 (12/12/2026)
- **Descripción:** El sistema debe almacenar de cada línea: orden, producto, precio unitario al momento de la venta, cantidad y descuento, con llave compuesta (orden, producto) (atributos en ED-12).
- **Razón:** Tabla Order Details del modelo. El precio del detalle es histórico, no una copia del precio actual, por eso no rompe la normalización.
- **Criterio de aceptación:** Cambiar después el precio de un producto no altera el total de las órdenes anteriores; la cantidad es mayor que 0 y el descuento está entre 0 y 1.

#### R17I — Relación entre producto y proveedor

- **Tipo:** Información · **Prioridad:** Media · **Entrega:** Entrega 1 · **Módulo:** Dominio
- **Origen:** Decisión del equipo (modelo del enunciado) · **Objetivo(s):** OBJ-09 · **Historias:** HU-14 · **Versión:** 0.1 (12/12/2026)
- **Descripción:** Cada producto puede referenciar un proveedor existente; la referencia es opcional y la base de datos garantiza la integridad referencial.
- **Razón:** Products.SupplierID del modelo, que no está en negrita: es opcional.
- **Criterio de aceptación:** Insertar en la base de datos un producto con un proveedor inexistente es rechazado por la llave foránea; un producto sin proveedor se guarda con el campo vacío.

## 4. Validación de requisitos

| Criterio | Cómo se valida | Estado |
|---|---|---|
| Atómico | Cada requisito tiene un solo propósito; los compuestos se dividieron. | Revisión del autor |
| Correcto | Cada requisito tiene un origen (Anexo A) y su campo Razón lo justifica. | Verificado automáticamente (origen) y revisión del autor |
| No ambiguo | Términos definidos en el glosario; adjetivos como «robusta» o «escalable» se refinan en criterios medibles. | Revisión del autor; pendiente revisión por pares |
| Completo | Todos los campos de la plantilla están diligenciados y cada línea del enunciado tiene al menos un requisito (Anexo B). | Verificado automáticamente |
| Consistente | Sin contradicciones entre requisitos ni con los supuestos; ningún requisito de la entrega 1 depende de uno de la fase 2. | Verificado automáticamente (dependencias entre entregas) y revisión del autor |
| Clasificado por importancia | Todos tienen prioridad Alta, Media o Baja según el esquema de priorización. | Verificado automáticamente |
| Verificable | Todos tienen un criterio de medición no vacío. | Verificado automáticamente |
| Modificable | Un cambio se hace en un solo lugar; los valores supuestos son configurables (R35NF). | Revisión del autor |
| Trazable | Todos tienen origen, historia de usuario (o «Transversal») y objetivo (Anexo A). | Verificado automáticamente |
| Asociado a una versión | Todos tienen versión y fecha; los modificados en esta revisión están en 0.2. | Verificado automáticamente |
| No redundante | Identificadores únicos; cada requisito aparece una sola vez. | Verificado automáticamente |
| Preciso | Valores numéricos y respuestas esperadas explícitos; las cifras sin base del enunciado se declaran como supuestos. | Revisión del autor |

## Anexo A. Matriz de trazabilidad

| Requisito | Nombre | Origen | Objetivo(s) | Historias | Entrega |
|---|---|---|---|---|---|
| R01F | Autenticar al administrador | Enunciado §5 y Frontend | OBJ-04 | HU-01 | 1 |
| R02F | Crear categorías | Enunciado §2 y §3 | OBJ-02 | HU-02 | 1 |
| R03F | Listar categorías | Derivado de R19F | OBJ-02 | HU-02, HU-03, HU-07 | 1 |
| R04F | Crear un producto | Derivado de R19F | OBJ-02 | HU-03 | 1 |
| R05F | Generar productos aleatorios en forma masiva | Enunciado §2 y §3 | OBJ-03 | HU-04 | 1 |
| R06F | Asociar los productos generados a SERVIDORES y CLOUD | Enunciado §2 | OBJ-03 | HU-04 | 1 |
| R07F | Listar productos con paginación | Enunciado §3 | OBJ-01 | HU-05 | 1 |
| R08F | Filtrar productos por categoría | Enunciado §3 (criterio: equipo) | OBJ-01 | HU-05 | 1 |
| R09F | Filtrar productos por rango de precio | Enunciado §3 (criterio: equipo) | OBJ-01 | HU-05 | 1 |
| R10F | Buscar productos por nombre | Enunciado §3 | OBJ-01 | HU-05 | 1 |
| R11F | Consultar el detalle de un producto con la imagen de su categoría | Enunciado §3 | OBJ-01 | HU-06 | 1 |
| R12F | Actualizar un producto | Enunciado §3 | OBJ-02 | HU-07 | 1 |
| R13F | Eliminar un producto | Enunciado §3 | OBJ-02 | HU-08 | 1 |
| R14F | SPA: iniciar sesión | Enunciado, Frontend | OBJ-05, OBJ-04 | HU-01 | 1 |
| R15F | SPA: guardar el token en localStorage | Enunciado, Frontend | OBJ-05, OBJ-04 | HU-01 | 1 |
| R16F | SPA: adjuntar el token en cada petición | Enunciado, Frontend | OBJ-05, OBJ-04 | HU-03, HU-07, HU-08 | 1 |
| R17F | SPA: proteger las pantallas | Enunciado, Frontend | OBJ-04, OBJ-05 | HU-05 | 1 |
| R18F | SPA: listado de productos con filtros y ordenamiento | Enunciado, Frontend; mensaje de la evaluación | OBJ-05 | HU-05 | 1 |
| R19F | SPA: crear un producto con formulario validado | Enunciado, Frontend | OBJ-05 | HU-03 | 1 |
| R20F | SPA: editar un producto con formulario validado | Enunciado, Frontend | OBJ-05 | HU-07 | 1 |
| R21F | SPA: navegación entre pantallas | Enunciado, Frontend | OBJ-05 | HU-05 | 1 |
| R22F | Registrar la auditoría de las operaciones | Decisión del equipo | OBJ-07 | HU-02, HU-03, HU-04, HU-07, HU-08, HU-10, HU-11 | F2 |
| R23F | Registrar los inicios de sesión | Decisión del equipo | OBJ-07, OBJ-04 | HU-01, HU-11 | F2 |
| R24F | Registrar los valores anteriores y nuevos | Decisión del equipo | OBJ-07 | HU-07, HU-08, HU-11 | F2 |
| R25F | Exigir motivo en toda eliminación | Decisión del equipo | OBJ-07 | HU-02, HU-08, HU-10 | F2 |
| R26F | Registrar un motivo opcional al actualizar | Decisión del equipo | OBJ-07 | HU-07 | F2 |
| R27F | Consultar la auditoría | Decisión del equipo | OBJ-07 | HU-11 | F2 |
| R28F | Consultar el estado de una carga | Decisión del equipo | OBJ-08 | HU-09 | 1 |
| R29F | Listar las cargas | Derivado de R47F | OBJ-08 | HU-09 | F2 |
| R30F | Registrar los errores por registro de una carga | Decisión del equipo | OBJ-08 | HU-09 | F2 |
| R31F | Cancelar una carga | Decisión del equipo | OBJ-08 | HU-10 | F2 |
| R32F | Reintentar una carga | Decisión del equipo | OBJ-08 | HU-10 | F2 |
| R33F | Deshacer una carga | Decisión del equipo | OBJ-08 | HU-10 | F2 |
| R34F | Importar productos desde un archivo CSV | Decisión del equipo | OBJ-03, OBJ-08 | HU-12 | F2 |
| R35F | Exportar los productos a CSV | Decisión del equipo | OBJ-01 | HU-13 | F2 |
| R36F | Ordenar el listado de productos | Enunciado, Objetivos («consulta avanzada») | OBJ-01 | HU-05 | 1 |
| R37F | Editar una categoría | Enunciado, Objetivos («CRUD básicas») | OBJ-02 | HU-02 | F2 |
| R38F | Eliminar una categoría | Enunciado, Objetivos («CRUD básicas») | OBJ-02 | HU-02 | F2 |
| R39F | Rechazar ediciones sobre datos desactualizados | Decisión del equipo | OBJ-02 | HU-02, HU-07 | F2 |
| R40F | Conservar las rutas del enunciado | Enunciado §2 y §3 | OBJ-01 | HU-02, HU-04 | 1 |
| R41F | Publicar la documentación OpenAPI | Enunciado, introducción | OBJ-01 | HU-05, HU-06 | 1 |
| R42F | Informar el estado de salud | Derivado de R03NF y R32NF | OBJ-06 | Transversal | 1 |
| R43F | SPA: cerrar sesión | Derivado de R14F | OBJ-05, OBJ-04 | HU-01 | 1 |
| R44F | SPA: manejar la sesión vencida | Derivado de R15F y R16F | OBJ-05, OBJ-04 | HU-01 | 1 |
| R45F | SPA: crear y listar categorías | Decisión del equipo | OBJ-05 | HU-02 | 1 |
| R46F | SPA: lanzar una generación masiva | Decisión del equipo | OBJ-05, OBJ-03 | HU-04 | F2 |
| R47F | SPA: seguir las cargas | Decisión del equipo | OBJ-05, OBJ-08 | HU-09 | F2 |
| R48F | SPA: controlar una carga | Decisión del equipo | OBJ-05, OBJ-08 | HU-10 | F2 |
| R49F | SPA: eliminar un producto con motivo | Decisión del equipo | OBJ-05 | HU-08 | F2 |
| R50F | SPA: consultar la auditoría | Decisión del equipo | OBJ-05, OBJ-07 | HU-11 | F2 |
| R51F | SPA: avisar de un conflicto de edición | Derivado de R39F | OBJ-05 | HU-07 | F2 |
| R52F | SPA: importar un CSV | Derivado de R34F | OBJ-05, OBJ-08 | HU-12 | F2 |
| R53F | SPA: descargar la exportación | Derivado de R35F | OBJ-05 | HU-13 | F2 |
| R54F | Crear proveedores | Decisión del equipo (modelo del enunciado) | OBJ-09 | HU-14 | F2 |
| R55F | Listar proveedores | Decisión del equipo (modelo del enunciado) | OBJ-09 | HU-14 | F2 |
| R56F | Editar un proveedor | Decisión del equipo (modelo del enunciado) | OBJ-09 | HU-14 | F2 |
| R57F | Asignar un proveedor a un producto | Decisión del equipo (modelo del enunciado) | OBJ-09 | HU-14 | F2 |
| R58F | Filtrar productos por proveedor | Decisión del equipo (modelo del enunciado) | OBJ-09 | HU-05, HU-14 | F2 |
| R59F | Crear clientes | Decisión del equipo (modelo del enunciado) | OBJ-09 | HU-15 | F2 |
| R60F | Listar clientes | Decisión del equipo (modelo del enunciado) | OBJ-09 | HU-15 | F2 |
| R61F | Editar un cliente | Decisión del equipo (modelo del enunciado) | OBJ-09 | HU-15 | F2 |
| R62F | Listar empleados | Decisión del equipo (modelo del enunciado) | OBJ-09 | HU-16 | F2 |
| R63F | Listar transportadoras | Decisión del equipo (modelo del enunciado) | OBJ-09 | HU-17 | F2 |
| R64F | Registrar una orden de compra | Decisión del equipo (modelo del enunciado) | OBJ-09 | HU-16 | F2 |
| R65F | Listar órdenes | Decisión del equipo (modelo del enunciado) | OBJ-09 | HU-18 | F2 |
| R66F | Consultar el detalle de una orden | Decisión del equipo (modelo del enunciado) | OBJ-09 | HU-18 | F2 |
| R67F | Despachar una orden | Decisión del equipo (modelo del enunciado) | OBJ-09 | HU-17 | F2 |
| R68F | Cancelar una orden | Decisión del equipo (modelo del enunciado) | OBJ-09 | HU-17 | F2 |
| R69F | Reporte de productos más vendidos | Decisión del equipo (modelo del enunciado) | OBJ-09 | HU-19 | F2 |
| R70F | Reporte de ventas por vendedor | Decisión del equipo (modelo del enunciado) | OBJ-09 | HU-19 | F2 |
| R71F | Generar ventas aleatorias en masa | Decisión del equipo (modelo del enunciado) | OBJ-09 | HU-20 | F2 |
| R72F | Impedir eliminar productos con ventas | Decisión del equipo (modelo del enunciado) | OBJ-09 | HU-08 | F2 |
| R73F | Deshacer una carga con productos vendidos | Decisión del equipo (modelo del enunciado) | OBJ-09 | HU-10 | F2 |
| R74F | SPA: gestionar proveedores y clientes | Decisión del equipo (modelo del enunciado) | OBJ-05, OBJ-09 | HU-14, HU-15 | F2 |
| R75F | SPA: registrar una orden | Decisión del equipo (modelo del enunciado) | OBJ-05, OBJ-09 | HU-16 | F2 |
| R76F | SPA: consultar y gestionar órdenes | Decisión del equipo (modelo del enunciado) | OBJ-05, OBJ-09 | HU-17, HU-18 | F2 |
| R77F | SPA: reportes de ventas | Decisión del equipo (modelo del enunciado) | OBJ-05, OBJ-09 | HU-19 | F2 |
| R78F | SPA: generar productos y ver el avance | Decisión del equipo | OBJ-05 | HU-04, HU-09 | 1 |
| R79F | SPA: editar y eliminar categorías | Decisión del equipo | OBJ-05 | HU-02 | F2 |
| R01NF | Eficiencia de la carga masiva | Enunciado §2 y §4 | OBJ-03 | HU-04 | 1 |
| R02NF | Tiempo de respuesta del listado en el escenario de prueba | Enunciado §4; supuestos S-06 y S-07 | OBJ-06 | HU-05 | 1 |
| R03NF | Escalado horizontal demostrable | Enunciado §4 | OBJ-06 | Transversal | 1 |
| R04NF | API sin estado | Derivado de R03NF | OBJ-06 | Transversal | 1 |
| R05NF | Protección de las operaciones críticas | Enunciado §5 | OBJ-04 | HU-02, HU-03, HU-04, HU-07, HU-08, HU-09, HU-10, HU-11, HU-12, HU-13 | 1 |
| R06NF | Resistencia a inyección | Decisión del equipo | OBJ-04 | HU-05 | 1 |
| R07NF | Uso exclusivo de DTOs con mapeo explícito | Enunciado §1 | OBJ-06 | Transversal | 1 |
| R08NF | Secretos fuera del repositorio | Decisión del equipo | OBJ-04 | Transversal | 1 |
| R09NF | Contraseñas almacenadas con hash | Decisión del equipo | OBJ-04 | HU-01 | 1 |
| R10NF | Dependencias sin vulnerabilidades graves | Decisión del equipo | OBJ-04, OBJ-06 | Transversal | 1 |
| R11NF | Estilo de código del back verificable | Enunciado, notas adicionales | OBJ-06 | Transversal | 1 |
| R12NF | Pruebas unitarias automatizadas | Enunciado §6 | OBJ-06 | Transversal | 1 |
| R13NF | Arquitectura limpia | Enunciado §1 | OBJ-06 | Transversal | 1 |
| R14NF | Despliegue repetible con docker-compose | Enunciado §7 | OBJ-06 | Transversal | 1 |
| R15NF | Base de datos creada e inicializada automáticamente | Enunciado §2 | OBJ-06 | HU-01 | 1 |
| R16NF | Prueba de integración del flujo principal | Enunciado §6 | OBJ-06 | Transversal | 1 |
| R17NF | Integración continua | Enunciado §7 y notas adicionales | OBJ-06 | Transversal | 1 |
| R18NF | Tecnologías obligatorias | Enunciado §1, §2 y Frontend | OBJ-06 | Transversal | 1 |
| R19NF | Repositorio público y README | Enunciado §1, §4 y §8 | OBJ-06 | Transversal | 1 |
| R20NF | Aislamiento de dependencias en las pruebas unitarias | Enunciado §6 | OBJ-06 | Transversal | 1 |
| R21NF | Construcción de las imágenes Docker en el pipeline | Enunciado, notas adicionales (opcional) | OBJ-06 | Transversal | 1 |
| R22NF | Estilo de código de la SPA verificable | Enunciado, notas adicionales | OBJ-06 | Transversal | 1 |
| R23NF | Transacción por lote | Decisión del equipo (refina §4) | OBJ-08, OBJ-03 | HU-04, HU-12 | 1 |
| R24NF | Recuperación tras una caída | Decisión del equipo | OBJ-08 | HU-09 | F2 |
| R25NF | Sin duplicados al reintentar o reanudar | Decisión del equipo | OBJ-08 | HU-09, HU-10 | F2 |
| R26NF | Exclusión entre réplicas | Decisión del equipo | OBJ-06, OBJ-08 | HU-09 | 1 |
| R27NF | Memoria acotada en cargas y exportaciones | Decisión del equipo | OBJ-06 | HU-04, HU-13 | F2 |
| R28NF | Registro de auditoría inalterable | Decisión del equipo | OBJ-07 | HU-11 | F2 |
| R29NF | Atomicidad entre operación y auditoría | Decisión del equipo | OBJ-07 | HU-11 | F2 |
| R30NF | Registros sin datos sensibles | Decisión del equipo | OBJ-04, OBJ-07 | HU-11 | 1 |
| R31NF | Entradas inválidas sin error 500 | Enunciado, introducción («robusta»), refinado | OBJ-06 | Transversal | 1 |
| R32NF | Degradación controlada ante caída de la base de datos | Enunciado, introducción («robusta»), refinado | OBJ-06 | Transversal | 1 |
| R33NF | Ejecución completamente local | Restricción del entorno del autor | OBJ-06 | Transversal | 1 |
| R34NF | Fuentes de datos intercambiables | Decisión del equipo | OBJ-06 | HU-04, HU-12 | F2 |
| R35NF | Parámetros configurables | Decisión del equipo | OBJ-06 | Transversal | 1 |
| R36NF | Caché de consultas frecuentes | Enunciado §4 | OBJ-06 | HU-02, HU-06 | 1 |
| R37NF | CORS restringido al origen de la SPA | Derivado de R14F | OBJ-04, OBJ-05 | Transversal | 1 |
| R38NF | Errores en formato estándar | Decisión del equipo | OBJ-01 | Transversal | 1 |
| R39NF | Búsqueda, ordenamiento y páginas profundas dentro de la meta | Decisión del equipo | OBJ-06 | HU-05 | 1 |
| R40NF | Límite de tasa de peticiones | Decisión del equipo | OBJ-04, OBJ-06 | Transversal | 1 |
| R41NF | Cobertura mínima de pruebas unitarias | Decisión del equipo (supuesto S-08) | OBJ-06 | Transversal | F2 |
| R42NF | Atomicidad de la orden de compra | Decisión del equipo (modelo del enunciado) | OBJ-09 | HU-16, HU-17 | F2 |
| R43NF | Existencias nunca negativas con concurrencia | Decisión del equipo (modelo del enunciado) | OBJ-09 | HU-16, HU-20 | F2 |
| R44NF | Tiempo de respuesta de los reportes | Decisión del equipo (modelo del enunciado) | OBJ-09 | HU-19 | F2 |
| R45NF | Aislamiento de registros fallidos dentro de un lote | Decisión del equipo | OBJ-08 | HU-09, HU-12 | F2 |
| R46NF | Trazabilidad de las interrupciones | Decisión del equipo | OBJ-08, OBJ-07 | HU-09 | F2 |
| R01I | Datos del producto | Enunciado (modelo de datos) | OBJ-02 | HU-03 | 1 |
| R02I | Datos de la categoría | Enunciado (modelo de datos) | OBJ-02 | HU-02 | 1 |
| R03I | Relación entre producto y categoría | Enunciado (modelo de datos) | OBJ-02 | HU-03, HU-04 | 1 |
| R04I | Volumen de datos | Enunciado §2 | OBJ-03 | HU-04 | 1 |
| R05I | Valores de los productos generados | Decisión del equipo | OBJ-03 | HU-04 | 1 |
| R06I | Datos del usuario administrador | Derivado de R01F | OBJ-04 | HU-01 | 1 |
| R07I | Datos del evento de auditoría | Decisión del equipo | OBJ-07 | HU-11 | F2 |
| R08I | Autoría y control del producto | Decisión del equipo | OBJ-07, OBJ-08 | HU-03, HU-04, HU-07 | F2 |
| R09I | Datos de la carga masiva | Decisión del equipo | OBJ-08 | HU-09, HU-10 | 1 |
| R10I | Datos de los errores de carga | Decisión del equipo | OBJ-08 | HU-09 | F2 |
| R11I | Datos del proveedor | Decisión del equipo (modelo del enunciado) | OBJ-09 | HU-14 | 1 |
| R12I | Datos del cliente | Decisión del equipo (modelo del enunciado) | OBJ-09 | HU-15 | F2 |
| R13I | Datos del empleado y su jerarquía | Decisión del equipo (modelo del enunciado) | OBJ-09 | HU-16 | F2 |
| R14I | Datos de la transportadora | Decisión del equipo (modelo del enunciado) | OBJ-09 | HU-17 | F2 |
| R15I | Datos de la orden | Decisión del equipo (modelo del enunciado) | OBJ-09 | HU-16, HU-17 | F2 |
| R16I | Datos del detalle de la orden | Decisión del equipo (modelo del enunciado) | OBJ-09 | HU-16 | F2 |
| R17I | Relación entre producto y proveedor | Decisión del equipo (modelo del enunciado) | OBJ-09 | HU-14 | 1 |

## Anexo B. Cobertura del enunciado

| Exigencia del enunciado | Requisitos |
|---|---|
| Introducción: API robusta, escalable y segura | R31NF, R32NF (robusta); R03NF, R04NF (escalable); R05NF, R06NF, R08NF–R10NF, R37NF, R40NF (segura) |
| Introducción: criterios arquitectónicos | R13NF, R19NF |
| Objetivos: API REST sobre el anterior modelo | R01I–R03I, R11I, R17I |
| Objetivos: operaciones CRUD básicas | R02F–R04F, R11F–R13F, R37F, R38F |
| Objetivos: consulta avanzada | R07F–R10F, R36F |
| Objetivos: procesamiento masivo y eficiente | R05F, R01NF, R23NF |
| Objetivos: seguridad, escalabilidad y pruebas automatizadas | R05NF, R03NF, R12NF, R16NF |
| §1 .NET Core 7 o superior | R18NF |
| §1 Arquitectura limpia | R13NF |
| §1 DTOs y mapeo explícito | R07NF |
| §1 Decisiones arquitectónicas en el README | R19NF |
| §2 Crear e inicializar la base de datos | R15NF |
| §2 Cargar 100.000 productos desde `POST /Product` | R05F, R40F, R04I, R01NF |
| §2 Asociar a SERVIDORES y CLOUD creadas con `POST /Category` | R06F, R02F, R40F |
| §3 `POST /Category` | R02F, R40F |
| §3 `POST /Product`: generar aleatorios con carga masiva | R05F, R40F |
| §3 `GET /Products` con paginación, filtros y búsqueda | R07F–R10F |
| §3 `GET /Products/{id}` con foto de la categoría | R11F |
| §3 DELETE o PUT de productos | R12F, R13F |
| §4 Cargas altas: lotes, colas, asíncrono y caché | R23NF, R24NF, R05F, R36NF |
| §4 Escalado horizontal en la nube (README) | R03NF, R19NF |
| §5 Autenticación JWT | R01F |
| §5 Asegurar endpoints críticos | R05NF |
| §6 Pruebas unitarias y al menos una de integración | R12NF, R16NF |
| §6 Mock de dependencias | R20NF |
| §7 Docker: Dockerfile y docker-compose.yml | R14NF |
| §7 Pipeline básico de CI | R17NF |
| §8 Repositorio público y README | R19NF |
| Notas: build, test, validación de estilo y docker build (opcional) | R17NF, R11NF, R22NF, R21NF |
| Notas: Dockerfile funcional obligatorio | R14NF |
| Frontend: login con JWT | R14F |
| Frontend: token en `localStorage` | R15F |
| Frontend: interceptor | R16F |
| Frontend: AuthGuard | R17F |
| Frontend: listado de productos | R18F |
| Frontend: formularios con validaciones | R19F, R20F |
| Frontend: enrutamiento modular | R21F |
| Mensaje de la evaluación: back en .NET 7+ con arquitectura limpia y DTOs | R18NF, R13NF, R07NF |
| Mensaje de la evaluación: PostgreSQL, carga eficiente de 100.000 y JWT | R18NF, R05F, R01NF, R01F |
| Mensaje de la evaluación: SPA con login, rutas protegidas, listado con filtros y formularios validados | R14F, R17F, R18F, R19F, R20F |
| Mensaje de la evaluación: pruebas, Docker, pipeline y README (paso a paso, decisiones y escalabilidad) | R12NF, R16NF, R14NF, R17NF, R19NF |
| Mensaje de la evaluación: repositorio público en GitHub | R19NF |

## Glosario

| Término | Definición |
|---|---|
| API | Interfaz de programación de aplicaciones: conjunto de operaciones que el sistema expone a otros programas. |
| REST | Estilo de API sobre HTTP que representa los datos como recursos y usa métodos como GET, POST, PUT y DELETE. |
| CRUD | Operaciones básicas de datos: crear, leer, actualizar y eliminar. |
| JWT | JSON Web Token: token firmado que identifica al usuario autenticado y que viaja en cada petición. |
| Bearer | Esquema de autorización HTTP en el que el cliente envía el token en el encabezado Authorization. |
| SPA | Aplicación de una sola página: aplicación web que cambia de pantalla sin recargar el navegador. |
| DTO | Objeto de transferencia de datos: estructura que la API recibe o devuelve, distinta de la entidad de dominio. |
| Entidad de dominio | Clase que representa un concepto del negocio (Producto, Categoría) con sus reglas. |
| Arquitectura limpia | Organización por capas en la que las dependencias apuntan hacia el dominio. |
| Carga masiva | Inserción de un gran número de registros (aquí 100.000 productos) en una sola operación. |
| Inserción por lotes | Técnica que guarda muchos registros en la base de datos en pocos viajes, en lugar de uno por uno. |
| Paginación | División de un listado en páginas de tamaño fijo. |
| Endpoint | Ruta de la API que atiende una operación, por ejemplo `GET /Products`. |
| OpenAPI / Swagger | Especificación y herramienta para documentar y probar los endpoints de una API. |
| Docker / docker-compose | Tecnología de contenedores y herramienta para definir y levantar varios contenedores juntos. |
| CI | Integración continua: ejecución automática de compilación y pruebas ante cada cambio del código. |
| p95 | Percentil 95: tiempo dentro del cual responde el 95 % de las peticiones. |
| Throughput | Cantidad de peticiones que el sistema atiende por unidad de tiempo. |
| ADR | Registro de decisión arquitectónica: documento corto con el contexto, las alternativas y la decisión tomada. |
| HU | Historia de usuario. |
| SRS | Documento de requisitos del sistema (este documento). |
| Northwind | Modelo de datos de ejemplo del enunciado; solo se usan sus tablas Products y Categories. |
| SERVIDORES / CLOUD | Las dos categorías a las que se asocian los productos generados. |
| Auditoría | Registro de quién hizo qué, cuándo, desde dónde y por qué en el sistema. |
| No repudio | Propiedad por la que quien realizó una acción no puede negar haberla hecho. |
| Responsabilidad | Capacidad de atribuir cada acción a quien la realizó (accountability). |
| Transacción | Conjunto de operaciones de base de datos que se confirman todas juntas o ninguna. |
| ACID | Propiedades de una transacción: atomicidad, consistencia, aislamiento y durabilidad. |
| Carga | Proceso que genera o importa productos en forma masiva, con estado, avance y errores propios. |
| Lote | Grupo de registros de una carga que se guarda en una sola transacción. |
| Cancelar / Deshacer | Cancelar detiene una carga en curso y conserva lo ya confirmado; deshacer elimina todos los productos que una carga creó. |
| Idempotencia | Propiedad por la que repetir una operación no cambia el resultado; aquí, reintentar no duplica productos. |
| Semilla | Valor inicial del generador aleatorio que permite regenerar los mismos datos. |
| Réplica | Cada copia en ejecución de la API cuando se escala horizontalmente. |
| Balanceador de carga | Componente que reparte las peticiones entre las réplicas (aquí, Nginx). |
| Caché | Copia temporal de datos consultados con frecuencia, para no ir a la base de datos cada vez. |
| CORS | Mecanismo del navegador que controla qué sitios pueden llamar a la API. |
| Concurrencia optimista | Técnica que rechaza una edición si el registro cambió desde que se leyó. |
| Problem Details | Formato estándar de las respuestas de error HTTP (RFC 9457). |
| Puerto y adaptador | Interfaz que define el núcleo (puerto) y su implementación para una tecnología o formato concreto (adaptador). |
| Streaming | Envío o lectura de datos por partes, sin cargarlos completos en memoria. |
| Límite de tasa | Restricción de cuántas peticiones puede hacer un cliente en un intervalo (respuesta 429). |
| Alias de ruta | Segunda ruta que ejecuta la misma operación que la ruta principal. |
| Health check | Endpoint que indica si el servicio está operativo. |
| Volumen (Docker) | Almacenamiento que persiste aunque el contenedor se reinicie o se elimine. |
| OWASP | Fundación que publica listas de los riesgos de seguridad web más comunes. |
| Entrega 1 / Fase 2 | La entrega 1 es lo que se construye para la fecha de entrega; la fase 2 es lo especificado que se construye después. |
| Orden de compra | Venta registrada (Orders) con su cliente, su vendedor, su transportadora y sus líneas de detalle (Order Details). |
| Precio histórico | Precio unitario guardado en el detalle de la orden al momento de la venta; no cambia si después cambia el precio del producto. |
| Despachar | Asignar la transportadora y la fecha de envío a una orden pendiente. |
| Descontinuado | Producto que ya no se vende (Discontinued); se usa en lugar de borrar un producto que tiene ventas. |

## Referencias

1. ISO/IEC/IEEE 12207:2017, Systems and software engineering — Software life cycle processes.
2. ISO/IEC/IEEE 29148:2018, Systems and software engineering — Life cycle processes — Requirements engineering.
3. ISO/IEC/IEEE 42010:2022, Software, systems and enterprise — Architecture description.
4. ISO/IEC 25010:2023, Systems and software engineering — Systems and software Quality Requirements and Evaluation (SQuaRE) — Product quality model.
5. ISO/IEC/IEEE 29119-2:2021, Software and systems engineering — Software testing — Part 2: Test processes.
6. ISO/IEC/IEEE 29119-3:2021, Software and systems engineering — Software testing — Part 3: Test documentation.
7. ISO/IEC/IEEE 29119-4:2021, Software and systems engineering — Software testing — Part 4: Test techniques.
8. ISO/IEC/IEEE 32675:2022, Information technology — DevOps — Building reliable and secure systems including application build, package and deployment.
9. M. Jones, J. Bradley y N. Sakimura, «JSON Web Token (JWT)», RFC 7519, IETF, 2015.
10. M. Jones y D. Hardt, «The OAuth 2.0 Authorization Framework: Bearer Token Usage», RFC 6750, IETF, 2012.
11. T. Bray (ed.), «The JavaScript Object Notation (JSON) Data Interchange Format», RFC 8259, IETF, 2017.
12. Asisya, «Prueba técnica Asisya — DEV II» (enunciado de la prueba), documento PDF, 2026.
13. OWASP Foundation, «OWASP Top 10:2021», 2021.
14. MITRE, «CWE-798: Use of Hard-coded Credentials», Common Weakness Enumeration.
15. J. Nielsen, «Response Times: The 3 Important Limits», Nielsen Norman Group, 1993.
16. OWASP Foundation, «OWASP API Security Top 10 – 2023», 2023.
17. M. Nottingham, E. Wilde y S. Dalal, «Problem Details for HTTP APIs», RFC 9457, IETF, 2023.
