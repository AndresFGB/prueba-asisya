# Tasks

Rutas desde `frontend/` salvo que se indique. Cada grupo termina con `npm run lint`, `npm run format:check`, `npm test` y `npm run build` en verde.

## 1. Proyecto y pipeline

- [x] 1.1 `package.json`, `tsconfig.json`, `index.html`, `.gitignore`: proyecto Vite + React + TypeScript con scripts `dev`, `build`, `lint`, `format`, `format:check` y `test`. Criterio: `npm ci` instala y `npm audit --audit-level=high` no reporta hallazgos. Requisito: R18NF.
- [x] 1.2 `vite.config.ts`, `src/test/setup.ts`: puerto 5173, proxy `/api` → `http://localhost:5092` y Vitest con jsdom. Criterio: `npm run build` genera `dist/`. Requisito: R14F.
- [x] 1.3 `eslint.config.js`, `.prettierrc.json`, `.prettierignore`: reglas de TypeScript, hooks de React y refresco. Criterio: `npm run lint` y `npm run format:check` terminan sin errores. Requisito: R22NF.
- [x] 1.4 `src/main.tsx`, `src/App.tsx`, `src/App.test.tsx`, `src/index.css`: router del navegador y estilos base. Criterio: la prueba monta la aplicación. Requisito: R21F.
- [x] 1.5 `.github/workflows/ci.yml` (raíz): trabajo `frontend` con `npm ci`, lint, format:check, test, build y `npm audit --audit-level=high`. Criterio: cada paso corre aunque falle el anterior de verificación. Requisito: R22NF, R17NF.

## 2. Sesión y navegación

- [x] 2.1 `src/auth/tokenStorage.ts` y su prueba: guardar, leer, borrar, avisar cambios y saber si el JWT expiró con un reloj dado. Criterio: la clave `catalog.token` contiene el valor recibido. Requisito: R15F.
- [x] 2.2 `src/api/http.ts` y su prueba: instancia única con interceptores. Criterio: adjunta Bearer si hay token; cierra la sesión por 401 o token expirado, y no por el 401 del login. Requisito: R16F, R44F.
- [x] 2.3 `src/api/errors.ts` y su prueba: mensaje y errores por campo desde Problem Details. Criterio: `errors.ProductName` se asigna a `productName`. Requisito: R19F.
- [x] 2.4 `src/auth/useSession.ts`, `src/auth/ProtectedRoute.tsx`: estado de sesión y guarda. Criterio: sin token o con token expirado redirige a `/login`. Requisito: R17F.
- [x] 2.5 `src/api/auth.ts`, `src/components/Field.tsx`, `src/pages/LoginPage.tsx` y su prueba: formulario de acceso. Criterio: válidas → listado y token guardado; inválidas → mensaje en `/login`; muestra el aviso de sesión vencida. Requisito: R14F, R44F.
- [x] 2.6 `src/components/AppLayout.tsx`, `src/App.tsx`, `src/App.test.tsx`: menú, cierre de sesión y rutas protegidas. Criterio: pruebas de redirección sin token, cierre de sesión y 401 con aviso. Requisito: R17F, R21F, R43F.

## 3. Categorías

- [x] 3.1 `src/api/categories.ts`, `src/categories/categorySchema.ts` y su prueba. Criterio: exige nombre (≤ 15) e imagen válida según S-04 si se indica. Requisito: R45F.
- [x] 3.2 `public/img/categorias/servidores.svg`, `public/img/categorias/cloud.svg`: imágenes propias. Criterio: se sirven en `/img/categorias/…`. Requisito: R45F, S-04.
- [x] 3.3 `src/pages/CategoriesPage.tsx` y su prueba, ruta `/categories`. Criterio: con datos inválidos no envía; al crear aparece en la lista con su imagen; el 409 se muestra. Requisito: R45F.

## 4. Listado de productos

- [x] 4.1 `src/api/products.ts`, `src/products/listParams.ts` y su prueba: filtros ↔ URL. Criterio: omite los vacíos y cambiar un criterio vuelve a la página 1. Requisito: R18F.
- [x] 4.2 `src/pages/ProductListPage.tsx` y su prueba, ruta `/products`. Criterio: buscar, filtrar, ordenar y paginar piden a la API con esos parámetros y muestran su respuesta; un error se informa. Requisito: R18F.

## 5. Formularios de producto

- [x] 5.1 `src/products/productSchema.ts` y su prueba: reglas y conversión a la petición. Criterio: rechaza nombre o categoría vacíos y valores negativos; los opcionales vacíos van como `null`. Requisito: R19F, R20F.
- [x] 5.2 `src/pages/ProductFormPage.tsx` y su prueba, ruta `/products/new`. Criterio: inválido no envía; válido crea y muestra el producto en el listado. Requisito: R19F.
- [x] 5.3 El mismo componente en `/products/:id/edit`. Criterio: carga los datos actuales, envía todos los campos editables y vuelve a la consulta anterior; 404 se informa. Requisito: R20F.

## 6. Generación masiva

- [x] 6.1 `src/api/bulkLoads.ts`: generar y consultar estado. Criterio: tipos iguales a la respuesta de la API. Requisito: R78F.
- [x] 6.2 `src/pages/BulkLoadPage.tsx` y su prueba, rutas `/bulk-loads` y `/bulk-loads/:id`. Criterio: consulta cada 2 s hasta `Completada` o `Fallida`, muestra barra, estado e insertados, y el motivo si se rechaza. Requisito: R78F.

## 7. Cierre

- [x] 7.1 `docs/ARQUITECTURA.md`: la línea del pipeline menciona pruebas y `npm audit` de la SPA, si no los cubre. Criterio: coincide con `ci.yml`. Requisito: R17NF.
- [x] 7.2 Recorrido en un navegador real contra la API y una base desechable: acceso, SERVIDORES y CLOUD, crear, editar, filtrar, 100.000 productos, cierre y sesión vencida. Criterio: se cumple la aceptación de R14F–R21F, R43F–R45F y R78F.
- [x] 7.3 `dotnet build`, `dotnet test`, `dotnet format --verify-no-changes`, verificaciones de la SPA y `openspec validate bloque-08-spa --strict`. Criterio: todo sin errores.

## Workflow follow-up

- Comprobar en GitHub Actions que la ejecución queda en verde al subir la rama.
