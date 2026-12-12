# robustez-api Specification

## Purpose

Garantiza que una entrada inválida se rechace con un error claro y uniforme, sin provocar fallos internos.

## Requirements

### Requirement: Entradas inválidas sin error 500 (R31NF)
La API SHALL responder con un código 4xx que indique el problema ante cualquier entrada inválida o mal formada, y MUST NOT responder 500.

#### Scenario: Cuerpo mal formado
- **WHEN** el cuerpo es JSON inválido, está vacío, es `null` o trae un tipo erróneo
- **THEN** responde 400

#### Scenario: Valores límite
- **WHEN** llega un número fuera de rango, un texto excesivo o un texto con el carácter nulo, incluido el inicio de sesión
- **THEN** responde 400

#### Scenario: Identificadores extraños
- **WHEN** el identificador de la ruta es negativo o no es un entero
- **THEN** responde 404 o 400 respectivamente

#### Scenario: Tipo de contenido no admitido
- **WHEN** el cuerpo no se envía como JSON
- **THEN** responde 415

### Requirement: Errores en formato estándar (R38NF)
Las respuestas de error SHALL usar Problem Details (`application/problem+json`), con el detalle de cada campo inválido cuando aplique.

#### Scenario: Códigos de la batería
- **WHEN** la API responde 400, 401, 404, 409 o 503
- **THEN** el tipo de contenido es `application/problem+json`
