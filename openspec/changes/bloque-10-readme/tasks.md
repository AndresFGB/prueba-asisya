# Tasks

## 1. Evidencia

- [x] 1.1 `frontend/vite.config.ts`, `package.json`: cobertura de la SPA con `npm run coverage` (S-08)
- [x] 1.2 `frontend/e2e/recorrido.mjs`: recorrido repetible, 18 comprobaciones en verde (R14F–R21F, R43F–R45F, R78F)
- [x] 1.3 `docker/pruebas/verificar-despliegue.sh`: réplicas, límite, caída de la base, hash y contrato en verde (R03NF, R04NF, R09NF, R32NF, R40NF)
- [x] 1.4 Ejecutar pruebas, cobertura, k6 y análisis de secretos sobre el código actual (R02NF, R08NF, R39NF)

## 2. Documentación de pruebas

- [x] 2.1 `docs/pruebas/01-plan-de-pruebas.md` y `02-especificacion-diseno.md`: plan y técnicas 29119-4
- [x] 2.2 `docs/pruebas/03-casos-de-prueba.md`: un caso por cada uno de los 73 requisitos (R19NF)
- [x] 2.3 `docs/pruebas/04-informe-finalizacion.md`: resultados, cobertura, k6 y pendientes

## 3. README

- [x] 3.1 `README.md`: contenido de `docs/bloques/10_readme.md`, equivalencia de rutas y enlace a las pruebas (R19NF, R40F)
- [x] 3.2 Probar las órdenes del README desde una copia limpia y corregir las que fallen (R19NF)
