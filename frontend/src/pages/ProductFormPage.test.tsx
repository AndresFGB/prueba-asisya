import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it } from 'vitest';
import { saveToken } from '../auth/tokenStorage';
import { fakeApi } from '../test/fakeApi';
import { fakeToken } from '../test/fakeToken';
import { renderApp } from '../test/renderApp';

const existing = {
    productId: 7,
    productName: 'Rack 42U',
    categoryId: 2,
    categoryName: 'CLOUD',
    supplierId: 3,
    supplierName: 'Andes Tec',
    quantityPerUnit: '1 unidad',
    unitPrice: 100.5,
    unitsInStock: 4,
    unitsOnOrder: 1,
    reorderLevel: 2,
    discontinued: true,
    version: 12,
};

const emptyPage = { items: [], page: 1, totalPages: 0, totalCount: 0 };

function api(write: [number, unknown?] = [201, existing]) {
    return fakeApi((r) => {
        if (r.method !== 'get') {
            return write;
        }
        if (r.url === '/categories') {
            return [
                200,
                [
                    { categoryId: 2, categoryName: 'CLOUD', picture: '/img/categorias/cloud.svg' },
                    { categoryId: 5, categoryName: 'SIN FOTO', picture: null },
                ],
            ];
        }
        if (r.url === '/suppliers') {
            return [200, { items: [{ supplierId: 4, companyName: 'Nube Sur' }] }];
        }
        if (r.url === '/products/7') {
            return [200, existing];
        }
        return r.url === '/products'
            ? [200, emptyPage]
            : [404, { title: 'El producto no existe.' }];
    });
}

const save = () => userEvent.click(screen.getByRole('button', { name: 'Guardar' }));

describe('ProductFormPage', () => {
    beforeEach(() => saveToken(fakeToken()));

    it('con campos inválidos no envía y muestra los mensajes', async () => {
        const requests = api();
        renderApp('/products/new');

        await userEvent.type(await screen.findByLabelText('Precio'), '-5');
        await save();

        expect(screen.getByText('El nombre es obligatorio.')).toBeDefined();
        expect(screen.getByText('La categoría es obligatoria.')).toBeDefined();
        expect(screen.getByText('No puede ser negativo.')).toBeDefined();
        expect(requests.filter((r) => r.method === 'post')).toHaveLength(0);
    });

    it('crea el producto y lo muestra en el listado', async () => {
        const requests = api();
        const router = renderApp('/products/new');

        await userEvent.type(await screen.findByLabelText('Nombre'), 'Rack 42U');
        await userEvent.selectOptions(screen.getByLabelText('Categoría'), 'CLOUD');
        await save();

        await waitFor(() => expect(router.state.location.search).toBe('?search=Rack+42U'));
        const post = requests.find((r) => r.method === 'post')!;
        expect(JSON.parse(post.data)).toMatchObject({ productName: 'Rack 42U', categoryId: 2 });
    });

    it('carga los datos actuales, envía todos los campos y vuelve a la consulta', async () => {
        const requests = api([200, existing]);
        const router = renderApp('/products?search=rack');
        await screen.findByText('No hay productos con esos criterios.');
        await router.navigate('/products/7/edit', { state: { from: 'search=rack' } });

        const name = await screen.findByLabelText('Nombre');
        expect((name as HTMLInputElement).value).toBe('Rack 42U');
        await userEvent.clear(screen.getByLabelText('Existencias'));
        await userEvent.type(screen.getByLabelText('Existencias'), '9');
        await save();

        await waitFor(() => expect(router.state.location.pathname).toBe('/products'));
        expect(router.state.location.search).toBe('?search=rack');
        const put = requests.find((r) => r.method === 'put')!;
        expect(put.url).toBe('/products/7');
        expect(JSON.parse(put.data)).toEqual({
            productName: 'Rack 42U',
            categoryId: 2,
            supplierId: 3,
            quantityPerUnit: '1 unidad',
            unitPrice: 100.5,
            unitsInStock: 9,
            unitsOnOrder: 1,
            reorderLevel: 2,
            discontinued: true,
            version: 12,
        });
    });

    it('muestra la foto de la categoría elegida y la quita si no tiene', async () => {
        api();
        renderApp('/products/7/edit');

        const photo = await screen.findByRole('img', { name: 'Foto de la categoría CLOUD' });
        expect(photo.getAttribute('src')).toBe('/img/categorias/cloud.svg');

        await userEvent.selectOptions(screen.getByLabelText('Categoría'), '5');

        expect(screen.queryByRole('img')).toBeNull();
    });

    it('muestra el proveedor actual y permite cambiarlo', async () => {
        const requests = api([200, existing]);
        renderApp('/products/7/edit');

        const supplier = await screen.findByLabelText('Proveedor');
        await screen.findByRole('option', { name: 'Nube Sur' });
        expect((supplier as HTMLSelectElement).selectedOptions[0].textContent).toBe('Andes Tec');
        await userEvent.selectOptions(supplier, 'Nube Sur');
        await save();

        await waitFor(() => expect(requests.some((r) => r.method === 'put')).toBe(true));
        const put = requests.find((r) => r.method === 'put')!;
        expect(JSON.parse(put.data).supplierId).toBe(4);
    });

    it('muestra junto al campo el error de la API', async () => {
        api([400, { errors: { CategoryId: ['La categoría indicada no existe.'] } }]);
        renderApp('/products/7/edit');

        await screen.findByLabelText('Nombre');
        await save();

        expect((await screen.findAllByText('La categoría indicada no existe.')).length).toBe(2);
    });

    it('avisa del conflicto y recarga los datos sin sobrescribir', async () => {
        let stored = existing;
        const requests = fakeApi((r) => {
            if (r.method === 'put') {
                stored = { ...existing, productName: 'Rack ajeno', version: 13 };
                return [409, { type: 'urn:catalog:stale-data', title: 'El registro cambió.' }];
            }
            if (r.url === '/products/7') {
                return [200, stored];
            }
            return [200, r.url === '/categories' ? [] : { items: [] }];
        });
        renderApp('/products/7/edit');

        await screen.findByLabelText('Nombre');
        await save();
        await userEvent.click(await screen.findByRole('button', { name: 'Recargar datos' }));

        await waitFor(() =>
            expect((screen.getByLabelText('Nombre') as HTMLInputElement).value).toBe('Rack ajeno'),
        );
        expect(screen.queryByRole('alert')).toBeNull();
        expect(requests.filter((r) => r.method === 'put')).toHaveLength(1);
        expect(
            requests.filter((r) => r.url === '/products/7').at(-1)!.headers['Cache-Control'],
        ).toBe('no-cache');
    });

    it('informa que el producto no existe', async () => {
        api();
        renderApp('/products/99/edit');

        expect((await screen.findByRole('alert')).textContent).toBe('El producto no existe.');
    });
});
