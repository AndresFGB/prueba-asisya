# 1. Plan de pruebas

Según ISO/IEC/IEEE 29119-3, con el proceso de la 29119-2. La referencia de qué debe cumplirse es `docs/SRS.md`.

## 1.1 Alcance

**Se prueba:** los 73 requisitos de la entrega 1: API REST (.NET 10), SPA (React), base de datos PostgreSQL y despliegue con Docker Compose y Nginx.

**No se prueba:** los requisitos de fases posteriores (usuarios y roles, importación de CSV, auditoría), el despliegue en la nube (solo descrito), navegadores distintos de Microsoft Edge y accesibilidad.

## 1.2 Niveles y tipos de prueba

| Nivel | Qué cubre | Herramientas | Dónde | ¿En el CI? |
|---|---|---|---|---|
| Unitaria (back) | Servicios, validaciones, opciones, dependencias entre capas | xUnit, Moq | `backend/tests/Catalog.UnitTests` | Sí |
| Integración (back) | API sobre PostgreSQL real, esquema, seguridad, carga masiva | xUnit, WebApplicationFactory, Testcontainers | `backend/tests/Catalog.IntegrationTests` | Sí |
| Componentes (SPA) | Pantallas, validación de formularios, cliente HTTP, sesión | Vitest, Testing Library, jsdom | `frontend/src/**/*.test.ts(x)` | Sí |
| Sistema (recorrido) | La SPA en un navegador real contra el sistema desplegado | playwright-core | `frontend/e2e/recorrido.mjs` | No |
| Sistema (despliegue) | Réplicas, límite de tasa, caída de la base, hash, contrato | Bash, curl, Docker | `docker/pruebas/verificar-despliegue.sh` | No |
| Rendimiento | p95 de las consultas con 50 usuarios | k6 | `backend/tests/perf/list-products.js` | No |
| Estáticas | Estilo, formato, dependencias vulnerables, secretos | dotnet format, ESLint, Prettier, npm audit, gitleaks | — | Sí, salvo gitleaks |

No se usa el proveedor InMemory de EF Core: la integración corre contra el mismo motor que el sistema (AD-10).

## 1.3 Entorno de la ejecución

| Elemento | Valor |
|---|---|
| Fecha | 2026-12-13 |
| Código | rama `bloque-10-readme` sobre `240c0ea`; los cambios del bloque 10 (estilos de la SPA y scripts de prueba) estaban sin confirmar. El back no cambió |
| Equipo | Windows 11; 12 CPU lógicas; Docker con 8 GB |
| Versiones | .NET SDK 10.0.405; PostgreSQL 18.7; k6 2.4.0; gitleaks 8.30.1 |
| Datos de sistema y rendimiento | Base vacía en un proyecto de compose desechable; 100.000 productos generados por la propia API |

## 1.4 Criterios

**Entrada:** el código compila sin advertencias y Docker está disponible.

**Salida:** todas las pruebas automatizadas en verde; cada requisito con un caso y un veredicto; cobertura de líneas de Dominio y Aplicación de al menos 70 % (S-08); resultados de rendimiento registrados, cumplan o no.

**Suspensión:** si falla el arranque del sistema, se detienen las pruebas de sistema y rendimiento hasta corregirlo.

## 1.5 Cómo reproducir

Las órdenes están en la sección «Pruebas» del [README](../../README.md).

## 1.6 Riesgos

| Riesgo | Tratamiento |
|---|---|
| Las pruebas de rendimiento comparten equipo con la API y la base | Se declara en el informe; una sola ejecución no se toma como capacidad de producción |
| Las pruebas que dependen del tiempo real pueden fallar por la carga del equipo | La expiración de la caché se prueba con un reloj falso |
| Las pruebas de sistema no corren en el CI | Se ejecutan a mano antes de entregar; registrado como pendiente |

## 1.7 Entregables

Estos cuatro documentos, los scripts de prueba y la ejecución del CI en GitHub Actions.
