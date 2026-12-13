# Diseño: bloque 18

## Context

La cola (`BulkLoads`), el escritor por COPY con aislamiento de filas, los reintentos y la reanudación ya
existen (bloques 06 y 17). `BulkLoadProcessor` genera los productos directamente y el COPY no escribe
`SupplierID`.

## Goals / Non-Goals

**Goals:** ver `proposal.md`.
**Non-Goals:** otros formatos, importar actualizaciones de productos existentes, limpiar archivos antiguos.

## Decisions

- **D1. Puerto de fuente.** `IProductSource { Source; Open(load) -> lector de lotes }`. El procesador elige
  por `load.Source` entre las fuentes registradas; no hay `if` por formato. El generador (Aplicación) y el
  CSV (Infraestructura) lo implementan. Los lotes se piden en orden creciente, así el CSV se lee una vez y
  en flujo, saltando los confirmados. Un fallo propio de la fuente (faltan categorías, falta el archivo)
  viaja como excepción con código.
- **D2. Puerto de archivo.** `IProductFileSource : IProductSource` agrega `Accepts(nombre)` e
  `Inspect(ruta)`; `IImportFileStore` guarda y borra. `BulkLoadService.ImportAsync` no conoce el formato.
- **D3. Validación por fila** con las mismas reglas de `ProductRequest` (DataAnnotations) y existencia de
  categoría y proveedor, cargadas una vez. Alternativa descartada: dejar que la base rechace; una llave
  foránea rota no se puede aislar barato y los mensajes serían los de PostgreSQL. El escritor recibe las
  filas rechazadas junto con las válidas y las cuenta en la misma transacción.
- **D4. Posición** = línea del archivo donde empieza el registro; es también `LoadPosition`, así el índice
  único protege el reintento (R25NF).
- **D5. Lector CSV propio** (RFC 4180, coma, UTF-8), con tope de 64 KiB por registro para que unas
  comillas sin cerrar no carguen el archivo en memoria. Alternativa: CsvHelper; no vale una dependencia
  para un formato y dos columnas obligatorias.
- **D6. Columnas.** Obligatorias `ProductName`, `CategoryId`; opcionales `SupplierId`, `QuantityPerUnit`,
  `UnitPrice`, `UnitsInStock`, `UnitsOnOrder`, `ReorderLevel`, `Discontinued`; las demás se ignoran. La
  exportación agrega `ProductId`, `CategoryName`, `SupplierName`. Punto decimal, `true`/`false`.
- **D7. Fórmulas (OWASP CSV injection).** Un texto que empieza con `= + - @`, tabulador o retorno sale con
  un apóstrofo delante; la importación lo quita.
- **D8. Exportación** con `AsAsyncEnumerable` y escritura con vaciado periódico. La respuesta no empieza
  hasta leer la primera fila, para que una base caída siga respondiendo 503. Nginx:
  `proxy_buffering off` en esa ruta.
- **D9. Subida** multipart (`file`), que ASP.NET vuelca a disco temporal. Tope de 100 MB en la API y
  `IMPORT_MAX_BODY_SIZE` (100m) en Nginx solo para esa ruta. El nombre en disco es un GUID: el del usuario
  no llega al sistema de archivos.
- **D10. Recolector de estación de trabajo** en Compose (`DOTNET_gcServer=0`). Con el de servidor, el pico
  al generar 1.000.000 superó en 20,9 % al de 100.000; con este, las tres operaciones quedan entre 2 % y 7 %.

## Risks / Trade-offs

- [Los archivos se acumulan en el volumen] → se conservan para reintentar; la limpieza queda fuera del bloque.
- [La SPA guarda el archivo descargado en memoria del navegador] → la descarga necesita el token en la
  cabecera; a 100.000 filas son unos 10 MB.
- [Un corte durante la exportación deja un archivo truncado] → la conexión se aborta y el navegador lo
  reporta como descarga fallida.

## Migration Plan

Migración que agrega `FilePath` (anulable). `docker compose up` crea el volumen. Revertir: migración hacia
atrás.
