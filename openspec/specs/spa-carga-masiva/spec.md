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
