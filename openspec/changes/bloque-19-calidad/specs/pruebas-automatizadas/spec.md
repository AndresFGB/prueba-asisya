# Spec Delta

## ADDED Requirements

### Requirement: Cobertura mínima de las pruebas unitarias (R41NF)
El pipeline SHALL medir la cobertura de líneas que las pruebas unitarias logran en Dominio y en Aplicación, SHALL publicarla en el resumen de la ejecución y SHALL fallar si alguno de los dos queda por debajo del 70 % (S-08).

#### Scenario: Cobertura suficiente
- **WHEN** Dominio y Aplicación tienen 70 % o más
- **THEN** el reporte muestra ambos porcentajes y el paso termina en verde

#### Scenario: Cobertura insuficiente
- **WHEN** Dominio o Aplicación queda por debajo del 70 %
- **THEN** el paso falla y la ejecución termina en rojo

#### Scenario: Sin medición
- **WHEN** el reporte no contiene alguno de los dos ensamblados
- **THEN** el paso falla
