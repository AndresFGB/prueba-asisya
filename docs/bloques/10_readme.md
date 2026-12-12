# Bloque 10 — README

> Se usa junto con `00_CONTEXTO.md`. **Implementa solo los requisitos de este bloque.** Prerrequisito: Todos los anteriores.

## Valor que entrega

Cualquier persona clona, levanta, prueba y entiende la solución, incluida la estrategia de escalado en la nube.

## Requisitos del bloque

R19NF

## Decisiones ya tomadas

- Qué es y qué incluye la entrega 1; requisitos previos; cómo clonar y levantar con un comando; variables de entorno a partir de `.env.example`.
- Cómo ejecutar las pruebas; cómo escalar en local y comprobar qué réplica responde.
- Estrategia de escalado horizontal en la nube (descrita, no implementada) y decisiones de arquitectura con su porqué.
- Enlace al SRS y a la especificación de la entrega 1.

## Requisitos

### R19NF — Repositorio público y README

- **Tipo:** No funcional · **Prioridad:** Alta
- **Descripción:** El código debe estar en un repositorio público de GitHub con un README que explique cómo clonar, construir y ejecutar, y que documente las decisiones arquitectónicas y el escalado horizontal en la nube.
- **Razón:** La prueba exige entrega en repositorio público e instrucciones claras (§1, §4 y §8). ISO/IEC/IEEE 42010.
- **Criterio de aceptación:** Una persona ajena al proyecto logra ejecutar el sistema siguiendo solo el README.

## Terminado cuando

1. Se cumple el criterio de aceptación de cada requisito de este bloque.
2. El código nuevo tiene sus pruebas unitarias, con dobles de prueba en lugar de dependencias externas.
3. Se cumple la definición de terminado de `00_CONTEXTO.md`.
