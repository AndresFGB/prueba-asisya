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

### Requirement: Cobertura mínima de las pruebas unitarias (R41NF)
El pipeline SHALL medir la cobertura de líneas que las pruebas unitarias logran en Dominio y en Aplicación, SHALL publicarla en el resumen de la ejecución y SHALL fallar si alguno de los dos queda por debajo del 70 % (S-08).

#### Scenario: Cobertura suficiente
- **WHEN** Dominio y Aplicación tienen 70 % o más
- **THEN** el reporte muestra ambos porcentajes y el paso termina en verde

#### Scenario: Cobertura insuficiente
- **WHEN** Dominio o Aplicación queda por debajo del 70 %
- **THEN** el paso falla y la ejecución termina en rojo

#### Scenario: Sin medición
- **WHEN** el reporte no contiene alguno de los dos ensamblados
- **THEN** el paso falla
