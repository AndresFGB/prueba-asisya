# Bloque 03 — Seguridad: inicio de sesión y protección de la API

> Se usa junto con `00_CONTEXTO.md`. **Implementa solo los requisitos de este bloque.** Prerrequisito: Bloque 01.

## Valor que entrega

El administrador inicia sesión y toda operación que modifica datos nace protegida.

## Requisitos del bloque

R01F, R06I, R05NF, R08NF, R09NF, R30NF, R37NF

## Decisiones ya tomadas

- La clave de firma del JWT, el usuario y la contraseña del administrador llegan por variables de entorno (R08NF). En el repositorio solo va un `.env.example` sin valores reales.
- El administrador se crea si no existe; nunca se guarda su contraseña en texto claro (R09NF).
- Protección por defecto: una política que exige token para todo, y acceso anónimo explícito solo en inicio de sesión, salud, documentación y lectura de productos y categorías (R05NF). Así, un endpoint nuevo nace protegido.
- Ni los registros ni las respuestas de error contienen contraseñas, tokens ni cadenas de conexión (R30NF).

## Modelo de datos

### ED-03 — Usuario (administrador)

Persona autorizada a operar el sistema. Existe para autenticar y emitir el token JWT.

| Atributo | Tipo | Descripción |
|---|---|---|
| UserId | int | Identificador único, generado por la base de datos. |
| UserName | string | Nombre de usuario único; obligatorio, hasta 50 caracteres. |
| PasswordHash | string | Hash con sal de la contraseña; nunca la contraseña en claro. |

## Endpoints

Base: `/api`. **Público** = sin token; **Token** = exige JWT.

| Método | Ruta | Acceso | Requisitos |
|---|---|---|---|
| POST | /auth/login | Público | R01F, R23F |

## Requisitos

### R01F — Autenticar al administrador

- **Tipo:** Funcional · **Prioridad:** Alta
- **Descripción:** El sistema debe permitir que el administrador se autentique enviando usuario y contraseña (`POST /auth/login`) y debe responder con un token JWT que tenga tiempo de expiración.
- **Razón:** La prueba exige autenticación basada en JWT (§5) y el front debe obtener el token desde la API.
- **Criterio de aceptación:** Con credenciales válidas responde 200 y un token firmado que el sistema acepta; con credenciales inválidas responde 401 sin entregar token.

### R06I — Datos del usuario administrador

- **Tipo:** Información · **Prioridad:** Alta
- **Descripción:** El sistema debe almacenar el usuario administrador con identificador, nombre de usuario único y hash de contraseña (atributos en ED-03).
- **Razón:** Necesario para el login con JWT (§5); no se gestionan usuarios adicionales en esta versión.
- **Criterio de aceptación:** Tras el primer arranque existe exactamente un usuario administrador con nombre de usuario único.

### R05NF — Protección de las operaciones críticas

- **Tipo:** No funcional · **Prioridad:** Alta
- **Descripción:** Todas las operaciones, excepto el inicio de sesión, la salud, la documentación y la lectura de productos y categorías, deben exigir un token JWT válido: escrituras, cargas, exportación y auditoría.
- **Razón:** El enunciado exige asegurar los endpoints críticos con JWT (§5). Base: OWASP Top 10, A01: control de acceso roto [13]. ISO/IEC 25010: Seguridad.
- **Criterio de aceptación:** Sin token, con token manipulado o con token vencido, cada operación protegida responde 401 y no modifica datos.

### R08NF — Secretos fuera del repositorio

- **Tipo:** No funcional · **Prioridad:** Alta
- **Descripción:** La clave de firma del JWT, las credenciales y las cadenas de conexión deben leerse de variables de entorno (en desarrollo, también de User Secrets, que quedan fuera del repositorio) y no guardarse en el repositorio.
- **Razón:** El repositorio será público (§8). Base: CWE-798, uso de credenciales embebidas [14]. ISO/IEC 25010: Seguridad (confidencialidad).
- **Criterio de aceptación:** Un análisis de secretos sobre el repositorio no reporta hallazgos y los archivos de ejemplo usan valores ficticios.

### R09NF — Contraseñas almacenadas con hash

- **Tipo:** No funcional · **Prioridad:** Alta
- **Descripción:** Las contraseñas deben almacenarse solo como hash con sal, mediante un algoritmo adecuado (por ejemplo PBKDF2 o bcrypt), nunca en texto claro.
- **Razón:** Base: OWASP Top 10, A02: fallas criptográficas [13]. ISO/IEC 25010: Seguridad (confidencialidad).
- **Criterio de aceptación:** La columna de contraseña de la tabla de usuarios contiene solo hashes, y el código no compara contraseñas en texto claro.

### R30NF — Registros sin datos sensibles

- **Tipo:** No funcional · **Prioridad:** Alta
- **Descripción:** Los registros de la aplicación, y los eventos de auditoría cuando existan, no deben contener contraseñas, tokens ni cadenas de conexión.
- **Razón:** Base: OWASP Top 10, A09 [13]. ISO/IEC 25010: Seguridad (confidencialidad).
- **Criterio de aceptación:** Tras ejecutar la batería de pruebas, buscar la contraseña y el token de prueba en los registros de la aplicación (y en la tabla de auditoría, cuando exista) no da resultados.

### R37NF — CORS restringido al origen de la SPA

- **Tipo:** No funcional · **Prioridad:** Alta
- **Descripción:** La API debe aceptar llamadas desde el navegador solo cuando provienen del origen configurado de la SPA.
- **Razón:** La SPA y la API corren en orígenes distintos: sin CORS el navegador bloquea las llamadas, y con CORS abierto cualquier sitio podría usar la API. Base: OWASP Top 10, A05: configuración de seguridad incorrecta [13].
- **Criterio de aceptación:** Una llamada desde el origen de la SPA funciona; una desde otro origen es bloqueada por el navegador.

## Terminado cuando

1. Se cumple el criterio de aceptación de cada requisito de este bloque.
2. El código nuevo tiene sus pruebas unitarias, con dobles de prueba en lugar de dependencias externas.
3. Se cumple la definición de terminado de `00_CONTEXTO.md`.
