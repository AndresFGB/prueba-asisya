# Catálogo de productos y categorías

Prueba técnica «Desarrollador II»: una API REST en .NET 10, una SPA en React y una base de datos PostgreSQL para administrar un catálogo de productos con carga masiva y el flujo de ventas.

## Qué incluye

**Iteración 1** (la «entrega 1» del SRS)

- Inicio de sesión del administrador con JWT.
- Categorías y productos, con listado paginado, filtros, búsqueda y orden.
- Generación masiva de hasta 100.000 productos, asíncrona y con avance visible.
- SPA para todo lo anterior.
- Despliegue con un comando, API escalable en varias réplicas detrás de Nginx, pruebas y CI.

**Iteración 2** (la «fase 2» del SRS)

| Área | API | Qué hace |
|---|---|---|
| Terceros | `/api/suppliers`, `/api/customers` | Crear, listar y editar proveedores y clientes |
| | `/api/employees`, `/api/shippers` | Consultar empleados y transportadoras, sembrados al migrar |
| Productos | `supplierId` | Proveedor opcional y filtro por proveedor |
| Órdenes | `/api/orders`, `/{id}/ship`, `/{id}/cancel` | Registrar, filtrar, consultar, despachar y cancelar. Registrar y cancelar mueven las existencias en una sola transacción; un producto con ventas no se elimina |
| Ventas en masa | `POST /api/orders/bulk-loads/generate` con `{ "count": N }` | Genera órdenes al azar (requiere al menos un cliente) y registra por qué falló cada una |
| Reportes | `GET /api/reports/top-products`, `GET /api/reports/sales-by-employee` | Productos más vendidos y ventas por vendedor, sin órdenes canceladas. Filtros: `from`, `to` y, en el primero, `top`, `categoryId` y `supplierId` |
| Auditoría | `GET /api/audit` | Quién, qué, cuándo, desde dónde y por qué de cada escritura de productos y categorías, cada carga y cada inicio de sesión. Filtros: `action`, `entityType`, `from`, `to`. El usuario de la API no puede modificarla |
| Control de cargas | `GET /api/products/bulk-loads`, `POST .../{id}/cancel`, `POST .../{id}/retry`, `DELETE .../{id}?reason=` | Listar, cancelar, reintentar solo los lotes fallidos y deshacer (los productos vendidos se descontinúan). Una carga interrumpida se reanuda sola a los 30 s (`BulkLoad:LeaseSeconds`), sin duplicados |
| CSV | `POST /api/products/bulk-loads/import` (campo `file`) | Importa con la misma cola y control que la generación. Columnas obligatorias: `ProductName` y `CategoryId` |
| | `GET /api/products/export` | Descarga en flujo los productos con los filtros del listado |
| Categorías | `PUT` y `DELETE /api/categories/{id}` | Editar, y eliminar las que no tienen productos |

La SPA tiene pantallas para órdenes, proveedores, clientes, reportes, auditoría y cargas (con importación), además de exportar desde el listado. Todas las rutas de ventas, reportes, auditoría y cargas piden token.

El detalle está en la [especificación de requisitos](docs/SRS.md) (142 requisitos), la [arquitectura](docs/ARQUITECTURA.md) y la [documentación de pruebas](docs/pruebas/README.md).

## Cambios de contrato respecto de la iteración 1

Un cliente escrito para la iteración 1 tiene que ajustar esto:

| Operación | Ahora |
|---|---|
| `DELETE /api/products/{id}` | Exige `?reason=` (también al eliminar categorías y al deshacer cargas); sin motivo responde 400 |
| `PUT /api/products/{id}` y `PUT /api/categories/{id}` | Exigen en el cuerpo la `version` que devuelve la consulta. Sin ella, 400; si el registro cambió, 409 |
| `PUT /api/products/{id}` sin `supplierId` | **Borra el proveedor** del producto: `PUT` reemplaza todos los campos. Para conservarlo, reenvíe su `supplierId` |

El `PUT` de productos admite además `?reason=` opcional, que queda en la auditoría.

## Requisitos previos

| Para | Se necesita |
|---|---|
| Ejecutar el sistema | [Docker](https://docs.docker.com/get-docker/) con Docker Compose v2, y Git |
| Además, para desarrollar o probar | [.NET SDK 10.0.405](https://dotnet.microsoft.com/download/dotnet/10.0) (`backend/global.json`) y [Node.js](https://nodejs.org/) 22.22 o superior |

El primer arranque descarga las imágenes base, así que necesita internet.

## Levantar todo con Docker

1. Clonar el repositorio:

   ```bash
   git clone https://github.com/AndresFGB/prueba-asisya.git
   cd prueba-asisya
   ```

2. Copiar el archivo de ejemplo a `.env` (si ya tiene un `.env`, no lo sobrescriba).

   - Linux o macOS: `cp .env.example .env`
   - Windows (PowerShell): `Copy-Item .env.example .env`

3. Editar `.env` y cambiar estos **cuatro valores**, todos obligatorios:

   | Variable | Qué poner |
   |---|---|
   | `POSTGRES_PASSWORD` | Contraseña de la base, sin `;` ni `$` |
   | `POSTGRES_APP_PASSWORD` | Contraseña del usuario de la API, sin `;` ni `$` |
   | `Jwt__SigningKey` | Texto aleatorio de 32 bytes o más (por ejemplo, `openssl rand -base64 48`) |
   | `Admin__Password` | Contraseña del administrador, de 8 a 128 caracteres |

4. Levantar:

   ```bash
   docker compose up --build
   ```

   La primera vez construye las imágenes, crea las tablas y el administrador (servicio `migrate`) y después arranca la API y Nginx.

5. Entrar:

   - Aplicación: <http://localhost:8080> — usuario `admin` (o `Admin__UserName`) y la contraseña de `Admin__Password`.
   - Documentación de la API (Swagger): <http://localhost:8080/api/swagger>
   - Salud: <http://localhost:8080/api/health>

El primer arranque trae el administrador y datos ficticios de empleados, transportadoras, clientes y proveedores. No trae categorías ni productos:

1. En **Categorías**, crear `SERVIDORES` y `CLOUD`. Imágenes incluidas (campo **Imagen**, es una ruta, no un archivo): `/img/categorias/servidores.svg` y `/img/categorias/cloud.svg`.
2. En **Generación masiva**, generar los productos.
3. En **Órdenes**, crear las órdenes; los **Reportes** se calculan a partir de ellas.

La contraseña de la base y la del administrador quedan fijadas en el primer arranque; cambiarlas después en `.env` no las modifica.

Para detener: `docker compose down`. Los datos se conservan; `docker compose down -v` los borra.

## Qué hace cada pestaña

El sistema es el de un proveedor de tecnología: se administra un catálogo de servidores y servicios en la nube y se registran sus ventas.

| Pestaña | Para qué sirve | Qué se puede hacer |
|---|---|---|
| **Productos** | El catálogo: lo que se vende | Buscar por nombre, filtrar por categoría y precio, ordenar, crear, editar, eliminar (pide motivo) y exportar a CSV |
| **Categorías** | Los grupos de productos | Crear, editar y eliminar (solo las que no tienen productos) |
| **Generación masiva** | Cargar muchos productos de una vez | Generar productos al azar o importar un CSV, ver el avance y cancelar, reintentar o deshacer una carga |
| **Órdenes** | Las ventas | Registrar una venta (cliente, vendedor y productos), filtrarlas, ver el detalle, despacharla con una transportadora o cancelarla. Registrar descuenta existencias y cancelar las devuelve |
| **Reportes** | Resumen de ventas | Productos más vendidos y ventas por vendedor, sin contar las canceladas. Vacío hasta que haya órdenes |
| **Auditoría** | El historial de cambios | Ver quién hizo qué, cuándo y desde dónde, con el antes y el después. Solo lectura |
| **Proveedores** | Las empresas que surten los productos | Crear, editar y buscar |
| **Clientes** | Las empresas que compran | Crear, editar y buscar |

Un recorrido para probarlo: crear las dos categorías, generar productos, registrar una orden en **Órdenes**, despacharla y mirar **Reportes** y **Auditoría**.

## Variables de entorno

Todas se leen de `.env` (plantilla: [`.env.example`](.env.example)).

| Variable | Valor por defecto | Para qué |
|---|---|---|
| `POSTGRES_USER`, `POSTGRES_DB` | `catalog` | Usuario y base de datos |
| `POSTGRES_PASSWORD` | obligatoria | Contraseña del dueño de la base, que usa `migrate` |
| `POSTGRES_APP_USER` | `catalog_app` | Usuario de la API: no puede modificar ni borrar la auditoría |
| `POSTGRES_APP_PASSWORD` | obligatoria | Contraseña de ese usuario |
| `Jwt__SigningKey` | obligatoria | Firma de los tokens |
| `Admin__UserName` | `admin` | Administrador que se crea si no hay usuarios |
| `Admin__Password` | obligatoria | Su contraseña |
| `WEB_PORT` | `8080` | Puerto de la aplicación |
| `RATE_LIMIT_GENERAL` | `20r/s` | Límite por cliente en `/api/` |
| `RATE_LIMIT_LOGIN` | `5r/m` | Límite por cliente en el inicio de sesión |
| `CLIENT_MAX_BODY_SIZE` | `1m` | Tamaño máximo de una petición |
| `IMPORT_MAX_BODY_SIZE` | `100m` | Tamaño máximo del CSV importado (la API admite hasta 100 MB) |
| `POSTGRES_PORT` | `5432` | Puerto de la base, solo con `docker-compose.dev.yml` |

## Escalar la API y ver qué réplica responde

Con el sistema levantado:

```bash
docker compose up -d --scale api=3
docker compose restart web
```

Nginx lee las réplicas al arrancar; por eso hay que reiniciar `web`. Cada respuesta trae la cabecera `X-Upstream` con la réplica que la atendió. Repita esta orden y verá cambiar la dirección:

```bash
curl -s -o /dev/null -D - http://localhost:8080/api/health
```

En PowerShell, `curl.exe -s -o NUL -D - http://localhost:8080/api/health`. Los registros (`docker compose logs web`) muestran lo mismo junto con el identificador de cada petición.

Con varias réplicas, una categoría nueva puede tardar hasta 30 s en verse en todas, porque cada una tiene su propia caché.

## Rutas del enunciado

| Ruta del enunciado | Equivale a | Qué hace |
|---|---|---|
| `POST /api/Category` | `POST /api/categories` | Crear una categoría |
| `POST /api/Product` | `POST /api/products/bulk-loads/generate` | Generar productos en forma masiva |

Son la misma operación, con el mismo cuerpo y la misma respuesta. El prefijo `/api` separa la API de las pantallas de la SPA.

## Decisiones de arquitectura

Las completas, con las alternativas descartadas, están en [`docs/ARQUITECTURA.md`](docs/ARQUITECTURA.md#6-decisiones-de-arquitectura).

| Decisión | Por qué |
|---|---|
| Arquitectura limpia, un proyecto por capa | El compilador vigila que las dependencias apunten hacia dentro |
| PostgreSQL | `COPY` para insertar en masa, `SKIP LOCKED` para repartir trabajo e índices de trigramas para buscar |
| Carga masiva asíncrona, con la tabla de cargas como cola | Responde en menos de un segundo, no pierde cargas registradas, reparte entre réplicas y no agrega infraestructura |
| Lotes con una transacción cada uno | Una interrupción no deja lotes a medias |
| Nginx como única entrada | Un solo origen, límite de tasa global y escalado sin cambiar la API |
| JWT sin estado y rutas protegidas por defecto | Cualquier réplica valida el token y un olvido no deja una ruta abierta |
| Caché en memoria de 30 s por réplica | Basta para esta entrega sin sumar un servicio |
| Migraciones en un servicio aparte | Las réplicas no compiten por crear el esquema |
| Integración con PostgreSQL real (Testcontainers) | Se prueba contra el mismo motor que se usa |

## Escalado horizontal en la nube

No está implementado; así se haría:

1. **Imágenes** publicadas desde el CI en un registro de contenedores (Azure Container Registry, Amazon ECR).
2. **API** en un servicio de contenedores con autoescalado por CPU y peticiones (Azure Container Apps, Amazon ECS o Kubernetes), detrás de un balanceador administrado con TLS. No guarda sesión, así que se agregan o quitan réplicas sin afinidad.
3. **SPA** como archivos estáticos en una CDN, en el mismo dominio que la API.
4. **Base de datos** PostgreSQL administrada, con copias de seguridad y réplicas de lectura para los listados. El tamaño del pool por réplica se ajusta para que `réplicas × pool` no supere `max_connections`.
5. **Caché compartida** (Redis) en lugar de la memoria de cada réplica, para invalidar en todas a la vez.
6. **Archivos** (imágenes y CSV importados) en almacenamiento de objetos.
7. **Migraciones** como paso del despliegue, y secretos en un gestor de secretos.
8. **Límite de tasa** en el balanceador o la puerta de enlace, que ve todo el tráfico.

La generación masiva ya se reparte entre réplicas con `SKIP LOCKED`; si creciera mucho, los procesos de carga se separarían de los que atienden peticiones.

## Desarrollo sin contenedores

La base sigue en Docker. La API no lee `.env`: sus secretos se guardan una vez en User Secrets, con la contraseña de la base igual a `POSTGRES_PASSWORD`.

```bash
docker compose -f docker-compose.yml -f docker-compose.dev.yml up -d db

cd backend
dotnet user-secrets set "ConnectionStrings:Catalog" "Host=localhost;Port=5432;Database=catalog;Username=catalog;Password=SU_CLAVE_DE_BASE" --project src/Catalog.Api
dotnet user-secrets set "Jwt:SigningKey" "SU_TEXTO_ALEATORIO_DE_32_BYTES_O_MAS" --project src/Catalog.Api
dotnet user-secrets set "Admin:UserName" "admin" --project src/Catalog.Api
dotnet user-secrets set "Admin:Password" "SU_CLAVE_DE_ADMINISTRADOR" --project src/Catalog.Api

dotnet run --project src/Catalog.Api -- migrate   # crea las tablas y el administrador, y termina
dotnet run --project src/Catalog.Api
```

En otra terminal:

```bash
cd frontend
npm ci
npm run dev
```

La SPA queda en <http://localhost:5173> y la API en <http://localhost:5092>.

Si el puerto 5432 ya está en uso, defina `POSTGRES_PORT` en `.env` y use ese mismo puerto en la cadena de conexión. Para detener la base: `docker compose -f docker-compose.yml -f docker-compose.dev.yml down`.

## Pruebas

Automatizadas (las mismas que corre el CI). Las de integración necesitan Docker en marcha. En Windows PowerShell 5.1, escriba `;` en lugar de `&&`.

```bash
cd backend && dotnet test
```

```bash
cd frontend && npm ci && npm test
```

Cobertura: `dotnet test --collect:"XPlat Code Coverage"` en `backend/` y `npm run coverage` en `frontend/`. El CI exige que las unitarias cubran al menos el 70 % de las líneas de Dominio y de Aplicación, y muestra las cifras en el resumen de la ejecución.

Las siguientes prueban el sistema desplegado. **Úselas en un proyecto de compose aparte**, porque crean datos o detienen la base. En Linux, macOS o Git Bash:

```bash
export COMPOSE_PROJECT_NAME=catalog-pruebas WEB_PORT=8088
docker compose up -d --build

# Recorrido en el navegador (Microsoft Edge), sobre la base vacía
cd frontend && npm ci && BASE_URL=http://localhost:8088 ADMIN_PASSWORD='SU_CLAVE_DE_ADMINISTRADOR' npm run e2e && cd ..

# Réplicas, límite de tasa y caída de la base
docker compose restart web
WEB_URL=http://localhost:8088 bash docker/pruebas/verificar-despliegue.sh

# Memoria con 100.000 y 1.000.000 de registros (borra los productos; unos minutos)
WEB_URL=http://localhost:8088 bash docker/pruebas/verificar-memoria.sh

# Borrar los datos de estas pruebas
docker compose down -v
```

**Rendimiento con k6** (unos 6 minutos). Necesita exactamente 100.000 productos y un límite de tasa alto, para medir la API y no el límite. Con la base vacía:

```bash
RATE_LIMIT_GENERAL=100000r/s docker compose up -d
```

En <http://localhost:8088>, cree las categorías `SERVIDORES` y `CLOUD`, genere 100.000 productos y espere a que termine. Después:

```bash
docker run --rm -i --network catalog-pruebas_default -e BASE_URL=http://web grafana/k6 run - < backend/tests/perf/list-products.js
```

En Git Bash, anteponga `MSYS_NO_PATHCONV=1`. Al terminar, `docker compose down -v` y `unset COMPOSE_PROJECT_NAME WEB_PORT`.

## Documentación de pruebas

Según ISO/IEC/IEEE 29119-3, en [`docs/pruebas`](docs/pruebas/README.md):

- [Plan de pruebas](docs/pruebas/01-plan-de-pruebas.md)
- [Especificación del diseño](docs/pruebas/02-especificacion-diseno.md), con las técnicas de la 29119-4
- [Casos de prueba por requisito](docs/pruebas/03-casos-de-prueba.md)
- [Informe de finalización](docs/pruebas/04-informe-finalizacion.md): resultados, cobertura, rendimiento y pendientes
