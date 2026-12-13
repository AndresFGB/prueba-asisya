## ADDED Requirements

### Requirement: Eventos del control de cargas (R22F, R46NF)
Cancelar, reintentar, deshacer (con motivo) y reanudar una carga SHALL dejar un evento de auditoría cada uno.

#### Scenario: Deshacer
- **WHEN** se deshace una carga con motivo
- **THEN** hay un evento «Deshacer» con el motivo y los conteos
