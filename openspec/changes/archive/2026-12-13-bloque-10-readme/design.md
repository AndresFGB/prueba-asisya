# Design

## Context

Los resultados deben venir de ejecuciones reales. `docs/VERIFICACION_PRUEBAS.md` solo cubre los bloques 01 a 05.

## Decisions

- Cuatro documentos en `docs/pruebas/`, uno por sección de la 29119-3, para poder leerlos por separado.
- La tabla de casos se generó a partir de los reportes TRX, Vitest y los registros de los scripts: una prueba citada que no exista o no pase detiene la generación.
- Las pruebas de sistema quedan como scripts del repositorio, fuera del CI: necesitan el sistema desplegado y detienen la base.

## Risks / Trade-offs

Las cifras envejecen con el código → cada documento declara fecha y commit.
