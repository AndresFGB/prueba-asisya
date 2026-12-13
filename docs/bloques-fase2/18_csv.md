# Bloque 18 — Importar y exportar CSV

> Se usa junto con `00_CONTEXTO.md`. El código de `main` (entrega 1) es la base: respeta sus patrones. El back está en `backend/` y la SPA en `frontend/`. `docs/SRS.md` es la fuente de verdad. **Implementa solo los requisitos de este bloque.**

## Valor que entrega

Los productos entran desde un archivo y salen a uno, con memoria acotada aunque sean 100.000.

## Requisitos del bloque

R34F, R35F, R52F, R53F, R27NF, R34NF

## Decisiones ya tomadas

- La importación usa la misma cola y lotes que la generación; el archivo se guarda en un volumen local compartido por las réplicas.
- La exportación se transmite en flujo (proxy_buffering off en Nginx para esa ruta).

## Endpoints

Base: `/api`.

| Método | Ruta | Acceso | Requisitos |
|---|---|---|---|
| GET | /products/export | Token | R35F |
| POST | /products/bulk-loads/import | Token | R34F |

## Requisitos

### R34F — Importar productos desde un archivo CSV

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** El sistema debe permitir cargar productos desde un archivo CSV mediante `POST /products/bulk-loads/import`, con el mismo procesamiento por lotes, seguimiento y control que la generación.
- **Razón:** Permite cargar datos reales además de los generados. El archivo se guarda en un volumen local antes de procesarse, para poder reanudar (R24NF).
- **Criterio de aceptación:** Un CSV de 10.000 filas válidas produce una carga Completada con 10.000 productos; un archivo que no es CSV o no tiene las columnas esperadas responde 400.

### R35F — Exportar los productos a CSV

- **Tipo:** Funcional · **Prioridad:** Baja
- **Descripción:** El sistema debe permitir descargar todos los productos, con los filtros del listado, en un archivo CSV mediante `GET /products/export`, enviado por partes (streaming) sin cargarlo completo en memoria.
- **Razón:** Es la forma controlada de obtener los 100.000 registros, porque el listado los limita por página (R07F).
- **Criterio de aceptación:** La exportación de 100.000 productos produce un archivo de 100.001 líneas (encabezado y datos) y cumple R27NF.

### R52F — SPA: importar un CSV

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** La SPA debe permitir seleccionar un archivo CSV, subirlo y seguir la carga resultante en la pantalla de cargas.
- **Razón:** Aplica R34F en la interfaz.
- **Criterio de aceptación:** Al subir un CSV válido aparece la nueva carga; un archivo con otra extensión no se envía.

### R53F — SPA: descargar la exportación

- **Tipo:** Funcional · **Prioridad:** Baja
- **Descripción:** La SPA debe ofrecer un botón que descargue el CSV de los productos con los filtros aplicados en el listado.
- **Razón:** Descargar un archivo evita pintar 100.000 filas en el navegador.
- **Criterio de aceptación:** Con el filtro SERVIDORES, el archivo descargado contiene solo productos de esa categoría.

### R27NF — Memoria acotada en cargas y exportaciones

- **Tipo:** No funcional · **Prioridad:** Media
- **Descripción:** La memoria que usa la API durante una carga o una exportación debe depender del tamaño de lote, no de la cantidad total de registros.
- **Razón:** Permite pasar de 100.000 a millones de registros sin que la API se quede sin memoria. ISO/IEC 25010: Eficiencia de desempeño (utilización de recursos).
- **Criterio de aceptación:** Con el mismo tamaño de lote, el pico de memoria de la API con N = 1.000.000 difiere en menos del 20 % del pico con N = 100.000 (margen para el ruido de la medición).

### R34NF — Fuentes de datos intercambiables

- **Tipo:** No funcional · **Prioridad:** Media
- **Descripción:** La carga masiva debe recibir los productos a través de una interfaz (puerto) común, de modo que un formato nuevo solo requiera un adaptador nuevo, sin cambiar Dominio ni Aplicación.
- **Razón:** El generador y el CSV son adaptadores del mismo puerto; JSON u otros formatos quedan como extensión. ISO/IEC 25010: Mantenibilidad (modificabilidad); principio abierto/cerrado.
- **Criterio de aceptación:** El servicio de carga depende solo de la interfaz de fuente de datos, y el generador y el importador CSV la implementan sin condicionales por formato en el servicio.

## Terminado cuando

1. Se cumple el criterio de aceptación de cada requisito del bloque.
2. El código nuevo tiene sus pruebas.
3. Build, pruebas y formato en verde, back y SPA.
