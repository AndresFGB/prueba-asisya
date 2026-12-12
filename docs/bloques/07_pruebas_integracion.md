# Bloque 07 — Prueba de integración del flujo principal

> Se usa junto con `00_CONTEXTO.md`. **Implementa solo los requisitos de este bloque.** Prerrequisito: Bloques 03 a 06.

## Valor que entrega

Una prueba automática recorre el flujo completo contra un PostgreSQL real, en local y en el pipeline.

## Requisitos del bloque

R16NF, R12NF, R20NF

## Decisiones ya tomadas

- `WebApplicationFactory` levanta la API y Testcontainers.PostgreSql una base de datos desechable. No se usa el proveedor InMemory de EF Core.
- El flujo: iniciar sesión, crear una categoría, crear un producto y consultarlo.
- Las pruebas unitarias de cada bloque ya deberían existir; aquí se revisa que cada servicio de Aplicación tenga al menos una (R12NF) y que el proyecto corra sin Docker (R20NF).

## Requisitos

### R16NF — Prueba de integración del flujo principal

- **Tipo:** No funcional · **Prioridad:** Alta
- **Descripción:** Debe existir al menos una prueba de integración automatizada que recorra el flujo iniciar sesión, crear categoría, crear producto y consultarlo, contra una base de datos real en contenedor.
- **Razón:** La prueba exige al menos una prueba de integración, con Testcontainers o equivalente (§6). ISO/IEC/IEEE 29119.
- **Criterio de aceptación:** La prueba pasa en el pipeline sin depender de una base de datos instalada en la máquina.

### R12NF — Pruebas unitarias automatizadas

- **Tipo:** No funcional · **Prioridad:** Alta
- **Descripción:** Las reglas del Dominio y los servicios de Aplicación deben tener pruebas unitarias automatizadas, ejecutadas en el pipeline.
- **Razón:** El enunciado exige pruebas unitarias (§6). La cobertura mínima, que es una meta del equipo, se separa en R41NF. ISO/IEC 25010: Mantenibilidad (capacidad de ser probado).
- **Criterio de aceptación:** El pipeline ejecuta las pruebas unitarias en cada push y todas pasan; cada servicio de Aplicación tiene al menos una prueba.

### R20NF — Aislamiento de dependencias en las pruebas unitarias

- **Tipo:** No funcional · **Prioridad:** Alta
- **Descripción:** Las pruebas unitarias deben reemplazar las dependencias externas (base de datos, reloj y generador aleatorio) por dobles de prueba (mocks o stubs).
- **Razón:** El enunciado pide mock de dependencias (§6). Permite probar la lógica sin infraestructura. ISO/IEC 25010: Mantenibilidad (capacidad de ser probado).
- **Criterio de aceptación:** El proyecto de pruebas unitarias se ejecuta completo sin Docker ni base de datos disponibles.

## Terminado cuando

1. Se cumple el criterio de aceptación de cada requisito de este bloque.
2. El código nuevo tiene sus pruebas unitarias, con dobles de prueba en lugar de dependencias externas.
3. Se cumple la definición de terminado de `00_CONTEXTO.md`.
