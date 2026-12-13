# auditoria Specification

## Purpose

Deja constancia inalterable de quién hizo qué, cuándo, desde dónde y por qué, y permite consultarla.

## Requirements

### Requirement: Un evento por operación de escritura (R22F)
Crear, actualizar y eliminar productos, crear categorías y lanzar cargas SHALL dejar exactamente un evento con usuario, acción, entidad e identificador, fecha UTC, IP, cliente, correlación, réplica y resultado.

#### Scenario: Cada operación
- **WHEN** se ejecuta cada una de esas operaciones
- **THEN** existe un evento con todos esos datos

#### Scenario: Carga masiva
- **WHEN** termina una carga de N productos
- **THEN** hay un solo evento de la carga y ninguno por producto

### Requirement: Inicios de sesión (R23F)
Cada intento de inicio de sesión SHALL dejar un evento con el usuario usado y el resultado. Ningún evento MUST contener la contraseña.

#### Scenario: Éxito y fallo
- **WHEN** hay un inicio fallido y uno exitoso
- **THEN** hay dos eventos con resultado distinto, el fallido sin identificador de usuario

### Requirement: Valores y motivo (R24F, R25F, R26F)
El evento de actualizar un producto SHALL guardar los valores anteriores y nuevos; el de eliminar, los anteriores. El motivo enviado SHALL quedar en el evento.

#### Scenario: Cambio de precio
- **WHEN** el precio pasa de 100 a 150
- **THEN** el evento muestra 100 como anterior y 150 como nuevo

### Requirement: Atomicidad (R29NF)
La operación exitosa y su evento SHALL confirmarse en la misma transacción. Si falla, MUST revertirse y el evento de fallo SHALL guardarse aparte.

#### Scenario: Error tras escribir
- **WHEN** ocurre un error después de escribir un producto
- **THEN** no queda el producto ni un evento de éxito, y sí un evento de fallo

### Requirement: Registro inalterable (R28NF)
El usuario de base de datos de la API MUST NOT poder modificar ni borrar eventos.

#### Scenario: Intento de alteración
- **WHEN** ese usuario ejecuta `UPDATE` o `DELETE` sobre la auditoría
- **THEN** la base de datos lo rechaza

### Requirement: Consultar la auditoría (R27F)
`GET /audit`, con token, SHALL devolver los eventos del más reciente al más antiguo, paginados, con filtros `action`, `entityType`, `from` y `to`.

#### Scenario: Filtro por acción y fecha
- **WHEN** se filtra por `Eliminar` y la fecha de hoy
- **THEN** solo vienen esos eventos

#### Scenario: Sin token o filtro inválido
- **WHEN** falta el token, o la acción no existe o el rango está invertido
- **THEN** responde 401 o 400

### Requirement: Eventos del control de cargas (R22F, R46NF)
Cancelar, reintentar, deshacer (con motivo) y reanudar una carga SHALL dejar un evento de auditoría cada uno.

#### Scenario: Deshacer
- **WHEN** se deshace una carga con motivo
- **THEN** hay un evento «Deshacer» con el motivo y los conteos
