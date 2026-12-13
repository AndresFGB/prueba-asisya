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
