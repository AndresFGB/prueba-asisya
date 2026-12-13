# spa-productos Specification

## Purpose

Permitir que el administrador consulte, cree y edite productos desde el navegador con los datos y las reglas de la API.

## Requirements

### Requirement: Listado con búsqueda, filtros, orden y paginación
La SPA SHALL mostrar el listado paginado de productos y permitir buscar, filtrar por categoría y rango de precio, ordenar y cambiar de página, mostrando lo que devuelve la API (R18F).

#### Scenario: Cambiar un criterio
- **WHEN** el administrador cambia la búsqueda, un filtro o el orden
- **THEN** la tabla se actualiza con los resultados de la API desde la primera página

#### Scenario: Paginar
- **WHEN** el administrador pasa a otra página
- **THEN** se muestran los productos de esa página con los mismos criterios

#### Scenario: Error de la consulta
- **WHEN** la API rechaza los criterios o no responde
- **THEN** se muestra un mensaje de error

### Requirement: Creación de productos validada
La SPA SHALL ofrecer un formulario de creación que exija nombre y categoría, rechace precio y existencias negativos, y no envíe la solicitud mientras haya campos inválidos (R19F).

#### Scenario: Campos inválidos
- **WHEN** se envía el formulario sin nombre, sin categoría o con un valor negativo
- **THEN** no se envía la solicitud y el mensaje aparece junto al campo

#### Scenario: Producto válido
- **WHEN** se envía un producto válido
- **THEN** el producto se crea y aparece en el listado

### Requirement: Edición de productos validada
La SPA SHALL ofrecer un formulario de edición que cargue los datos actuales del producto y aplique las mismas validaciones que el de creación (R20F).

#### Scenario: Cargar y guardar
- **WHEN** el administrador edita un producto y guarda datos válidos
- **THEN** el formulario partió de los datos actuales y el listado muestra los cambios

#### Scenario: Datos inválidos
- **WHEN** el administrador deja un campo inválido
- **THEN** no se envía la solicitud y el mensaje aparece junto al campo

### Requirement: La edición conserva el proveedor (R57F)
La SPA SHALL enviar al guardar un producto el proveedor que ya tenía.

#### Scenario: Editar un producto con proveedor
- **WHEN** se edita y guarda un producto que tiene proveedor
- **THEN** el producto conserva el mismo proveedor

### Requirement: Selector de proveedor (R74F)
El formulario de producto SHALL permitir elegir un proveedor, o ninguno.

#### Scenario: Asignar
- **WHEN** se elige un proveedor y se guarda
- **THEN** al volver a abrir el producto aparece ese proveedor

### Requirement: Eliminar un producto con motivo (R49F)
El listado SHALL permitir eliminar un producto pidiendo confirmación y motivo.

#### Scenario: Sin motivo
- **WHEN** se confirma sin escribir el motivo
- **THEN** no se envía la solicitud y se muestra el error

#### Scenario: Con motivo
- **WHEN** se confirma con motivo
- **THEN** el producto desaparece del listado

### Requirement: Aviso de conflicto de edición (R51F)
Si al guardar la API responde 409 por datos desactualizados, la SPA SHALL avisarlo y ofrecer recargar los datos actuales.

#### Scenario: Modificado en otra pestaña
- **WHEN** se guarda un producto que cambió desde que se abrió
- **THEN** se muestra el aviso, no se sobrescribe y «Recargar datos» llena el formulario con lo actual

### Requirement: Descargar la exportación
El listado SHALL ofrecer un botón que descargue el CSV de los productos con los filtros aplicados (R53F).

#### Scenario: Filtro SERVIDORES
- **WHEN** se filtra por SERVIDORES y se pulsa «Exportar CSV»
- **THEN** se descarga un archivo pedido con ese filtro, sin la página
