# Design

## Context

Los repositorios comparten el `DbContext` de la petición. Los errores de negocio se devuelven como resultado, no como excepción. Compose conecta la API y las migraciones con el mismo superusuario.

## Goals / Non-Goals

**Goals:** auditoría atómica sin que cada repositorio la conozca.

**Non-Goals:** auditar proveedores, clientes u órdenes (R22F no los pide); encadenado por hash o retención.

## Decisions

- **D1. Transacción:** `IAuditTrail.RunAsync` (Aplicación) abre una transacción sobre el `DbContext`, ejecuta la operación, describe el resultado y confirma operación y evento juntos. Si el resultado es un fallo de negocio o hay una excepción, revierte, limpia el contexto y guarda el evento de fallo aparte. Alternativa descartada: interceptor de `SaveChanges` (no ve `ExecuteDelete`, ni motivo, ni fallos).
- **D2. Contexto de la petición:** `IAuditContext`, implementado en la API: usuario del token, IP ya reenviada por Nginx, `User-Agent`, `TraceIdentifier` (el mismo de los registros, con ámbitos activados) y réplica.
- **D3. Resultado:** `Éxito` o `Fallo: <causa>`. De una excepción solo se guarda su tipo, para no filtrar datos de conexión (R30NF). Las peticiones que rechaza la validación del modelo no llegan a ser operación y no generan evento.
- **D4. Motivo:** en la cadena de consulta (`?reason=`), hasta 200 caracteres, en `DELETE` y `PUT`; un `DELETE` con cuerpo no es interoperable.
- **D5. Usuario restringido (R28NF):** `migrate` crea o actualiza el rol con `Database__AppUser` y `Database__AppPassword`, le da DML sobre las tablas y le quita `UPDATE`, `DELETE` y `TRUNCATE` sobre `AuditLogs`. Las réplicas se conectan con él; `migrate` sigue con el dueño. Sin contenedores, la protección solo aplica si se usa ese rol.
- **D6. Autoría:** `CreatedBy/At` y `UpdatedBy/At` anulables (las filas anteriores no los tienen); índice único `(BulkLoadId, LoadPosition)`; `Version` mapeada a `xmin` sin usarse aún como marca de concurrencia (R39F es del bloque 16). Las ventas cambian existencias sin tocar `UpdatedAt`.

## Risks / Trade-offs

- [Si no se puede escribir el evento de fallo] → se registra en el log y se conserva el error original.
- [`.env` existentes sin la variable nueva] → Compose falla con un mensaje que la nombra.

## Migration Plan

Migración `AddAudit`; en una instalación existente, agregar `POSTGRES_APP_PASSWORD` a `.env` y volver a levantar.
