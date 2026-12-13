# 4. Informe de finalización de pruebas

Según ISO/IEC/IEEE 29119-3. Ejecución del 2026-12-13; entorno en el [plan](01-plan-de-pruebas.md#13-entorno-de-la-ejecución).

## 4.1 Conclusión

El sistema cumple **69 de los 73 requisitos** de la entrega 1. Quedan:

| Requisito | Veredicto | Motivo |
|---|---|---|
| R19NF | No cumple | El repositorio es privado (el acceso anónimo responde 404) |
| R39NF | No cumple | La búsqueda «serv» y la última página superan 300 ms de p95 |
| R37NF | Parcial | Se verifica el preflight de CORS; no el bloqueo en un navegador |
| R33NF | No verificado | No se probó sin conexión a internet |

## 4.2 Resultados

| Conjunto | Resultado |
|---|---|
| Back, unitarias | 163 de 163 |
| Back, integración | 241 de 241 |
| SPA, componentes | 55 de 55 |
| Recorrido en navegador (Edge) | 18 de 18 |
| Verificación del despliegue | 18 de 18 |
| `dotnet format`, ESLint, Prettier | Sin diferencias ni advertencias |
| Dependencias (`dotnet list --vulnerable`, `npm audit`) | Sin vulnerabilidades altas ni críticas |
| Secretos (gitleaks, 26 commits) | Sin hallazgos |

## 4.3 Cobertura de líneas

| Ensamblado o parte | Cobertura | Meta (S-08) |
|---|---|---|
| Catalog.Domain | 75,8 % (47 de 62) | ≥ 70 % |
| Catalog.Application | 99,6 % (457 de 459) | ≥ 70 % |
| Catalog.Api | 99,3 % (278 de 280) | Sin meta |
| Catalog.Infrastructure (sin migraciones) | 93,8 % (289 de 308) | Sin meta |
| SPA | 97,3 % de líneas; 92,1 % de ramas | Sin meta |

El back combina unitarias e integración. Solo con las unitarias, Aplicación tiene 98,9 % y Dominio 75,8 %. Lo que falta en Dominio es casi todo `Supplier`, que la entrega 1 almacena pero no usa.

## 4.4 Rendimiento

### Carga masiva (R01NF)

| Medición | Tiempo |
|---|---|
| 10.000 productos por lotes | 0,630 s |
| 10.000 productos uno por uno | 15,280 s (24,24 veces más) |
| 100.000 productos por lotes (prueba de integración) | 6,10 s |
| 100.000 productos en el sistema desplegado | 7,0 s de procesamiento; la solicitud respondió 202 en 0,38 s |

### Consultas con k6 (R02NF, R39NF)

50 usuarios virtuales, 60 s por escenario, página de 20, 100.000 productos («serv» coincide con 24.939), a través de Nginx con una réplica de la API y el límite de tasa elevado para no medir el límite.

| Requisito | Escenario | Peticiones | Mediana | p95 | p99 | Errores | ¿Cumple (p95 ≤ 300 ms)? |
|---|---|---|---|---|---|---|---|
| R02NF | Listado | 41.792 | 63,66 ms | 136,12 ms | 183,49 ms | 0 % | Sí |
| R39NF | Búsqueda «serv» | 15.206 | 183,74 ms | **350,47 ms** | 474,69 ms | 0 % | **No** |
| R39NF | Orden por nombre | 36.866 | 73,89 ms | 150,02 ms | 197,57 ms | 0 % | Sí |
| R39NF | Orden por precio | 31.211 | 81,97 ms | 204,37 ms | 289,39 ms | 0 % | Sí |
| R39NF | Última página | 13.238 | 216,14 ms | **383,49 ms** | 469,94 ms | 0 % | **No** |

Es una sola ejecución en un equipo mayor que el de referencia de S-06, compartido por k6, la API y la base. La medición anterior ([`VERIFICACION_PRUEBAS.md`](../VERIFICACION_PRUEBAS.md), sección 8: 470,77 ms y 446,35 ms en los dos casos que fallan) se hizo sin Nginx y en modo de desarrollo, por lo que las cifras no son comparables entre sí.

## 4.5 Incidentes de la ejecución

| Incidente | Causa | Tratamiento |
|---|---|---|
| El primer `docker compose up` desde cero falló | El equipo no resolvió el DNS de los registros de imágenes | Se repitió y levantó |
| `dotnet ef database update`, tal como lo indicaba el README anterior, fallaba en un clon limpio | Faltaba restaurar los paquetes | El README usa `dotnet run … -- migrate` |
| El motor de Docker se detuvo al final de la sesión | Docker Desktop recibió la orden de salir (`POST /app/quit` en su registro); no se sabe quién la envió | Las pruebas que lo necesitan ya habían terminado; quedaron sin borrar los contenedores de prueba |
| La ráfaga del límite de tasa no recibió ningún 429 | Defecto de la prueba: 200 procesos `curl` tardaban unos 8 s y no superaban el ritmo permitido | Se usa un solo `curl` en paralelo |

## 4.6 Pendientes

**Requisitos**
1. Publicar el repositorio (R19NF) y pedir a otra persona que siga el README.
2. Bajar el p95 de la búsqueda y de la última página (R39NF). Candidatos: no contar el total en cada petición y paginar por clave en lugar de desplazamiento.
3. Probar sin conexión (R33NF) y el bloqueo de CORS en un navegador (R37NF).

**Calidad de las pruebas** (hallazgos de la auditoría que siguen vigentes)
4. La prueba del hash solo descarta la contraseña en claro; falta comprobar sal y verificación (R09NF).
5. La expiración de la caché se prueba esperando tiempo real; debería usar un reloj falso.
6. No hay prueba de arquitectura que impida a un controlador usar tipos del Dominio (R07NF).

**Integración continua**
7. El CI no mide cobertura ni ejecuta el recorrido, la verificación del despliegue, k6 ni gitleaks.
