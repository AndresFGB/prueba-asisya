# Catálogo de productos y categorías

API REST en .NET 10, SPA en React y PostgreSQL. Requisitos en [docs/SRS.md](docs/SRS.md) y diseño en [docs/ARQUITECTURA.md](docs/ARQUITECTURA.md).

## Levantar todo con Docker

Solo se necesita Docker con Compose. Los comandos se ejecutan en la raíz del repositorio.

**1. Crear el archivo `.env`** (una sola vez; si ya existe, no lo sobrescriba: agregue lo que falte).

Linux o macOS:

```bash
cp .env.example .env
```

Windows (PowerShell):

```powershell
Copy-Item .env.example .env
```

**2. Cambiar estos tres valores en `.env`:**

| Variable | Qué es |
|---|---|
| `POSTGRES_PASSWORD` | Clave de la base de datos, sin `;` ni `$`. |
| `Jwt__SigningKey` | Texto aleatorio de 32 bytes o más con el que se firman los tokens. |
| `Admin__Password` | Contraseña del administrador (8 a 128 caracteres). El usuario es `admin`. |

La clave de la base y la del administrador se fijan en el primer arranque: cambiarlas después en `.env` no modifica lo ya creado.

**3. Levantar:**

```bash
docker compose up --build
```

- SPA: <http://localhost:8080>
- Documentación de la API: <http://localhost:8080/api/swagger>

El puerto se cambia con `WEB_PORT`. `docker compose down` detiene todo y conserva los datos; `docker compose down -v` también los borra.

## Escalar la API

```bash
docker compose up -d --scale api=3
docker compose restart web
```

El reinicio de `web` es necesario porque Nginx resuelve el nombre `api` al arrancar. La cabecera `X-Upstream` de cada respuesta y `docker compose logs web` muestran qué réplica atendió.

## Desarrollo sin contenedores

El archivo `docker-compose.dev.yml` publica la base en `127.0.0.1`:

```bash
docker compose -f docker-compose.yml -f docker-compose.dev.yml up -d db
```

La API lee la cadena de conexión y los secretos de User Secrets o de variables de entorno (vea `.env.example`):

```bash
cd backend
dotnet tool restore
dotnet ef database update --project src/Catalog.Infrastructure --startup-project src/Catalog.Api
dotnet run --project src/Catalog.Api
```

Y la SPA, en <http://localhost:5173>:

```bash
cd frontend
npm ci
npm run dev
```

## Pruebas

```bash
cd backend && dotnet test   # las de integración necesitan Docker encendido
cd frontend && npm test
```
