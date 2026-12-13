# Spec Delta

## ADDED Requirements

### Requirement: Datos del evento de auditoría (R07I)
La base SHALL guardar los atributos de ED-04, la fecha en UTC y los valores anteriores y nuevos como JSON.

#### Scenario: Esquema
- **WHEN** se inspecciona la base
- **THEN** existen las columnas de ED-04 con los valores en JSON

### Requirement: Autoría del producto (R08I)
Cada producto SHALL guardar creador y fecha, último modificador y fecha, posición en su carga y versión. La posición MUST ser única dentro de la carga.

#### Scenario: Carga
- **WHEN** termina una carga
- **THEN** todos sus productos tienen creador, fecha y una posición única
