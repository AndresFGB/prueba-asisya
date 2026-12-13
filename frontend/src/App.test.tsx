import { act, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';
import { http } from './api/http';
import { saveToken, TOKEN_KEY } from './auth/tokenStorage';
import { fakeApi } from './test/fakeApi';
import { fakeToken } from './test/fakeToken';
import { renderApp } from './test/renderApp';

const emptyApi = () =>
    fakeApi((r) =>
        r.url === '/categories'
            ? [200, []]
            : [200, { items: [], page: 1, pageSize: 20, totalPages: 0, totalCount: 0 }],
    );

describe('rutas', () => {
    it.each([
        '/products',
        '/products/new',
        '/products/1/edit',
        '/categories',
        '/bulk-loads/1',
        '/x',
    ])('sin token, %s lleva al inicio de sesión', async (path) => {
        const router = renderApp(path);

        await waitFor(() => expect(router.state.location.pathname).toBe('/login'));
    });

    it('con un token expirado lleva al inicio de sesión con el aviso', async () => {
        saveToken(fakeToken(Date.now() - 1000));

        renderApp('/products');

        expect((await screen.findByRole('status')).textContent).toContain('La sesión venció');
        expect(localStorage.getItem(TOKEN_KEY)).toBeNull();
    });

    it('cerrar sesión borra el token y protege las pantallas', async () => {
        emptyApi();
        saveToken(fakeToken());
        const router = renderApp('/products');

        await userEvent.click(screen.getByRole('button', { name: 'Cerrar sesión' }));
        await waitFor(() => expect(router.state.location.pathname).toBe('/login'));
        await act(() => router.navigate('/products'));

        expect(localStorage.getItem(TOKEN_KEY)).toBeNull();
        expect(router.state.location.pathname).toBe('/login');
        expect(screen.queryByRole('status')).toBeNull();
    });

    it('un 401 de la API lleva al inicio de sesión con el aviso', async () => {
        emptyApi();
        saveToken(fakeToken());
        renderApp('/products');
        fakeApi(() => [401]);

        await act(() => http.get('/products/bulk-loads/1').catch(() => undefined));

        expect((await screen.findByRole('status')).textContent).toContain('La sesión venció');
    });
});
