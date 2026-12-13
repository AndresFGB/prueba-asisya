## 1. Versión en productos (R39F)

- [x] 1.1 `ProductConfiguration.cs`, `Product`: token de concurrencia en `Version`; migración `AddConcurrencyTokens`. Criterio: el UPDATE compara `xmin`. (R39F)
- [x] 1.2 `Application/Common/SaveStatus.cs`, `IProductRepository.cs`, `ProductRepository.cs`: `TrySaveAsync` distingue guardado, inexistente y desactualizado. Criterio: una escritura intermedia da `Stale`. (R39F)
- [x] 1.3 `ProductRequest.cs`, `UpdateProductRequest.cs`, `ProductResponse.cs`, `ProductMappings.cs`: `version` en la respuesta y obligatoria al actualizar. (R39F)
- [x] 1.4 `ProductService.cs`, `ProductWriteResult.cs`, `ProductsController.cs`: 409 `urn:catalog:stale-data`. Criterio: segunda edición con la misma versión → 409. (R39F, R12F)
- [x] 1.5 `ProductServiceTests.cs`, `ProductApiTests.cs`, `AuditApiTests.cs`: pruebas de versión vieja, carrera y falta de versión. (R39F)

## 2. Editar y eliminar categorías (R37F, R38F)

- [x] 2.1 `Category.cs`, `CategoryConfiguration.cs`, migración: `Version` sobre `xmin`. (R39F)
- [x] 2.2 `ICategoryRepository.cs`, `CategoryRepository.cs`: leer para modificar, guardar (`SaveStatus`, nombre repetido) y eliminar sin productos. (R37F, R38F)
- [x] 2.3 `UpdateCategoryRequest.cs`, `CategoryResponse.cs`, `CategoryMappings.cs`, `CategorySnapshot.cs`, `CategoryService.cs`: editar y eliminar con auditoría e invalidación de caché. (R37F, R38F, R25F)
- [x] 2.4 `CategoriesController.cs`: `PUT` y `DELETE /categories/{id}` con sus códigos. (R37F, R38F)
- [x] 2.5 `CategoryServiceTests.cs`, `CategoryApiTests.cs`: 200, 404, 409 (nombre, versión, con productos), 204, 400 sin motivo, 401. (R37F, R38F, R39F)

## 3. Lectura sin caché (R51F, R79F)

- [x] 3.1 `ProductService.cs`, `CategoryService.cs`, controladores: `Cache-Control: no-cache` con token lee de la base. Criterio: anónimo sigue en caché (R36NF). (R51F)
- [x] 3.2 `CacheTests.cs`: con token salta la caché; sin token no. (R36NF, R51F)

## 4. SPA

- [x] 4.1 `api/errors.ts`, `api/products.ts`, `api/categories.ts`: `stale`, `version`, editar, eliminar y `no-cache`. (R39F)
- [x] 4.2 `components/StaleNotice.tsx`, `ProductFormPage.tsx` y su prueba: aviso y «Recargar datos». Criterio: no sobrescribe. (R51F)
- [x] 4.3 `components/DeleteWithReasonForm.tsx`, `DeleteProductForm.tsx`: formulario de motivo compartido. (R25F)
- [x] 4.4 `components/CategoryFields.tsx`, `CategoryEditForm.tsx`, `CategoriesPage.tsx` y su prueba: editar, eliminar con motivo, rechazo visible y conflicto. (R79F, R51F)

## 5. Documentación y cierre

- [x] 5.1 `docs/SRS.md` (1.2: contrato de `version`; atributo en ED-02) y `README.md`. (R39F)
- [x] 5.2 Build, pruebas y formato del back; lint, formato, pruebas y build de la SPA.
