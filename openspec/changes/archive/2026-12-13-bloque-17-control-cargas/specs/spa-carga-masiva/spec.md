## ADDED Requirements

### Requirement: Lanzar, seguir y controlar cargas (R46F, R47F, R48F)
La pantalla SHALL lanzar generaciones dentro del rango configurado, listar las cargas con estado, avance y errores, actualizar mientras haya alguna en curso y ofrecer solo las acciones válidas; deshacer pide motivo.

#### Scenario: Fuera de rango
- **WHEN** la cantidad supera el máximo
- **THEN** no se envía y se muestra el error

#### Scenario: Avance
- **WHEN** hay una carga en curso
- **THEN** el avance se actualiza sin recargar y la consulta se detiene al terminar

#### Scenario: Acciones por estado
- **WHEN** la carga está Completada o En proceso
- **THEN** muestra solo «Deshacer» o solo «Cancelar»; deshacer sin motivo no se envía
