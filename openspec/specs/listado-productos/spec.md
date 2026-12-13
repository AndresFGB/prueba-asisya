# listado-productos Specification

## Purpose

Permite consultar el catálogo de productos por páginas, con filtros por categoría y precio, búsqueda por nombre y orden, de forma segura y rápida aun con 100.000 productos.

## Requirements

### Requirement: Contrato de parámetros de GET /products (SRS 0.6)
Los nombres, tipos y valores por defecto de los parámetros de `GET /products` SHALL ser los del contrato de docs/SRS.md: `page`, `pageSize`, `categoryId`, `minPrice`, `maxPrice`, `search`, `sortBy` (`name` o `price`) y `sortDirection` (`asc` o `desc`), más `supplierId` (R58F). La respuesta SHALL tener `items`, `page`, `pageSize`, `totalCount` y `totalPages`. Cambiar un nombre es un cambio de contrato.

#### Scenario: Nombres en la especificación OpenAPI
- **WHEN** se consulta la especificación OpenAPI
- **THEN** `GET /products` lista exactamente esos parámetros, con sus tipos y valores por defecto

#### Scenario: Forma de la respuesta
- **WHEN** se pide el listado
- **THEN** la respuesta tiene exactamente las propiedades `items`, `page`, `pageSize`, `totalCount` y `totalPages` en camelCase

#### Scenario: Valor de orden fuera de la lista
- **WHEN** se envía `sortBy` con un valor distinto de `name` o `price`, o `sortDirection` distinto de `asc` o `desc`
- **THEN** responde 400 con Problem Details que indica el parámetro

### Requirement: Listado paginado (R07F)
El sistema SHALL listar productos mediante `GET /products`, sin exigir token, recibiendo el número de página (desde 1) y el tamaño de página, y devolviendo los productos de esa página con el nombre y la imagen de su categoría, el número y el tamaño de página aplicados, el total de registros que cumplen la consulta y el total de páginas.

#### Scenario: Segunda página
- **GIVEN** 45 productos
- **WHEN** se pide la página 2 con tamaño 20
- **THEN** responde 200 con los registros 21 a 40 del orden aplicado, total de registros 45 y total de páginas 3

#### Scenario: Valores por defecto
- **WHEN** se pide el listado sin número ni tamaño de página
- **THEN** devuelve la página 1 con el tamaño por defecto configurado (20)

#### Scenario: Página más allá del final
- **GIVEN** 45 productos
- **WHEN** se pide la página 10 con tamaño 20
- **THEN** responde 200 con la lista vacía y el total de registros 45

#### Scenario: Sin token
- **WHEN** se pide el listado sin token
- **THEN** responde 200

### Requirement: Tamaño y número de página válidos (R07F, R31NF)
El sistema SHALL rechazar con 400 y Problem Details un tamaño de página mayor que el máximo configurado (100 por defecto) o menor que 1, y un número de página menor que 1.

#### Scenario: Tamaño mayor que el máximo
- **WHEN** se pide el listado con tamaño 101 y el máximo configurado es 100
- **THEN** responde 400 con el detalle del parámetro del tamaño

#### Scenario: Máximo configurado
- **GIVEN** el tamaño máximo de página configurado en 50
- **WHEN** se pide el listado con tamaño 51
- **THEN** responde 400

#### Scenario: Valores no positivos o no numéricos
- **WHEN** el número o el tamaño de página es 0, negativo o no es un entero
- **THEN** responde 400

### Requirement: Filtro por categoría (R08F)
El sistema SHALL permitir filtrar el listado por el identificador de una categoría; con el filtro solo se devuelven productos de esa categoría y el total cuenta solo esos productos.

#### Scenario: Filtro SERVIDORES
- **GIVEN** productos en SERVIDORES y en CLOUD
- **WHEN** se filtra por el identificador de SERVIDORES
- **THEN** todos los productos devueltos pertenecen a SERVIDORES y el total coincide con el conteo en la base de datos

#### Scenario: Categoría sin productos o inexistente
- **WHEN** se filtra por una categoría sin productos o por un identificador que no existe
- **THEN** responde 200 con la lista vacía y total 0

### Requirement: Filtro por rango de precio (R09F)
El sistema SHALL permitir filtrar el listado por precio mínimo, máximo o ambos, inclusive en los dos extremos. Un producto sin precio no cumple un filtro de precio.

#### Scenario: Rango cerrado
- **WHEN** se filtra con mínimo 100 y máximo 500
- **THEN** todos los productos devueltos tienen un precio entre 100 y 500, inclusive, y los de precio 100 y 500 se incluyen

#### Scenario: Solo uno de los extremos
- **WHEN** se filtra solo con mínimo 100, o solo con máximo 500
- **THEN** se devuelven los productos con precio mayor o igual a 100, o menor o igual a 500, respectivamente

#### Scenario: Rango inválido
- **WHEN** el mínimo o el máximo es negativo o no es un número, o el mínimo es mayor que el máximo
- **THEN** responde 400 con el detalle del parámetro

### Requirement: Búsqueda por nombre (R10F)
El sistema SHALL permitir buscar productos cuyo nombre contiene el texto indicado, sin distinguir mayúsculas de minúsculas. Los espacios en los extremos del texto se ignoran y un texto vacío no filtra. La búsqueda se combina con los filtros y el orden.

#### Scenario: Coincidencia parcial
- **GIVEN** productos «Servidor Rack 2U», «SERVICIO cloud» y «Switch»
- **WHEN** se busca «serv»
- **THEN** se devuelven los dos primeros y no el tercero

#### Scenario: Comodines como texto literal
- **GIVEN** un producto «Disco 100%» y otro «Disco 1000»
- **WHEN** se busca «0%» o «_»
- **THEN** solo se devuelven productos cuyo nombre contiene literalmente ese texto

#### Scenario: Caracteres especiales
- **WHEN** se busca un texto con comillas, barras invertidas, acentos o símbolos
- **THEN** responde 200 o 400, nunca 500

#### Scenario: Texto inválido
- **WHEN** el texto buscado supera 40 caracteres, la longitud máxima del nombre, o contiene el carácter nulo
- **THEN** responde 400

### Requirement: Orden del listado (R36F)
El sistema SHALL ordenar el listado por nombre o por precio, ascendente o descendente, usando el identificador del producto como desempate en el mismo sentido. Sin orden indicado, el listado sigue el identificador ascendente. Un campo o sentido fuera de la lista permitida responde 400.

#### Scenario: Precio ascendente
- **WHEN** se ordena por precio ascendente
- **THEN** cada producto devuelto tiene un precio mayor o igual que el anterior

#### Scenario: Recorrido completo con valores repetidos
- **GIVEN** varios productos con el mismo precio o el mismo nombre
- **WHEN** se recorren todas las páginas ordenando por precio o por nombre
- **THEN** cada producto aparece exactamente una vez

#### Scenario: Productos sin precio
- **GIVEN** productos con el precio vacío
- **WHEN** se ordena por precio
- **THEN** el precio vacío cuenta como mayor que cualquier precio: los productos sin precio van al final en orden ascendente y al principio en descendente

#### Scenario: Campo no permitido
- **WHEN** se pide ordenar por un campo que no es nombre ni precio, o con un sentido distinto de ascendente o descendente
- **THEN** responde 400 y no se ejecuta la consulta

### Requirement: Resistencia a inyección en el listado (R06NF)
La búsqueda, los filtros y el orden SHALL tratarse como parámetros de la consulta y MUST NOT concatenarse en el texto SQL.

#### Scenario: Cadena de inyección en la búsqueda
- **WHEN** se busca `' OR 1=1 --`
- **THEN** responde 200 con 0 resultados (si ningún nombre contiene ese texto) y los datos de la base no cambian

#### Scenario: Inyección en el orden
- **WHEN** el campo de orden es `ProductName; DROP TABLE "Products"`
- **THEN** responde 400 y la tabla de productos sigue intacta

### Requirement: Tiempo de respuesta del listado (R02NF, S-06, S-07)
Con 100.000 productos, el listado paginado SHALL responder con un percentil 95 menor o igual a 300 ms y 0 % de errores bajo 50 usuarios virtuales durante 60 s.

#### Scenario: Prueba de carga del listado
- **GIVEN** 100.000 productos cargados
- **WHEN** 50 usuarios virtuales piden la primera página durante 60 s
- **THEN** el p95 es menor o igual a 300 ms y no hay errores

### Requirement: Búsqueda, orden y páginas profundas dentro de la meta (R39NF)
La búsqueda por nombre, el orden por nombre y por precio y la última página del listado SHALL cumplir la meta de tiempo de R02NF.

#### Scenario: Consultas costosas
- **GIVEN** 100.000 productos cargados
- **WHEN** se repite el escenario de R02NF buscando «serv», ordenando por nombre, ordenando por precio y pidiendo la última página
- **THEN** en cada caso el p95 es menor o igual a 300 ms

### Requirement: Filtro por proveedor (R58F)
`GET /products` SHALL filtrar por `supplierId`, combinable con los demás filtros.

#### Scenario: Proveedor con productos
- **WHEN** se filtra por un proveedor
- **THEN** todos los productos devueltos pertenecen a ese proveedor
