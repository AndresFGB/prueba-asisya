# Bloque 02 — Integración continua

> Se usa junto con `00_CONTEXTO.md`. **Implementa solo los requisitos de este bloque.** Prerrequisito: Bloque 01.

## Valor que entrega

Cada push compila, prueba y revisa el estilo del back; protege todo lo que se construye después.

## Requisitos del bloque

R17NF, R11NF, R10NF

## Decisiones ya tomadas

- Workflow en `.github/workflows/ci.yml`, en cada push y pull request: restaurar, compilar, `dotnet test`, `dotnet format --verify-no-changes` y `dotnet list package --vulnerable --include-transitive`.
- Las pruebas de integración usan Docker, que está disponible en los runners Linux de GitHub.
- La SPA (compilación, estilo y `npm audit`) se agrega al pipeline en el bloque 08; la construcción de imágenes, en el bloque 09.

## Requisitos

### R17NF — Integración continua

- **Tipo:** No funcional · **Prioridad:** Alta
- **Descripción:** Debe existir un pipeline en `.github/workflows` que, en cada push y pull request, compile y pruebe el back, compile la SPA y verifique el estilo (R11NF, R22NF).
- **Razón:** La prueba exige un pipeline mínimo de GitHub Actions (§7 y notas adicionales). ISO/IEC/IEEE 32675.
- **Criterio de aceptación:** La pestaña Actions del repositorio muestra la ejecución en verde para el último commit.

### R11NF — Estilo de código del back verificable

- **Tipo:** No funcional · **Prioridad:** Alta
- **Descripción:** El código del back debe cumplir las reglas de formato del proyecto, verificadas automáticamente.
- **Razón:** La prueba pide validación de estilo en el pipeline (notas adicionales). ISO/IEC 25010: Mantenibilidad (analizabilidad).
- **Criterio de aceptación:** El comando `dotnet format --verify-no-changes` termina sin diferencias y se ejecuta en el pipeline.

### R10NF — Dependencias sin vulnerabilidades graves

- **Tipo:** No funcional · **Prioridad:** Media
- **Descripción:** Las dependencias del proyecto no deben tener vulnerabilidades conocidas de severidad alta o crítica.
- **Razón:** Base: OWASP Top 10, A06: componentes vulnerables y desactualizados [13]; seguridad de la cadena de suministro, ISO/IEC/IEEE 32675 [8].
- **Criterio de aceptación:** `dotnet list package --vulnerable --include-transitive` y `npm audit` no reportan hallazgos altos ni críticos, y se ejecutan en el pipeline.

## Terminado cuando

1. Se cumple el criterio de aceptación de cada requisito de este bloque.
2. El código nuevo tiene sus pruebas unitarias, con dobles de prueba en lugar de dependencias externas.
3. Se cumple la definición de terminado de `00_CONTEXTO.md`.
