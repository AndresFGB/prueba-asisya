## ADDED Requirements

### Requirement: Datos del cliente (R12I)
La base de datos SHALL tener una tabla de clientes con todas las columnas de ED-08, identificador generado, solo el nombre de la empresa obligatorio e índices sobre ciudad, nombre de la empresa, código postal y región.

#### Scenario: Columnas del cliente
- **WHEN** se inspecciona el esquema tras las migraciones
- **THEN** la tabla tiene las columnas, longitudes, nulabilidad e índices indicados

### Requirement: Datos del empleado y su jerarquía (R13I)
La base de datos SHALL tener una tabla de empleados con todas las columnas de ED-09, apellidos y nombres obligatorios, el jefe como llave foránea opcional a la misma tabla e índices sobre apellidos y código postal, y SHALL sembrar un jefe y al menos tres vendedores.

#### Scenario: Primer arranque
- **WHEN** se aplican las migraciones a una base vacía
- **THEN** existen el jefe y los vendedores, y cada vendedor referencia al jefe

### Requirement: Datos de la transportadora (R14I)
La base de datos SHALL tener una tabla de transportadoras con identificador, nombre obligatorio y teléfono, y SHALL sembrar al menos tres con nombres ficticios.

#### Scenario: Primer arranque
- **WHEN** se aplican las migraciones a una base vacía
- **THEN** existen al menos tres transportadoras
