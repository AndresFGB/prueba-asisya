# Design

## Context

`coverlet.collector` ya está en los proyectos de prueba. Con solo las unitarias, Aplicación mide cerca de 94 % y Dominio cerca de 90 %: no hacen falta pruebas nuevas para llegar a la meta. `Catalog.UnitTests` solo puede referenciar Application y Domain.

## Goals / Non-Goals

**Goals:** exigir R41NF en el CI; cerrar los pendientes del hash y de la caché.

**Non-Goals:** cobertura de Api, Infrastructure o SPA; los demás pendientes de `docs/pruebas`; cambios de producción.

## Decisions

- **Script propio** `.github/scripts/check_coverage.py` sobre el XML Cobertura, como `check_vulnerable.py`. Alternativa descartada: el umbral de `coverlet.msbuild`, que agrega un paquete.
- **Solo unitarias** en la medición: R41NF habla de ellas; sumar las de integración inflaría la cifra.
- **Umbral como argumento** del script en `ci.yml` (S-08: se ajusta en el pipeline).
- **Pruebas del hash y de la caché en `Catalog.IntegrationTests`**: usan clases de Api e Infrastructure, fuera del alcance de las unitarias.
- **Reloj falso con `MemoryCacheOptions.Clock`**, configurado solo en la prueba. Alternativa descartada: inyectar `TimeProvider` en `MemoryCatalogCache`, porque quien expira las entradas es `MemoryCache`.

## Risks / Trade-offs

- [La cifra del CI (Release) difiere de la local] → el margen sobre el 70 % es amplio.
