import { screen } from '@testing-library/react';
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
});
