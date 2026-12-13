# spa-carga-masiva Specification

## Purpose

Permitir que el administrador genere productos en masa y siga el avance de la carga hasta que termine.

## Requirements

### Requirement: Generar productos y ver el avance
La SPA SHALL ofrecer una pantalla para generar N productos y mostrar el avance consultando el estado cada pocos segundos hasta que la carga termine (R78F).

#### Scenario: Carga completada
- **WHEN** el administrador genera 100.000 productos
- **THEN** la barra llega a 100 % sin recargar la página y se muestran el estado final y la cantidad insertada

#### Scenario: Carga fallida
- **WHEN** la carga termina Fallida
- **THEN** se muestran el estado y la cantidad insertada, y dejan de hacerse consultas

#### Scenario: Solicitud rechazada
- **WHEN** la cantidad no es válida o la API rechaza la solicitud
- **THEN** se muestra el motivo y no se muestra avance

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

### Requirement: Importar un CSV desde la SPA
La pantalla de cargas SHALL permitir elegir un archivo CSV, subirlo y seguir la carga resultante (R52F).

#### Scenario: CSV válido
- **WHEN** se sube un archivo `.csv` válido
- **THEN** aparece la carga nueva y se muestra su avance

#### Scenario: Otra extensión
- **WHEN** se elige un archivo que no es `.csv`
- **THEN** no se envía y se explica por qué
