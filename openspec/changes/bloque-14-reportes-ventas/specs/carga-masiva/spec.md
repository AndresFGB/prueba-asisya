# Spec Delta

## MODIFIED Requirements

### Requirement: Contrato de las cargas masivas (SRS 0.7)
`POST /products/bulk-loads/generate` SHALL recibir `{ "count": N }`. La carga SHALL representarse con `bulkLoadId`, `status`, `source`, `target`, `requested`, `batchSize`, `totalBatches`, `confirmedBatches`, `inserted`, `failed`, `processedBy`, `requestedBy`, `requestedAt`, `startedAt`, `finishedAt` y `errors`, en camelCase. `status` SHALL tomar solo `Pendiente`, `EnProceso`, `Completada` o `Fallida`.

#### Scenario: Forma de la respuesta
- **WHEN** se registra o se consulta una carga
- **THEN** la respuesta tiene exactamente esas propiedades y `status` es uno de los cuatro valores

#### Scenario: Documentación
- **WHEN** se consulta la especificación OpenAPI
- **THEN** documenta los dos endpoints con su cuerpo, sus respuestas 202, 400, 401, 404 y 409, y la marca de token

#### Scenario: Errores por registro
- **WHEN** se consulta una carga con registros fallidos
- **THEN** `errors` trae de cada uno `position`, `batchNumber`, `field`, `code` y `message`, por posición
