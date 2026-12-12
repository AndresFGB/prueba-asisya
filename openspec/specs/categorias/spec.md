# categorias Specification

## Purpose

Permite al administrador crear las categorías del catálogo y a cualquier cliente consultarlas con su imagen.

## Requirements

### Requirement: Crear categorías (R02F, R40F)
El sistema SHALL crear una categoría con nombre (obligatorio, hasta 15 caracteres), descripción e imagen opcionales mediante `POST /categories` con token. `POST /Category` MUST responder igual.

#### Scenario: Solicitud válida
- **WHEN** se envía un nombre nuevo con token, por cualquiera de las dos rutas
- **THEN** responde 201 con la categoría creada y su identificador

#### Scenario: Nombre repetido
- **WHEN** se envía un nombre que ya existe
- **THEN** responde 409 y no se crea

#### Scenario: Nombre vacío o demasiado largo
- **WHEN** el nombre falta, está en blanco o pasa de 15 caracteres
- **THEN** responde 400 indicando el campo

#### Scenario: Sin token
- **WHEN** se envía sin token
- **THEN** responde 401 y no se crea

### Requirement: Formato de la imagen (S-04)
La imagen SHALL ser una ruta relativa que empieza con `/` o una URL `http` o `https`, de hasta 500 caracteres.

#### Scenario: Formatos aceptados
- **WHEN** la imagen es `/img/categorias/servidores.webp` o `https://ejemplo.test/cloud.png`
- **THEN** la categoría se crea con esa imagen

#### Scenario: Otro formato
- **WHEN** la imagen es `img/x.png`, `ftp://x`, `javascript:alert(1)`, `//otro.host/x` o texto vacío
- **THEN** responde 400 indicando el campo

### Requirement: Listar categorías (R03F)
El sistema SHALL devolver todas las categorías, sin exigir token, mediante `GET /categories`, con identificador, nombre, descripción e imagen.

#### Scenario: Categorías del enunciado
- **GIVEN** creadas SERVIDORES y CLOUD
- **WHEN** se consulta sin token
- **THEN** responde 200 con ambas y sus cuatro datos
