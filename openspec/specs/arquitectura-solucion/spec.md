# arquitectura-solucion Specification

## Purpose

Define la estructura de la solución del back: capas de arquitectura limpia, el sentido permitido de sus dependencias y las tecnologías obligatorias que exige el enunciado.

## Requirements

### Requirement: Dependencias hacia el dominio (R13NF)
La solución SHALL organizarse en un proyecto por capa (Dominio, Aplicación, Infraestructura, Api, pruebas unitarias y pruebas de integración). Dominio MUST NOT referenciar ningún otro proyecto; Aplicación SHALL referenciar solo a Dominio; Infraestructura solo a Aplicación y Dominio; Api solo a Aplicación e Infraestructura; pruebas unitarias solo a Aplicación y Dominio; pruebas de integración solo a Api.

#### Scenario: Referencias conformes
- **WHEN** se revisan las referencias entre proyectos de la solución
- **THEN** cada proyecto referencia únicamente los proyectos permitidos por la tabla de capas

#### Scenario: Prueba de arquitectura detecta una dependencia hacia afuera
- **GIVEN** que Dominio o Aplicación referencia un proyecto o ensamblado no permitido
- **WHEN** se ejecuta la suite de pruebas
- **THEN** la prueba de arquitectura falla e identifica la dependencia prohibida

### Requirement: Dominio sin dependencias de persistencia
Las entidades del Dominio MUST NOT depender del framework de persistencia ni llevar sus atributos; el mapeo a la base de datos SHALL definirse en la capa de Infraestructura.

#### Scenario: Dominio independiente del ORM
- **WHEN** se inspeccionan las dependencias del ensamblado de Dominio
- **THEN** no aparece ningún paquete ni espacio de nombres del framework de persistencia

### Requirement: Tecnologías obligatorias (R18NF)
El back SHALL desarrollarse en C# sobre .NET 10 (cumple ".NET 7 o superior"), con PostgreSQL como base de datos, y la versión del SDK SHALL quedar fijada en el repositorio para que cualquier equipo compile con la misma línea de versiones.

#### Scenario: Marco de destino
- **WHEN** se leen los archivos de proyecto de la solución
- **THEN** todos declaran `net10.0` como marco de destino

#### Scenario: SDK fijado
- **GIVEN** un equipo con varios SDK instalados, incluido uno de versión mayor 11
- **WHEN** se compila la solución desde la raíz del repositorio
- **THEN** se usa un SDK de la línea 10

#### Scenario: Base de datos PostgreSQL
- **WHEN** se revisa la cadena de conexión configurada y el proveedor de datos registrado
- **THEN** ambos corresponden a PostgreSQL

### Requirement: Pruebas unitarias sin dependencias externas (R20NF)
Las pruebas unitarias SHALL ejecutarse sin Docker, base de datos ni red; las que necesitan PostgreSQL real SHALL vivir solo en el proyecto de pruebas de integración.

#### Scenario: Unitarias sin Docker
- **GIVEN** un equipo con Docker detenido
- **WHEN** se ejecutan solo las pruebas unitarias
- **THEN** todas pasan

### Requirement: Compilación limpia
La solución SHALL compilar sin errores ni advertencias y su estilo SHALL verificarse contra las reglas versionadas en el repositorio.

#### Scenario: Compilación y estilo
- **WHEN** se ejecutan `dotnet build`, `dotnet test` y `dotnet format --verify-no-changes` desde la raíz
- **THEN** los tres terminan con éxito
