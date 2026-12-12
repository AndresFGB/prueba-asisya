# Spec Delta

## MODIFIED Requirements

### Requirement: Secretos fuera del repositorio (R08NF)
La cadena de conexión, la clave de firma del JWT, las credenciales del administrador y cualquier otra credencial SHALL leerse de variables de entorno y, en desarrollo, también de User Secrets; MUST NOT estar en archivos versionados con valores reales. El repositorio SHALL incluir un archivo de ejemplo de variables de entorno sin valores reales.

#### Scenario: Repositorio sin secretos
- **WHEN** se revisan los archivos de configuración versionados
- **THEN** ninguno contiene una contraseña o cadena de conexión real, y existe un archivo de ejemplo que lista las variables necesarias

#### Scenario: Cadena por variable de entorno
- **GIVEN** la variable de entorno de la cadena de conexión definida
- **WHEN** el sistema arranca en cualquier entorno
- **THEN** usa esa cadena de conexión

#### Scenario: Cadena por User Secrets en desarrollo
- **GIVEN** el entorno de desarrollo, sin la variable de entorno y con la cadena guardada en User Secrets
- **WHEN** el sistema arranca
- **THEN** usa la cadena de User Secrets, y la variable de entorno prevalece si ambas existen

#### Scenario: Sin cadena de conexión
- **GIVEN** que ni la variable de entorno ni User Secrets definen la cadena
- **WHEN** el sistema arranca
- **THEN** el arranque falla con un mensaje que nombra la variable esperada

#### Scenario: Sin clave de firma o credenciales
- **WHEN** el sistema arranca sin la clave de firma, con una de menos de 32 bytes o sin las credenciales del administrador
- **THEN** el arranque falla nombrando el parámetro, sin mostrar su valor

## ADDED Requirements

### Requirement: Origen de la SPA configurable (R37NF)
El sistema SHALL leer de la configuración el origen de la SPA y MUST NOT arrancar si no es un origen `http` o `https` sin ruta.

#### Scenario: Comodín u origen mal formado
- **WHEN** el origen configurado es `*` o incluye una ruta
- **THEN** el arranque falla nombrando el parámetro
