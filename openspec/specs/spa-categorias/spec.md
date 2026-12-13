# spa-categorias Specification

## Purpose

Permitir que el administrador cree las categorías y las vea con su imagen antes de registrar o generar productos.

## Requirements

### Requirement: Crear y listar categorías
La SPA SHALL ofrecer una pantalla para crear categorías (nombre, descripción e imagen, con validación) y listarlas con su imagen (R45F).

#### Scenario: Crear SERVIDORES y CLOUD
- **WHEN** el administrador crea las categorías SERVIDORES y CLOUD con su imagen
- **THEN** ambas aparecen en el listado con su imagen y en el selector del formulario de producto

#### Scenario: Datos inválidos
- **WHEN** falta el nombre o la imagen no es una ruta que empiece con «/» ni una URL http o https
- **THEN** no se envía la solicitud y el mensaje aparece junto al campo

#### Scenario: Nombre repetido
- **WHEN** la API responde que la categoría ya existe
- **THEN** se muestra ese mensaje

### Requirement: Editar y eliminar categorías (R79F, R51F)
La pantalla de categorías SHALL permitir editar y eliminar; la eliminación pide motivo.

#### Scenario: Edición
- **WHEN** se guarda una categoría editada
- **THEN** el listado y el selector del formulario de producto muestran el cambio

#### Scenario: Eliminación rechazada
- **WHEN** la API rechaza la eliminación
- **THEN** la pantalla muestra su motivo

#### Scenario: Conflicto de edición
- **WHEN** la API responde 409 por datos desactualizados
- **THEN** se avisa y «Recargar datos» trae los actuales sin sobrescribir
