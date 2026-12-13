import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it } from 'vitest';
import { saveToken } from '../auth/tokenStorage';
import { fakeApi } from '../test/fakeApi';
import { fakeToken } from '../test/fakeToken';
import { renderApp } from '../test/renderApp';

describe('CategoriesPage', () => {
    beforeEach(() => saveToken(fakeToken()));

    const submit = () => userEvent.click(screen.getByRole('button', { name: 'Crear categoría' }));

    it('con datos inválidos no envía y muestra los mensajes', async () => {
        const requests = fakeApi(() => [200, []]);
        renderApp('/categories');

        await userEvent.type(screen.getByLabelText('Imagen (ruta o URL)'), 'foto.png');
        await submit();

        expect(screen.getByText('El nombre es obligatorio.')).toBeDefined();
        expect(screen.getByText(/Use una ruta/)).toBeDefined();
        expect(requests.filter((r) => r.method === 'post')).toHaveLength(0);
    });

    it('crea la categoría y la muestra con su imagen', async () => {
        const stored: unknown[] = [];
        fakeApi((r) => {
            if (r.method !== 'post') {
                return [200, [...stored]];
            }
            stored.push({ categoryId: 1, ...JSON.parse(r.data) });
            return [201, stored[0]];
        });
        renderApp('/categories');

        await userEvent.type(screen.getByLabelText('Nombre'), 'SERVIDORES');
        await userEvent.type(
            screen.getByLabelText('Imagen (ruta o URL)'),
            '/img/categorias/servidores.svg',
        );
        await submit();

        const image = await screen.findByRole('img', { name: 'SERVIDORES' });
        expect(image.getAttribute('src')).toBe('/img/categorias/servidores.svg');
    });

    it('muestra el conflicto de la API', async () => {
        fakeApi((r) =>
            r.method === 'post'
                ? [409, { title: 'Ya existe una categoría con ese nombre.' }]
                : [200, []],
        );
        renderApp('/categories');

        await userEvent.type(screen.getByLabelText('Nombre'), 'CLOUD');
        await submit();

        expect((await screen.findByRole('alert')).textContent).toBe(
            'Ya existe una categoría con ese nombre.',
        );
    });

    const stored = { categoryId: 4, categoryName: 'REDES', description: null, picture: null };

    it('edita con la versión leída y muestra el cambio', async () => {
        let category = { ...stored, version: 5 };
        const requests = fakeApi((r) => {
            if (r.method === 'put') {
                category = { ...category, ...JSON.parse(r.data), version: 6 };
                return [200, category];
            }
            return [200, [category]];
        });
        renderApp('/categories');

        await userEvent.click(await screen.findByRole('button', { name: 'Editar REDES' }));
        const form = within(screen.getByRole('form', { name: 'Editar categoría' }));
        await userEvent.clear(form.getByLabelText('Nombre'));
        await userEvent.type(form.getByLabelText('Nombre'), 'RED');
        await userEvent.click(form.getByRole('button', { name: 'Guardar cambios' }));

        await screen.findByRole('cell', { name: 'RED' });
        const put = requests.find((r) => r.method === 'put')!;
        expect(put.url).toBe('/categories/4');
        expect(JSON.parse(put.data)).toMatchObject({ categoryName: 'RED', version: 5 });
    });

    it('avisa del conflicto de edición y ofrece recargar', async () => {
        let category = { ...stored, version: 5 };
        fakeApi((r) => {
            if (r.method === 'put') {
                category = { ...category, categoryName: 'AJENA', version: 6 };
                return [409, { type: 'urn:catalog:stale-data', title: 'El registro cambió.' }];
            }
            return [200, [category]];
        });
        renderApp('/categories');

        await userEvent.click(await screen.findByRole('button', { name: 'Editar REDES' }));
        await userEvent.click(screen.getByRole('button', { name: 'Guardar cambios' }));
        await userEvent.click(await screen.findByRole('button', { name: 'Recargar datos' }));

        const form = within(screen.getByRole('form', { name: 'Editar categoría' }));
        await waitFor(() =>
            expect((form.getByLabelText('Nombre') as HTMLInputElement).value).toBe('AJENA'),
        );
    });

    it('pide motivo para eliminar y muestra por qué la API la rechaza', async () => {
        const requests = fakeApi((r) =>
            r.method === 'delete'
                ? [409, { title: 'La categoría tiene productos y no se puede eliminar.' }]
                : [200, [{ ...stored, version: 5 }]],
        );
        renderApp('/categories');

        await userEvent.click(await screen.findByRole('button', { name: 'Eliminar REDES' }));
        const confirm = () =>
            userEvent.click(screen.getByRole('button', { name: 'Confirmar eliminación' }));
        await confirm();
        expect(screen.getByText('El motivo es obligatorio.')).toBeDefined();
        expect(requests.filter((r) => r.method === 'delete')).toHaveLength(0);

        await userEvent.type(screen.getByLabelText('Motivo'), 'sobra');
        await confirm();

        expect((await screen.findByRole('alert')).textContent).toBe(
            'La categoría tiene productos y no se puede eliminar.',
        );
        expect(requests.find((r) => r.method === 'delete')!.params).toEqual({ reason: 'sobra' });
    });
});
