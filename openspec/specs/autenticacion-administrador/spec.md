# autenticacion-administrador Specification

## Purpose

Permite al administrador, único usuario del sistema, autenticarse con usuario y contraseña y obtener un token JWT con expiración.

## Requirements

### Requirement: Datos del administrador (R06I)
La base de datos SHALL tener una tabla de usuarios con identificador entero generado, nombre de usuario obligatorio y único de hasta 50 caracteres y hash de contraseña obligatorio.

#### Scenario: Nombre de usuario duplicado
- **WHEN** se inserta un usuario con un nombre ya existente
- **THEN** la base de datos rechaza la fila

### Requirement: Siembra del administrador (R06I)
Al arrancar, el sistema SHALL crear el administrador con las credenciales configuradas si no existe ningún usuario, y MUST NOT crear otro ni modificar el existente si ya hay uno.

#### Scenario: Primer arranque
- **WHEN** el sistema arranca con la tabla de usuarios vacía
- **THEN** queda exactamente un usuario

#### Scenario: Arranques posteriores
- **WHEN** el sistema arranca de nuevo, incluso con otras credenciales configuradas
- **THEN** sigue existiendo exactamente el mismo usuario

### Requirement: Contraseña almacenada con hash (R09NF)
La contraseña SHALL guardarse solo como hash con sal de un algoritmo adecuado y MUST NOT guardarse ni compararse en texto claro.

#### Scenario: Contenido de la columna
- **WHEN** se inspecciona el usuario sembrado
- **THEN** la columna de contraseña no contiene la contraseña y el hash la verifica

### Requirement: Inicio de sesión (R01F)
`POST /api/auth/login` SHALL ser público y, con credenciales válidas, responder 200 con un token JWT firmado que expira según la configuración (60 minutos por defecto) y que el sistema acepta.

#### Scenario: Credenciales válidas
- **WHEN** se envían el usuario y la contraseña correctos
- **THEN** responde 200 con el token y su fecha de expiración

#### Scenario: Credenciales inválidas
- **WHEN** el usuario no existe o la contraseña es incorrecta
- **THEN** responde 401 con el mismo mensaje en ambos casos, sin token

#### Scenario: Petición inválida
- **WHEN** falta el usuario o la contraseña, o exceden su longitud máxima (50 y 128)
- **THEN** responde 400 con Problem Details
