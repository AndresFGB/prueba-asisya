# proteccion-api Specification

## Purpose

Protege la API por defecto: exige token, limita los orígenes del navegador y evita exponer datos sensibles.

## Requirements

### Requirement: Protección por defecto (R05NF)
Todo endpoint SHALL exigir un token JWT válido salvo los marcados expresamente como anónimos (inicio de sesión, salud, documentación y lectura de productos y categorías).

#### Scenario: Endpoint nuevo sin marcas
- **WHEN** se llama sin token a un endpoint que no declara nada sobre autorización
- **THEN** responde 401 y la operación no se ejecuta

#### Scenario: Token manipulado o vencido
- **WHEN** se llama a un endpoint protegido con un token alterado, firmado con otra clave o vencido
- **THEN** responde 401 y la operación no se ejecuta

#### Scenario: Token válido
- **WHEN** se llama a un endpoint protegido con un token vigente emitido por el sistema
- **THEN** la operación se ejecuta

### Requirement: CORS restringido al origen de la SPA (R37NF)
La API SHALL autorizar llamadas entre orígenes solo desde el origen configurado de la SPA; sin origen configurado MUST NOT autorizar ninguno.

#### Scenario: Origen de la SPA
- **WHEN** llega una petición previa (preflight) desde el origen configurado
- **THEN** la respuesta autoriza ese origen, sin exigir token

#### Scenario: Otro origen
- **WHEN** llega una petición desde un origen distinto
- **THEN** la respuesta no incluye la autorización y el navegador la bloquea

### Requirement: Sin datos sensibles en registros ni errores (R30NF)
Los registros y las respuestas de error MUST NOT contener contraseñas, tokens ni cadenas de conexión; los errores SHALL responderse como Problem Details.

#### Scenario: Registros tras iniciar sesión
- **WHEN** se ejecutan inicios de sesión y llamadas con token
- **THEN** los registros no contienen la contraseña, el token ni la cadena de conexión

#### Scenario: Error interno
- **WHEN** una operación falla con una excepción cuyo mensaje trae un dato sensible
- **THEN** responde 500 con Problem Details sin ese dato

#### Scenario: Sin autorización
- **WHEN** se responde 401
- **THEN** el cuerpo es `application/problem+json`
