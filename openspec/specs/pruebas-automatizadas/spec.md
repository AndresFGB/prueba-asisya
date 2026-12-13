# pruebas-automatizadas Specification

## Purpose

Garantiza que el flujo principal del sistema y los servicios de Aplicación se comprueban de forma automática, en local y en el pipeline.

## Requirements

### Requirement: Prueba del flujo principal (R16NF)
SHALL existir una prueba de integración automatizada que, por HTTP y contra un PostgreSQL desechable en contenedor, inicie sesión, cree una categoría, cree un producto y lo consulte. La prueba MUST NOT depender de una base de datos instalada en la máquina.

#### Scenario: Flujo completo
- **WHEN** se ejecutan las pruebas de integración con Docker disponible
- **THEN** la prueba del flujo obtiene un token, crea la categoría y el producto, y la consulta del producto sin token devuelve sus datos con el nombre y la imagen de la categoría

### Requirement: Cada servicio de Aplicación tiene pruebas (R12NF)
Cada servicio de la capa de Aplicación (clases cuyo nombre termina en Service, Seeder, Processor o Generator) SHALL tener una clase de pruebas unitarias propia, `<Nombre>Tests`, con al menos un caso.

#### Scenario: Servicio sin pruebas
- **WHEN** existe un servicio sin su clase de pruebas y se ejecutan las pruebas unitarias
- **THEN** la ejecución falla y nombra el servicio

#### Scenario: En cada push
- **WHEN** se sube un cambio al repositorio
- **THEN** el pipeline ejecuta las pruebas unitarias
