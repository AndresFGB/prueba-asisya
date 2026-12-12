# Bloque 05 — Listado de productos: paginación, filtros, búsqueda y orden

> Se usa junto con `00_CONTEXTO.md`. **Implementa solo los requisitos de este bloque.** Prerrequisito: Bloque 04.

## Valor que entrega

El catálogo se consulta con paginación, filtros, búsqueda y orden, rápido aun con 100.000 productos.

## Requisitos del bloque

R07F, R08F, R09F, R10F, R36F, R02NF, R39NF, R36NF, R06NF

## Decisiones ya tomadas

- Tamaño de página por defecto 20 y máximo 100, configurables; la respuesta incluye el total de registros.
- Búsqueda parcial sin distinguir mayúsculas, apoyada en un índice de trigramas (extensión `pg_trgm`) sobre el nombre.
- Solo consultas parametrizadas (R06NF). El orden se acepta solo por campos de una lista permitida, con el identificador como desempate.
- Caché en memoria de 30 s para categorías y detalle de producto, invalidada en la réplica que escribe (R36NF).
- La medición de tiempos (R02NF, R39NF) se hace con k6 sobre 100.000 productos, después del bloque 06.

## Endpoints

Base: `/api`. **Público** = sin token; **Token** = exige JWT.

| Método | Ruta | Acceso | Requisitos |
|---|---|---|---|
| GET | /products | Público | R07F–R10F, R36F |

## Requisitos

### R07F — Listar productos con paginación

- **Tipo:** Funcional · **Prioridad:** Alta
- **Descripción:** El sistema debe listar productos con paginación mediante `GET /products`, recibiendo número y tamaño de página y devolviendo el total de registros.
- **Razón:** El enunciado exige listado con paginación (§3). El tamaño máximo de página impide pedir los 100.000 registros en una sola respuesta; para obtenerlos todos queda la exportación de la fase 2 (R35F).
- **Criterio de aceptación:** Con página 2 y tamaño 20 devuelve los registros 21 a 40 y el total; el tamaño por defecto es 20 y el máximo es 100 (configurable); un tamaño mayor responde 400.

### R08F — Filtrar productos por categoría

- **Tipo:** Funcional · **Prioridad:** Alta
- **Descripción:** El sistema debe permitir filtrar el listado de productos por categoría.
- **Razón:** La prueba exige filtros en el listado (§3); el criterio de filtrado lo define el equipo.
- **Criterio de aceptación:** Con el filtro SERVIDORES todos los productos devueltos pertenecen a esa categoría y el total coincide con el conteo en la base de datos.

### R09F — Filtrar productos por rango de precio

- **Tipo:** Funcional · **Prioridad:** Alta
- **Descripción:** El sistema debe permitir filtrar el listado de productos por precio mínimo y/o máximo.
- **Razón:** La prueba exige filtros en el listado (§3); el criterio de filtrado lo define el equipo.
- **Criterio de aceptación:** Con mínimo 100 y máximo 500 todos los productos devueltos tienen un precio entre 100 y 500, inclusive.

### R10F — Buscar productos por nombre

- **Tipo:** Funcional · **Prioridad:** Alta
- **Descripción:** El sistema debe permitir buscar productos por coincidencia parcial del nombre, sin distinguir mayúsculas de minúsculas.
- **Razón:** La prueba exige búsqueda en el listado (§3).
- **Criterio de aceptación:** Buscar «serv» devuelve los productos cuyo nombre contiene esa cadena en cualquier combinación de mayúsculas; un texto con caracteres especiales no produce error 500.

### R36F — Ordenar el listado de productos

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** El sistema debe permitir ordenar el listado por nombre o por precio, ascendente o descendente, usando el identificador como criterio de desempate.
- **Razón:** Refina la «consulta avanzada» del enunciado. El desempate evita que un producto aparezca en dos páginas o en ninguna cuando hay valores iguales.
- **Criterio de aceptación:** Ordenado por precio ascendente, cada producto tiene un precio mayor o igual al anterior; recorrer todas las páginas devuelve cada producto exactamente una vez.

### R02NF — Tiempo de respuesta del listado en el escenario de prueba

- **Tipo:** No funcional · **Prioridad:** Alta
- **Descripción:** En el escenario de prueba del supuesto S-06, el listado paginado debe responder con un percentil 95 menor o igual a 300 ms.
- **Razón:** El enunciado pide soportar cargas altas (§4) sin dar cifras. El escenario y la meta son supuestos declarados (S-06, S-07), no una promesa de capacidad real. ISO/IEC 25010: Eficiencia de desempeño.
- **Criterio de aceptación:** Prueba de carga con 50 usuarios virtuales durante 60 s sobre 100.000 productos: p95 menor o igual a 300 ms y 0 % de errores.

### R39NF — Búsqueda, ordenamiento y páginas profundas dentro de la meta

- **Tipo:** No funcional · **Prioridad:** Media
- **Descripción:** La búsqueda por nombre, el ordenamiento y las últimas páginas del listado deben cumplir la misma meta de tiempo de R02NF.
- **Razón:** Sin índices, la búsqueda parcial y el ordenamiento recorren los 100.000 registros. El diseño usa un índice de trigramas para la búsqueda y B-tree para categoría, precio y nombre (ADR). La paginación por cursor queda como mejora para millones de registros.
- **Criterio de aceptación:** El escenario de R02NF repetido buscando «serv», ordenando por nombre y por precio, y pidiendo la última página: p95 ≤ 300 ms.

### R36NF — Caché de consultas frecuentes

- **Tipo:** No funcional · **Prioridad:** Media
- **Descripción:** Las consultas de categorías y del detalle de producto deben servirse desde una caché en memoria con expiración corta, que se invalida en la réplica que realiza una escritura.
- **Razón:** El enunciado sugiere caché para cargas altas (§4). Con varias réplicas, otra réplica puede mostrar un dato anterior hasta que la caché expire (por defecto 30 s); se acepta y documenta, y una caché compartida (Redis) queda como camino de escalado.
- **Criterio de aceptación:** La segunda consulta del mismo detalle no llega a la base de datos (visible en los registros); tras actualizar el producto en la misma réplica, la consulta devuelve el dato nuevo.

### R06NF — Resistencia a inyección

- **Tipo:** No funcional · **Prioridad:** Alta
- **Descripción:** Los datos de entrada (búsqueda, filtros, formularios y archivos importados) deben tratarse como parámetros y nunca concatenarse en consultas.
- **Razón:** Base: OWASP Top 10, A03: inyección [13]. ISO/IEC 25010: Seguridad (integridad).
- **Criterio de aceptación:** Una búsqueda con la cadena `' OR 1=1 --` devuelve 0 resultados o 400, sin alterar ni exponer datos adicionales.

## Supuestos que aplican

- **S-06:** Escenario de carga: 50 usuarios virtuales durante 60 s sobre 100.000 productos.
- **S-07:** Tiempo de respuesta del listado: p95 ≤ 300 ms.

## Terminado cuando

1. Se cumple el criterio de aceptación de cada requisito de este bloque.
2. El código nuevo tiene sus pruebas unitarias, con dobles de prueba en lugar de dependencias externas.
3. Se cumple la definición de terminado de `00_CONTEXTO.md`.
