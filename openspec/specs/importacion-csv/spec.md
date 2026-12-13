# importacion-csv Specification

## Purpose

Permite cargar productos reales desde un archivo CSV con el mismo control que la generación masiva.

## Requirements

### Requirement: Importar productos desde un CSV
El sistema SHALL aceptar `POST /products/bulk-loads/import` con token y un archivo CSV en el campo `file`,
registrar una carga con origen CSV y responder 202. La carga se procesa por lotes como la generación y
admite consultar, cancelar, reintentar y deshacer (R34F).

#### Scenario: Archivo válido
- **WHEN** se sube un CSV con 10.000 filas válidas
- **THEN** la respuesta es 202 y la carga termina Completada con 10.000 productos

#### Scenario: Sin token
- **WHEN** se sube un archivo sin token
- **THEN** la respuesta es 401

### Requirement: Rechazar archivos que no sirven
El sistema SHALL responder 400 sin registrar la carga cuando el archivo no es un CSV `.csv` en UTF-8, le
faltan las columnas `ProductName` o `CategoryId`, no tiene filas o supera el máximo de registros por carga.

#### Scenario: Faltan columnas
- **WHEN** el encabezado no incluye `CategoryId`
- **THEN** la respuesta es 400 y no se registra ninguna carga

#### Scenario: No es CSV
- **WHEN** se sube un archivo binario o con otra extensión
- **THEN** la respuesta es 400

### Requirement: Errores por fila
El sistema SHALL guardar las filas válidas y registrar cada fila inválida con el número de línea del
archivo, el campo y el motivo, con el tope configurado (R30F, R45NF).

#### Scenario: Una fila inválida
- **WHEN** un CSV de 10.000 filas tiene una fila inválida en la línea 7.342
- **THEN** quedan 9.999 productos y un único error en la posición 7.342

### Requirement: Fuentes de datos intercambiables
El proceso de carga MUST depender solo de la interfaz de fuente de datos, sin condicionales por formato
(R34NF).

#### Scenario: Formato nuevo
- **WHEN** se agrega un adaptador de otro formato
- **THEN** el proceso de carga no cambia

### Requirement: Memoria acotada al importar
La memoria de una carga SHALL depender del tamaño de lote y no de la cantidad de filas (R27NF).

#### Scenario: Diez veces más registros
- **WHEN** se importan 1.000.000 de filas con el mismo tamaño de lote que 100.000
- **THEN** el pico de memoria de la API difiere en menos del 20 %
