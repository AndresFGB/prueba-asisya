# documentacion-proyecto Specification

## Purpose

Documentar cómo ejecutar el sistema y con qué evidencia se verificó la entrega 1 (R19NF).

## Requirements

### Requirement: README suficiente para ejecutar el sistema
El README SHALL permitir ejecutar, escalar y probar el sistema sin otra fuente, e incluir la tabla de equivalencias de las rutas del enunciado, las decisiones de arquitectura y la estrategia de escalado en la nube (R19NF, R40F).

#### Scenario: Persona ajena al proyecto
- **WHEN** clona el repositorio y sigue el README
- **THEN** la SPA y la documentación de la API responden

### Requirement: Casos de prueba trazables a los requisitos
La documentación de pruebas SHALL tener un caso por cada requisito de la entrega 1, con esperado, obtenido, veredicto y prueba, sin resultados que no provengan de una ejecución (R19NF).

#### Scenario: Requisito sin verificar
- **WHEN** un requisito no se pudo comprobar
- **THEN** su caso lo declara como no verificado o parcial y el informe lo lista como pendiente
