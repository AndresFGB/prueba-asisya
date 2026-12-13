import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it } from 'vitest';
import { saveToken } from '../auth/tokenStorage';
import { fakeApi } from '../test/fakeApi';
import { fakeToken } from '../test/fakeToken';
import { renderApp } from '../test/renderApp';

const andes = { supplierId: 3, companyName: 'Andes Tec', city: 'Bogotá', phone: null };
const page = { items: [andes], page: 1, pageSize: 20, totalCount: 1, totalPages: 1 };

const api = () => fakeApi((r) => (r.method === 'get' ? [200, page] : [201, andes]));
const save = () => userEvent.click(screen.getByRole('button', { name: 'Guardar' }));

describe('CompaniesPage', () => {
    beforeEach(() => saveToken(fakeToken()));

    it('crea un proveedor con lo opcional vacío como null', async () => {
        const requests = api();
        renderApp('/suppliers');

        await userEvent.type(screen.getByLabelText('Nombre de la empresa'), ' Nube Sur ');
        await save();

        await waitFor(() => expect(requests.some((r) => r.method === 'post')).toBe(true));
        const post = requests.find((r) => r.method === 'post')!;
        expect(post.url).toBe('/suppliers');
        expect(JSON.parse(post.data)).toMatchObject({ companyName: 'Nube Sur', city: null });
    });

    it('sin nombre no envía y muestra el mensaje', async () => {
        const requests = api();
        renderApp('/customers');

        await save();

        expect(screen.getByText('El nombre es obligatorio.')).toBeDefined();
        expect(screen.queryByLabelText('Página web')).toBeNull();
        expect(requests.filter((r) => r.method === 'post')).toHaveLength(0);
    });

    it('edita el elegido en el listado', async () => {
        const requests = api();
        renderApp('/suppliers');

        await userEvent.click(await screen.findByRole('button', { name: 'Editar Andes Tec' }));
        const city = screen.getByLabelText('Ciudad');
        expect((city as HTMLInputElement).value).toBe('Bogotá');
        await userEvent.clear(city);
        await userEvent.type(city, 'Cali');
        await save();

        await waitFor(() => expect(requests.some((r) => r.method === 'put')).toBe(true));
        const put = requests.find((r) => r.method === 'put')!;
        expect(put.url).toBe('/suppliers/3');
        expect(JSON.parse(put.data)).toMatchObject({ companyName: 'Andes Tec', city: 'Cali' });
    });

    it('busca por nombre', async () => {
        const requests = api();
        renderApp('/suppliers');

        await userEvent.type(screen.getByLabelText('Buscar por nombre'), 'tec');

        await waitFor(() => expect(requests.at(-1)!.params).toEqual({ search: 'tec', page: 1 }));
    });
});
