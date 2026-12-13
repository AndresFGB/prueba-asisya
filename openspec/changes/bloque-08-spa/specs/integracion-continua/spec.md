# Spec Delta

## ADDED Requirements

### Requirement: SPA verificada en el pipeline
El pipeline SHALL compilar la SPA, verificar su estilo, ejecutar sus pruebas y ejecutar `npm audit`, y fallar si alguno de esos pasos falla o si hay vulnerabilidades altas o críticas (R17NF, R22NF).

#### Scenario: SPA sana
- **WHEN** se hace push de una SPA que compila, pasa sus pruebas y cumple el estilo
- **THEN** el trabajo de la SPA termina en verde

#### Scenario: Error de estilo
- **WHEN** un commit introduce un error de ESLint
- **THEN** la ejecución del pipeline termina en rojo
