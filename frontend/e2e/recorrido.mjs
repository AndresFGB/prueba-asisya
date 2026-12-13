// Recorrido de aceptación de la SPA en un navegador real (R14F–R21F, R43F–R45F, R74F–R76F, R78F).
//
// Necesita el sistema levantado sobre una base SIN categorías ni productos: crea SERVIDORES y
// CLOUD y genera 100.000 productos. Use un proyecto de compose desechable. Desde frontend/:
//
//   BASE_URL=http://localhost:8080 ADMIN_PASSWORD=<clave> node e2e/recorrido.mjs
//
// Usa Microsoft Edge instalado; con BROWSER_CHANNEL=chrome usa Chrome. Termina con código
// distinto de 0 si alguna comprobación falla.
import { chromium } from 'playwright-core';

const base = process.env.BASE_URL ?? 'http://localhost:8080';
const user = process.env.ADMIN_USER ?? 'admin';
const password = process.env.ADMIN_PASSWORD;
if (!password) throw new Error('Defina ADMIN_PASSWORD.');
const browser = await chromium.launch({ channel: process.env.BROWSER_CHANNEL ?? 'msedge' });
const page = await browser.newPage();
const errors = [];
page.on('pageerror', (e) => errors.push(e.message));
let loads = 0;
page.on('load', () => loads++);
const ok = (name, condition) => {
    console.log(`${condition ? 'OK  ' : 'FAIL'} ${name}`);
    if (!condition) process.exitCode = 1;
};
const token = () => page.evaluate(() => localStorage.getItem('catalog.token'));
const click = (name) => page.getByRole('button', { name }).click();
const nav = (name) => page.getByRole('link', { name, exact: true }).click();

await page.goto(`${base}/products`);
await page.waitForURL('**/login');
ok('R17F sin token redirige', true);

await page.getByLabel('Usuario').fill(user);
await page.getByLabel('Contraseña').fill('incorrecta-123');
await click('Entrar');
await page.getByRole('alert').waitFor();
ok('R14F inválidas: mensaje y permanece', page.url().endsWith('/login') && !(await token()));
await page.getByLabel('Contraseña').fill(password);
await click('Entrar');
await page.waitForURL('**/products');
ok('R14F/R15F válidas: listado y token', !!(await token()));
loads = 0;

await nav('Categorías');
for (const [name, file] of [
    ['SERVIDORES', 'servidores'],
    ['CLOUD', 'cloud'],
]) {
    await page.getByLabel('Nombre', { exact: true }).fill(name);
    await page.getByLabel('Imagen (ruta o URL)').fill(`/img/categorias/${file}.svg`);
    await click('Crear categoría');
    const image = page.getByRole('img', { name });
    await image.waitFor();
    await page.waitForFunction((e) => e.complete, await image.elementHandle());
    ok(`R45F ${name} listada con imagen`, (await image.evaluate((e) => e.naturalWidth)) > 0);
}

await nav('Productos');
await page.getByRole('link', { name: 'Nuevo producto' }).click();
await click('Guardar');
ok('R19F inválido muestra mensajes', await page.getByText('El nombre es obligatorio.').isVisible());
await page.getByLabel('Nombre', { exact: true }).fill('Rack e2e');
await page.getByLabel('Categoría', { exact: true }).selectOption({ label: 'SERVIDORES' });
await page.getByLabel('Precio', { exact: true }).fill('150.25');
await page.getByLabel('Existencias').fill('3');
await click('Guardar');
await page.getByRole('cell', { name: 'Rack e2e', exact: true }).waitFor();
ok('R19F creado y visible', true);

await page.getByRole('link', { name: 'Editar Rack e2e' }).click();
await page.getByLabel('Precio', { exact: true }).waitFor();
ok(
    'R20F carga datos actuales',
    (await page.getByLabel('Precio', { exact: true }).inputValue()) === '150.25',
);
await page.getByLabel('Precio', { exact: true }).fill('-1');
await click('Guardar');
ok('R20F inválido no envía', await page.getByText('No puede ser negativo.').isVisible());
await page.getByLabel('Precio', { exact: true }).fill('99.5');
await click('Guardar');
await page.getByRole('cell', { name: '99.50', exact: true }).waitFor();
ok('R20F listado muestra cambios', page.url().includes('search=Rack'));

await nav('Generación masiva');
await click('Generar');
await page.getByText(/Completada: 100 %/).waitFor({ timeout: 300000 });
ok(`R78F ${await page.getByRole('status').textContent()}`, true);

await nav('Productos');
await page.getByText(/100001 productos/).waitFor();
await page.getByLabel('Categoría', { exact: true }).selectOption({ label: 'CLOUD' });
await page.getByLabel('Ordenar por').selectOption('price');
await page.getByLabel('Sentido').selectOption('desc');
await page.getByLabel('Precio mínimo').fill('10');
await click('Buscar');
await page.waitForURL(/minPrice=10/);
await page.waitForFunction(() =>
    [...document.querySelectorAll('tbody tr td:nth-child(3)')].every(
        (c) => c.textContent === 'CLOUD',
    ),
);
const prices = await page.locator('tbody tr td:nth-child(4)').allTextContents();
ok(
    'R18F filtro y orden',
    prices.length === 20 && prices.every((p, i) => i === 0 || +prices[i - 1] >= +p),
);
await click('Siguiente');
await page.getByText(/Página 2 de/).waitFor();
ok('R18F paginación', page.url().includes('page=2'));
await page.goBack();
await page.getByText(/Página 1 de/).waitFor();
ok('R21F atrás conserva filtros, sin recargar', page.url().includes('minPrice=10') && loads === 0);

const field = (name) => page.getByLabel(name, { exact: true });
/** Elige por texto cuando las opciones de una lista llegan de la API. */
const choose = async (label, text) => {
    const option = field(label).locator('option', { hasText: text }).first();
    await option.waitFor({ state: 'attached' });
    await field(label).selectOption(await option.getAttribute('value'));
};
const createCompany = async (menu, name) => {
    await nav(menu);
    await field('Nombre de la empresa').fill(name);
    await click('Guardar');
    await page.getByRole('cell', { name, exact: true }).waitFor();
    ok(`R74F ${name} creado y listado`, true);
};
const editProduct = async () => {
    await nav('Productos');
    await field('Buscar por nombre').fill('Rack e2e');
    await click('Buscar');
    await page.getByRole('link', { name: 'Editar Rack e2e' }).click();
    await field('Proveedor').waitFor();
};

await createCompany('Proveedores', 'Proveedor e2e');
await createCompany('Clientes', 'Cliente e2e');
await editProduct();
await choose('Proveedor', 'Proveedor e2e');
await click('Guardar');
await page.getByRole('link', { name: 'Editar Rack e2e' }).waitFor();
await editProduct();
ok(
    'R74F el producto muestra su proveedor',
    (await field('Proveedor').locator('option:checked').textContent()) === 'Proveedor e2e',
);

const order = async (quantity) => {
    await nav('Órdenes');
    await page.getByRole('link', { name: 'Nueva orden' }).click();
    await choose('Cliente', 'Cliente e2e');
    await field('Vendedor').selectOption({ index: 1 });
    await field('Buscar producto').fill('Rack e2e');
    await choose('Producto', 'Rack e2e');
    await field('Cantidad de Rack e2e').fill(quantity);
    await click('Registrar orden');
};
const button = (name) => page.getByRole('button', { name, exact: true });

await order('99');
await page.getByRole('alert').filter({ hasText: 'existencias' }).waitFor();
ok('R75F sin existencias: error y no se crea', page.url().endsWith('/orders/new'));
await field('Cantidad de Rack e2e').fill('2');
await click('Registrar orden');
await page.waitForURL(/orders\/\d+$/);
await button('Despachar').waitFor();
ok('R75F orden registrada', await page.getByText('Total: 199.00').isVisible());
ok('R76F pendiente: despachar y cancelar', await button('Cancelar').isVisible());
await field('Transportadora').locator('option').nth(1).waitFor({ state: 'attached' });
await field('Transportadora').selectOption({ index: 1 });
await button('Despachar').click();
await page.getByText('Despachada el').waitFor();
ok(
    'R76F despachada: sin acciones',
    (await button('Despachar').count()) === 0 && (await button('Cancelar').count()) === 0,
);

await order('1');
await page.waitForURL(/orders\/\d+$/);
await button('Cancelar').click();
await page.getByText('Cancelada', { exact: true }).waitFor();
ok('R76F cancelada: sin acciones', (await button('Despachar').count()) === 0);
await editProduct();
ok('R76F cancelar devuelve existencias', (await field('Existencias').inputValue()) === '1');
await nav('Órdenes');
await field('Estado').selectOption('Despachada');
await page.waitForURL(/status=Despachada/);
await page.getByText(/\(1 órdenes\)/).waitFor();
ok('R76F filtro por estado', true);

await click('Cerrar sesión');
await page.waitForURL('**/login');
await page.goto(`${base}/categories`);
await page.waitForURL('**/login');
ok('R43F cierre de sesión', !(await token()));

const login = async () => {
    await page.getByLabel('Usuario').fill(user);
    await page.getByLabel('Contraseña').fill(password);
    await click('Entrar');
    await page.waitForURL('**/products');
    await page.getByText(/ productos\)/).waitFor();
    await page.waitForLoadState('networkidle');
};
const fake = (exp) => `x.${Buffer.from(JSON.stringify({ exp })).toString('base64url')}.y`;

await login();
await page.evaluate((t) => localStorage.setItem('catalog.token', t), fake(1));
await click('Buscar');
await page.getByText('La sesión venció').waitFor();
ok('R44F token expirado avisa', !(await token()));

await login();
await nav('Categorías');
await page.evaluate((t) => localStorage.setItem('catalog.token', t), fake(4102444800));
await page.getByLabel('Nombre', { exact: true }).fill('OTRA');
await click('Crear categoría');
await page.getByText('La sesión venció').waitFor();
ok('R44F 401 de la API avisa', !(await token()));

ok(`sin errores de JavaScript ${errors.join('; ')}`, errors.length === 0);
await browser.close();
