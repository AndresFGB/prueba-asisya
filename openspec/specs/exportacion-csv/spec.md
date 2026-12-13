# exportacion-csv Specification

## Purpose

Permite obtener el catálogo completo, o su parte filtrada, en un archivo sin paginar.

## Requirements

### Requirement: Exportar los productos a CSV
El sistema SHALL responder a `GET /products/export` con token un archivo CSV en flujo con un encabezado y
una línea por producto, aplicando los filtros y el orden del listado e ignorando la paginación (R35F).

#### Scenario: Exportación completa
- **WHEN** hay 100.000 productos y se exporta sin filtros
- **THEN** el archivo tiene 100.001 líneas

#### Scenario: Con filtro de categoría
- **WHEN** se exporta con `categoryId` de SERVIDORES
- **THEN** el archivo solo tiene productos de esa categoría

#### Scenario: Sin token
- **WHEN** se pide sin token
- **THEN** la respuesta es 401

### Requirement: El archivo exportado es seguro y se puede volver a importar
El sistema SHALL escapar las comas, comillas y saltos de línea, neutralizar los textos que una hoja de
cálculo ejecutaría como fórmula y usar columnas que la importación acepta.

#### Scenario: Nombre con fórmula
- **WHEN** un producto se llama `=1+1`
- **THEN** la celda empieza con un apóstrofo y al importar el archivo el nombre vuelve a ser `=1+1`

### Requirement: Memoria acotada al exportar
La memoria de una exportación MUST NOT crecer con la cantidad de productos (R27NF).

#### Scenario: Diez veces más registros
- **WHEN** se exportan 1.000.000 de productos
- **THEN** el pico de memoria de la API difiere en menos del 20 % del pico con 100.000
