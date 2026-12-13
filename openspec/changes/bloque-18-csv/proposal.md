# Propuesta: bloque 18, importar y exportar CSV

## Why

El catálogo solo se llena con datos generados y solo se consulta por páginas. El negocio necesita cargar
datos reales desde un archivo y sacar el catálogo completo, con memoria acotada aunque sean 100.000.

## What Changes

- `POST /products/bulk-loads/import`: registra una carga con origen CSV que usa la misma cola, lotes,
  seguimiento, errores y control que la generación (R34F).
- `GET /products/export`: CSV en flujo con los filtros y el orden del listado (R35F).
- La carga masiva lee los productos por un puerto de fuente de datos; el generador y el CSV son sus
  adaptadores (R34NF).
- El archivo se guarda en un volumen compartido por las réplicas; Nginx admite archivos grandes en la
  importación y no almacena en búfer la exportación.
- SPA: subir un CSV desde la pantalla de cargas (R52F) y descargar la exportación desde el listado (R53F).
- Medición de la memoria de la API con 100.000 y 1.000.000 (R27NF).
- `docs/SRS.md` fija el contrato del archivo (columnas y formato); `docs/ARQUITECTURA.md` y `README.md`
  registran el volumen y los endpoints.

## Capabilities

### New Capabilities
- `importacion-csv`: cargar productos desde un archivo CSV con el control de las cargas masivas.
- `exportacion-csv`: descargar los productos filtrados en un archivo CSV.

### Modified Capabilities
- `spa-carga-masiva`: se agrega la subida de un CSV.
- `spa-productos`: se agrega la descarga de la exportación.

## Impact

- Back: puerto de fuente de productos, columna `BulkLoads.FilePath` (migración), dos endpoints y la opción
  `BulkLoad:ImportDirectory`.
- Infraestructura: volumen `imports`, dos `location` nuevas en Nginx, variable `IMPORT_MAX_BODY_SIZE`.
- Sin dependencias nuevas.
