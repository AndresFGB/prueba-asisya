# Spec Delta

## ADDED Requirements

### Requirement: Imágenes construidas en el pipeline
El pipeline SHALL construir las imágenes Docker de la API y de la SPA y fallar si alguna no se construye (R21NF).

#### Scenario: Dockerfile roto
- **WHEN** un commit rompe la construcción de una imagen
- **THEN** la ejecución del pipeline termina en rojo
