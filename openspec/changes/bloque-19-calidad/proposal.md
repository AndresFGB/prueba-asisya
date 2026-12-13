# Proposal

## Why

R41NF exige que las pruebas unitarias cubran al menos el 70 % de las líneas de Dominio y Aplicación y que el reporte del pipeline lo muestre; hoy el CI no mide cobertura. Además, `docs/pruebas` deja dos pruebas débiles: la del hash solo descarta el texto claro (R09NF) y la de la caché espera tiempo real (R36NF).

## What Changes

- El pipeline mide la cobertura de las pruebas unitarias, la publica en el resumen de la ejecución y falla bajo el 70 % en Dominio o Aplicación.
- La prueba del hash comprueba sal, verificación y que el valor no sea la contraseña codificada.
- La expiración de la caché se prueba con un reloj falso.
- `docs/pruebas` y el README reflejan lo anterior.
- No cambia el código de producción. R15F no se toca (el enunciado exige `localStorage`).

## Capabilities

### New Capabilities

### Modified Capabilities
- `pruebas-automatizadas`: cobertura mínima exigida en el pipeline (R41NF).

## Impact

`.github/workflows/ci.yml`, `.github/scripts/check_coverage.py` (nuevo), `backend/tests/Catalog.IntegrationTests`, `docs/pruebas`, `README.md`. Sin dependencias nuevas.
