# 1. Plan de pruebas

Según ISO/IEC/IEEE 29119-3, con el proceso de la 29119-2. La referencia de qué debe cumplirse es `docs/SRS.md`.

## 1.1 Alcance

**Se prueba:** los 142 requisitos del SRS.

| Iteración | En el SRS | Contenido | Requisitos |
|---|---|---|---|
| 1 | Entrega 1 | Inicio de sesión, categorías, productos, listado, generación masiva, SPA, despliegue y CI | 73 |
| 2 | Fase 2 | Proveedores, clientes, empleados, transportadoras, órdenes, reportes, ventas en masa, auditoría, concurrencia optimista, control de cargas, CSV y cobertura mínima | 69 |

**No se prueba:** usuarios y roles (no existen, S-02), el despliegue en la nube (solo descrito), navegadores distintos de Microsoft Edge y accesibilidad.

## 1.2 Niveles y tipos de prueba

| Nivel | Qué cubre | Herramientas | Dónde | ¿En el CI? |
|---|---|---|---|---|
| Unitaria (back) | Servicios, reglas de dominio, validaciones, opciones, dependencias entre capas | xUnit, Moq | `backend/tests/Catalog.UnitTests` | Sí |
| Integración (back) | API sobre PostgreSQL real, esquema, seguridad, cargas, órdenes, auditoría | xUnit, WebApplicationFactory, Testcontainers | `backend/tests/Catalog.IntegrationTests` | Sí |
| Componentes (SPA) | Pantallas, formularios, cliente HTTP, sesión; con la API simulada | Vitest, Testing Library, jsdom | `frontend/src/**/*.test.ts(x)` | Sí |
| Sistema (recorrido) | La SPA en un navegador real contra el sistema desplegado | playwright-core | `frontend/e2e/recorrido.mjs` | No |
| Sistema (despliegue) | Réplicas, límite de tasa, caída de la base, hash, contrato | Bash, curl, Docker | `docker/pruebas/verificar-despliegue.sh` | No |
| Sistema (memoria) | Memoria máxima al generar, importar y exportar | Bash, curl, Docker | `docker/pruebas/verificar-memoria.sh` | No |
| Rendimiento | p95 de las consultas con 50 usuarios | k6 | `backend/tests/perf/list-products.js` | No |
| Cobertura | Líneas de Dominio y Aplicación con las unitarias | coverlet, `check_coverage.py` | `.github/scripts` | Sí |
| Estáticas | Estilo, formato, dependencias vulnerables, secretos | dotnet format, ESLint, Prettier, npm audit, gitleaks | — | Sí, salvo gitleaks |
| Comprobaciones puntuales | Criterios que las pruebas del repositorio cubren solo en parte | Guiones desechables (Python, playwright-core) | No están en el repositorio | No |

No se usa el proveedor InMemory de EF Core: la integración corre contra el mismo motor que el sistema (AD-10).

## 1.3 Entorno de la ejecución

| Elemento | Valor |
|---|---|
| Fecha | 2026-12-13 |
| Código | `main`, commit `36f1407` |
| Equipo | Windows 11; 12 CPU lógicas; Docker 26.1.4 con 8 GB |
| Versiones | .NET SDK 10.0.405; Node 22.22.0; PostgreSQL 18.7; k6 2.4.0; gitleaks 8.30.1 |
| CI | GitHub Actions, ejecución 21 (push de `ab715bb`, que sobre `36f1407` solo cambia documentación): éxito; resumen de la ejecución aportado por el autor |
| Datos de sistema y rendimiento | Clon limpio de `main` y proyectos de Compose desechables con volúmenes vacíos; los productos los genera la propia API |

## 1.4 Criterios

**Entrada:** el código compila sin advertencias y Docker está disponible.

**Salida:** todas las pruebas automatizadas en verde; cada requisito con un caso y un veredicto; cobertura de líneas de Dominio y Aplicación de al menos 70 % (S-08); resultados de rendimiento registrados, cumplan o no.

**Suspensión:** si falla el arranque del sistema, se detienen las pruebas de sistema y rendimiento hasta corregirlo.

**Veredictos:** «Cumple» exige que se haya comprobado todo el criterio de aceptación; «No verificado», que no se pudo observar lo que pide (por ejemplo, el funcionamiento sin conexión a internet).

## 1.5 Cómo reproducir

Las órdenes están en la sección «Pruebas» del [README](../../README.md).

## 1.6 Riesgos

| Riesgo | Tratamiento |
|---|---|
| Las pruebas de rendimiento comparten equipo con la API y la base | Se declara en el informe; una sola ejecución no se toma como capacidad de producción |
| Varias pantallas de la SPA se prueban con la API simulada | La API se prueba aparte; el recorrido y las comprobaciones puntuales las unen en los casos principales |
| Las pruebas de sistema no corren en el CI | Se ejecutan a mano antes de entregar; registrado como pendiente |
| El resultado del CI en GitHub no se puede consultar sin acceso al repositorio | Se toma del resumen de la ejecución aportado por el autor y se identifica la ejecución |

## 1.7 Entregables

Estos cuatro documentos, los scripts de prueba y la ejecución del CI en GitHub Actions.
