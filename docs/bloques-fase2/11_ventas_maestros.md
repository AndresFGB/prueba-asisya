# Bloque 11 — Ventas: proveedores, clientes, empleados y transportadoras

> Se usa junto con `00_CONTEXTO.md`. El código de `main` (entrega 1) es la base: respeta sus patrones. El back está en `backend/` y la SPA en `frontend/`. `docs/SRS.md` es la fuente de verdad. **Implementa solo los requisitos de este bloque.**

## Valor que entrega

El catálogo se conecta con el resto del modelo: quién surte, quién compra, quién vende y quién envía.

## Requisitos del bloque

R54F, R55F, R56F, R57F, R58F, R59F, R60F, R61F, R62F, R63F, R12I, R13I, R14I

## Decisiones ya tomadas

- La tabla Suppliers ya existe (bloque 01); este bloque agrega sus endpoints y las tablas Customers, Employees y Shippers con todas las columnas del modelo (S-19).
- Empleados y transportadoras se siembran, sin pantallas de gestión (S-20).
- Todos estos endpoints exigen token (protección por defecto).

## Modelo de datos

### ED-07 — Proveedor

Empresa que surte productos a la tienda. Existe para saber quién provee cada producto. La entrega 1 crea la tabla; su gestión es de la fase 2.

| Atributo | Tipo | Descripción |
|---|---|---|
| SupplierId | int | Identificador único, generado por la base de datos. |
| CompanyName | string | Nombre de la empresa; obligatorio, hasta 40 caracteres (índice I1 del modelo). |
| ContactName | string? | Nombre del contacto; hasta 30 caracteres. |
| ContactTitle | string? | Cargo del contacto; hasta 30 caracteres. |
| Address | string? | Dirección; hasta 60 caracteres. |
| City | string? | Ciudad; hasta 15 caracteres. |
| Region | string? | Región o departamento; hasta 15 caracteres. |
| PostalCode | string? | Código postal; hasta 10 caracteres (índice I2 del modelo). |
| Country | string? | País; hasta 15 caracteres. |
| Phone | string? | Teléfono; hasta 24 caracteres. |
| Fax | string? | Fax; hasta 24 caracteres. |
| HomePage | string? | Página web. |

### ED-08 — Cliente (fase 2)

Empresa o persona que compra. Existe para registrar a quién se le vende.

| Atributo | Tipo | Descripción |
|---|---|---|
| CustomerId | int | Identificador único, generado por la base de datos (S-22). |
| CompanyName | string | Nombre de la empresa o de la persona; obligatorio, hasta 40 caracteres (índice I2 del modelo). |
| ContactName | string? | Nombre del contacto; hasta 30 caracteres. |
| ContactTitle | string? | Cargo del contacto; hasta 30 caracteres. |
| Address | string? | Dirección; hasta 60 caracteres. |
| City | string? | Ciudad; hasta 15 caracteres (índice I1 del modelo). |
| Region | string? | Región o departamento; hasta 15 caracteres (índice I4 del modelo). |
| PostalCode | string? | Código postal; hasta 10 caracteres (índice I3 del modelo). |
| Country | string? | País; hasta 15 caracteres. |
| Phone | string? | Teléfono; hasta 24 caracteres. |
| Fax | string? | Fax; hasta 24 caracteres. |

### ED-09 — Empleado (fase 2)

Persona que vende. Existe para saber quién registró cada venta y a quién reporta.

| Atributo | Tipo | Descripción |
|---|---|---|
| EmployeeId | int | Identificador único. |
| LastName | string | Apellidos; obligatorio, hasta 20 caracteres (índice I1 del modelo). |
| FirstName | string | Nombres; obligatorio, hasta 10 caracteres. |
| Title | string? | Cargo (por ejemplo, Jefe de ventas o Vendedor); hasta 30 caracteres. |
| TitleOfCourtesy | string? | Tratamiento (Sr., Sra., Dr.); hasta 25 caracteres. |
| BirthDate | date? | Fecha de nacimiento. |
| HireDate | date? | Fecha de ingreso. |
| Address | string? | Dirección; hasta 60 caracteres. |
| City | string? | Ciudad; hasta 15 caracteres. |
| Region | string? | Región o departamento; hasta 15 caracteres. |
| PostalCode | string? | Código postal; hasta 10 caracteres (índice I2 del modelo). |
| Country | string? | País; hasta 15 caracteres. |
| HomePhone | string? | Teléfono de la casa; hasta 24 caracteres. |
| Extension | string? | Extensión; hasta 4 caracteres. |
| Photo | string? | Dirección URL de la foto (S-04). |
| Notes | string? | Notas. |
| ReportsTo | int? | Jefe del empleado (relación con la misma tabla). |

### ED-10 — Transportadora (fase 2)

Empresa que envía las órdenes. Existe para registrar quién despacha.

| Atributo | Tipo | Descripción |
|---|---|---|
| ShipperId | int | Identificador único. |
| CompanyName | string | Nombre de la empresa; obligatorio. |
| Phone | string? | Teléfono. |

## Endpoints

Base: `/api`.

| Método | Ruta | Acceso | Requisitos |
|---|---|---|---|
| POST | /suppliers | Token | R54F |
| GET | /suppliers | Token | R55F |
| PUT | /suppliers/{id} | Token | R56F |
| POST | /customers | Token | R59F |
| GET | /customers | Token | R60F |
| PUT | /customers/{id} | Token | R61F |
| GET | /employees | Token | R62F |
| GET | /shippers | Token | R63F |

## Requisitos

### R54F — Crear proveedores

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** El sistema debe permitir crear un proveedor con nombre de la empresa (obligatorio) y los demás datos del modelo (contacto, cargo, dirección completa, teléfono, fax y página web) mediante `POST /suppliers`.
- **Razón:** Usa la tabla Suppliers del modelo del enunciado con todas sus columnas (S-19).
- **Criterio de aceptación:** Datos válidos responden 201 con el proveedor creado; sin nombre de la empresa responde 400.

### R55F — Listar proveedores

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** El sistema debe listar los proveedores con paginación y búsqueda por nombre mediante `GET /suppliers`.
- **Razón:** Necesario para asignar proveedores a los productos y para filtrar.
- **Criterio de aceptación:** Buscar «tec» devuelve solo los proveedores cuyo nombre contiene esa cadena, sin distinguir mayúsculas.

### R56F — Editar un proveedor

- **Tipo:** Funcional · **Prioridad:** Baja
- **Descripción:** El sistema debe permitir actualizar los datos de un proveedor mediante `PUT /suppliers/{id}`.
- **Razón:** Completa la gestión de proveedores.
- **Criterio de aceptación:** Con datos válidos responde 200 y la consulta refleja el cambio; un identificador inexistente responde 404.

### R57F — Asignar un proveedor a un producto

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** Al crear o editar un producto, el sistema debe aceptar un proveedor opcional, que debe existir.
- **Razón:** En el modelo del enunciado, Products.SupplierID es una llave foránea opcional hacia Suppliers.
- **Criterio de aceptación:** Un producto con un proveedor existente se guarda con él; con un proveedor inexistente responde 400; sin proveedor se guarda vacío.

### R58F — Filtrar productos por proveedor

- **Tipo:** Funcional · **Prioridad:** Baja
- **Descripción:** El listado de productos debe permitir filtrar por proveedor.
- **Razón:** Aprovecha la relación del modelo para la consulta avanzada.
- **Criterio de aceptación:** Con el filtro de un proveedor, todos los productos devueltos pertenecen a ese proveedor.

### R59F — Crear clientes

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** El sistema debe permitir crear un cliente con nombre de la empresa (obligatorio) y los demás datos del modelo (contacto, cargo, dirección completa, teléfono y fax) mediante `POST /customers`.
- **Razón:** Usa la tabla Customers del modelo del enunciado con todas sus columnas (S-19, S-22).
- **Criterio de aceptación:** Datos válidos responden 201 con el cliente creado; sin nombre responde 400.

### R60F — Listar clientes

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** El sistema debe listar los clientes con paginación y búsqueda por nombre mediante `GET /customers`.
- **Razón:** Necesario para elegir el cliente de una orden.
- **Criterio de aceptación:** Buscar parte del nombre devuelve solo los clientes que lo contienen.

### R61F — Editar un cliente

- **Tipo:** Funcional · **Prioridad:** Baja
- **Descripción:** El sistema debe permitir actualizar los datos de un cliente mediante `PUT /customers/{id}`.
- **Razón:** Completa la gestión de clientes.
- **Criterio de aceptación:** Con datos válidos responde 200 y la consulta refleja el cambio; un identificador inexistente responde 404.

### R62F — Listar empleados

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** El sistema debe listar los empleados sembrados, con su cargo y su jefe, mediante `GET /employees`.
- **Razón:** Usa la tabla Employees del modelo, incluida la jerarquía ReportsTo. Los empleados son datos sembrados, sin CRUD (S-20).
- **Criterio de aceptación:** La lista muestra al jefe y a los vendedores, y cada vendedor indica a quién reporta.

### R63F — Listar transportadoras

- **Tipo:** Funcional · **Prioridad:** Media
- **Descripción:** El sistema debe listar las transportadoras sembradas mediante `GET /shippers`.
- **Razón:** Usa la tabla Shippers del modelo. Son datos sembrados, sin CRUD (S-20).
- **Criterio de aceptación:** La lista devuelve las transportadoras sembradas con su nombre y teléfono.

### R12I — Datos del cliente

- **Tipo:** Información · **Prioridad:** Media
- **Descripción:** El sistema debe almacenar de cada cliente: identificador, nombre de la empresa, contacto, cargo del contacto, dirección, ciudad, región, código postal, país, teléfono y fax (atributos en ED-08).
- **Razón:** Tabla Customers del modelo del enunciado, con todas sus columnas (S-19, S-22).
- **Criterio de aceptación:** El esquema contiene las columnas del elemento ED-08, con el nombre obligatorio.

### R13I — Datos del empleado y su jerarquía

- **Tipo:** Información · **Prioridad:** Media
- **Descripción:** El sistema debe almacenar de cada empleado: identificador, apellidos, nombres, cargo, tratamiento, fechas de nacimiento y de ingreso, dirección, ciudad, región, código postal, país, teléfono de la casa, extensión, foto, notas y jefe (ReportsTo), y sembrar un jefe y al menos tres vendedores (atributos en ED-09).
- **Razón:** Tabla Employees del modelo del enunciado, con todas sus columnas (S-19) y su relación consigo misma (S-20). La foto se guarda como URL (S-04).
- **Criterio de aceptación:** Tras el primer arranque existen el jefe y los vendedores, y cada vendedor referencia al jefe.

### R14I — Datos de la transportadora

- **Tipo:** Información · **Prioridad:** Media
- **Descripción:** El sistema debe almacenar de cada transportadora su identificador, nombre y teléfono, y sembrar al menos tres con nombres ficticios (atributos en ED-10).
- **Razón:** Tabla Shippers del modelo (S-20).
- **Criterio de aceptación:** Tras el primer arranque existen al menos tres transportadoras.

## Supuestos que aplican

- **S-04:** Las imágenes (Categories.Picture y Employees.Photo) se guardan como dirección URL. En la entrega 1, las imágenes de las categorías son archivos estáticos con licencia libre, incluidos en el repositorio y servidos por Nginx (por ejemplo, /img/categorias/servidores.webp).
- **S-19:** El esquema conserva todas las tablas y columnas del modelo del enunciado, y su nulabilidad: solo lo que está en negrita es obligatorio en la base de datos (en Products, solo ProductName; las demás columnas son opcionales, con 0 o falso por defecto). Las reglas más estrictas se aplican en la API y se documentan como supuestos (S-15, S-23). Solo se agregan columnas que una función exige (S-24, auditoría y cargas). Los tipos y longitudes, que el modelo no define, toman como referencia el Northwind original con su equivalente en PostgreSQL y .NET (money como decimal con dos decimales, smallint como short), salvo CustomerID (S-22) y las imágenes, que se guardan como URL (S-04).
- **S-20:** Empleados y transportadoras son datos sembrados, sin pantallas de gestión.
- **S-22:** CustomerID es un entero generado por la base de datos, no el código de 5 letras del Northwind original (por ejemplo, ALFKI).

## Terminado cuando

1. Se cumple el criterio de aceptación de cada requisito del bloque.
2. El código nuevo tiene sus pruebas.
3. Build, pruebas y formato en verde, back y SPA.
