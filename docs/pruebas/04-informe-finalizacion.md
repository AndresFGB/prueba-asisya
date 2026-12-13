# 4. Informe de finalización de pruebas

Según ISO/IEC/IEEE 29119-3. Ejecución del 2026-12-13 sobre `main` (`36f1407`); entorno en el [plan](01-plan-de-pruebas.md#13-entorno-de-la-ejecución).

## 4.1 Conclusión

| Iteración | Requisitos | Cumplen | No cumplen | Parcial | No verificados |
|---|---|---|---|---|---|
| 1 | 73 | 68 | 2 | 0 | 3 |
| 2 | 69 | 68 | 0 | 1 | 0 |
| **Total** | **142** | **136** | **2** | **1** | **3** |

| Requisito | Veredicto | Motivo |
|---|---|---|
| R19NF | No cumple | El repositorio es privado (el acceso anónimo responde 404) |
| R39NF | No cumple | La búsqueda «serv» (313 ms) y la última página (384 ms) superan los 300 ms de p95 |
| R41NF | Parcial | La cobertura supera el 70 % en local; no se consultó el reporte del pipeline |
| R17NF | No verificado | No se consultó GitHub Actions |
| R21NF | No verificado | No se consultó GitHub Actions |
| R33NF | No verificado | No se probó sin conexión a internet |

## 4.2 Resultados

| Conjunto | Resultado |
|---|---|
| Back, unitarias | 245 de 245 |
| Back, integración | 487 de 487 |
| SPA, componentes | 91 de 91 (19 archivos) |
| Recorrido en navegador (Edge) | 28 de 28 |
| Verificación del despliegue | 18 de 18 |
| Verificación de memoria | 3 de 3 |
| `dotnet format`, ESLint, Prettier, compilación | Sin diferencias ni advertencias |
| Dependencias (`dotnet list --vulnerable`, `npm audit`) | Sin vulnerabilidades altas ni críticas |
| Secretos (gitleaks, 48 commits) | Sin hallazgos |

## 4.3 Cobertura de líneas

| Ensamblado o parte | Solo unitarias | Unitarias e integración | Meta (S-08) |
|---|---|---|---|
| Catalog.Domain | 89,9 % (151 de 168) | 91,7 % (154 de 168) | ≥ 70 % |
| Catalog.Application | 93,9 % (1.773 de 1.888) | 98,7 % (1.864 de 1.888) | ≥ 70 % |
| Catalog.Api | — | 96,2 % (536 de 557) | Sin meta |
| Catalog.Infrastructure | — | 96,5 % (1.587 de 1.645) | Sin meta |
| SPA | — | 91,6 % de líneas; 87,4 % de ramas | Sin meta |

Sin migraciones ni código generado. La meta se mide con las unitarias, que es lo que exige el paso del CI.

## 4.4 Rendimiento

### Carga masiva y reportes

| Medición | Resultado |
|---|---|
| 10.000 productos por lotes (R01NF) | 0,560 s |
| 10.000 productos uno por uno (R01NF) | 13,838 s (24,71 veces más) |
| 100.000 productos por lotes (prueba de integración) | 6,31 s |
| 100.000 productos en el sistema desplegado | 6,5 s de procesamiento; la solicitud respondió 202 en 0,19 a 0,21 s (primera tras arrancar) |
| Reporte de productos más vendidos, 108.547 líneas (R44NF) | p95 de 59 ms (meta: 1 s) |
| Reporte de ventas por vendedor, 108.547 líneas (R44NF) | p95 de 193 ms (meta: 1 s) |

### Consultas con k6 (R02NF, R39NF)

50 usuarios virtuales, 60 s por escenario, página de 20, 100.000 productos, a través de Nginx con una réplica de la API y el límite de tasa elevado para no medir el límite.

| Requisito | Escenario | Peticiones | Mediana | p95 | p99 | Errores | ¿Cumple (p95 ≤ 300 ms)? |
|---|---|---|---|---|---|---|---|
| R02NF | Listado | 46.065 | 59,84 ms | 107,63 ms | 136,06 ms | 0 % | Sí |
| R39NF | Búsqueda «serv» | 16.145 | 178,11 ms | **313,20 ms** | 375,45 ms | 0 % | **No** |
| R39NF | Orden por nombre | 34.316 | 81,57 ms | 148,30 ms | 184,19 ms | 0 % | Sí |
| R39NF | Orden por precio | 41.095 | 66,55 ms | 126,28 ms | 163,48 ms | 0 % | Sí |
| R39NF | Última página | 12.701 | 228,99 ms | **383,72 ms** | 453,25 ms | 0 % | **No** |

Es una sola ejecución en un equipo mayor que el de referencia de S-06, compartido por k6, la API y la base. En la ejecución anterior, con el código de la iteración 1, los dos casos que fallan midieron 350,47 ms y 383,49 ms.

### Memoria máxima de la API (R27NF)

| Operación | 100.000 registros | 1.000.000 de registros | Diferencia (meta: < 20 %) |
|---|---|---|---|
| Generar | 172 MiB | 180 MiB | 4,4 % |
| Importar CSV | 182 MiB | 193 MiB | 5,9 % |
| Exportar CSV | 153 MiB | 155 MiB | 1,0 % |

### Caída de la API durante una carga (R24NF, R46NF)

`docker kill` con 55.000 productos confirmados de 100.000. Al reiniciar, la carga terminó Completada con 100.000 productos y 100.000 posiciones distintas, y la auditoría registró «lote 12, filas 55.001 a 60.000» con una reanudación.

## 4.5 Incidentes de la ejecución

| Incidente | Causa | Tratamiento |
|---|---|---|
| La solicitud de generación parecía tardar 2 s (R05F exige menos de 1 s) | Defecto de la medición: el cliente probaba primero `localhost` por IPv6 y el puerto se publica solo en 127.0.0.1 | Se midió contra 127.0.0.1: 0,19 a 0,21 s |
| La comprobación de CORS bloqueó también el origen permitido | Defecto de la prueba: la página se simulaba interceptando la petición en el navegador | Se repitió con páginas servidas por servidores reales |
| La API y `migrate` escriben `Error: libgssapi_krb5.so.2: cannot open shared object file` al arrancar | La imagen no trae la biblioteca de Kerberos que Npgsql intenta cargar; no se usa Kerberos | No afecta al funcionamiento; queda como pendiente |

## 4.6 Pendientes

**Requisitos**
1. Publicar el repositorio (R19NF) y pedir a otra persona que siga el README.
2. Bajar el p95 de la búsqueda y de la última página (R39NF). Candidatos: no contar el total en cada petición y paginar por clave en lugar de desplazamiento.
3. Confirmar en la pestaña Actions que el último commit está en verde, con las imágenes y la cobertura (R17NF, R21NF, R41NF).
4. Probar sin conexión a internet (R33NF).

**Calidad de las pruebas**
5. No hay prueba de arquitectura que impida a un controlador usar tipos del Dominio (R07NF).
6. Las pantallas de R47F a R52F y R77F se prueban con la API simulada; el recorrido en navegador no las cubre.
7. Las comprobaciones puntuales de R24NF, R30F, R45NF, R50F, R53F y R79F no están automatizadas en el repositorio.

**Integración continua y despliegue**
8. El CI no ejecuta el recorrido, las verificaciones del despliegue y de memoria, k6 ni gitleaks.
9. Silenciar el aviso de `libgssapi_krb5` al arrancar.
