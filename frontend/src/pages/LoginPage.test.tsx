import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';
import { endSession, TOKEN_KEY } from '../auth/tokenStorage';
import { fakeApi } from '../test/fakeApi';
import { fakeToken } from '../test/fakeToken';
import { renderApp } from '../test/renderApp';

async function signIn(password: string) {
    await userEvent.type(screen.getByLabelText('Usuario'), 'admin');
    await userEvent.type(screen.getByLabelText('Contraseña'), password);
    await userEvent.click(screen.getByRole('button', { name: 'Entrar' }));
}

describe('LoginPage', () => {
    it('con credenciales válidas guarda el token y va al listado', async () => {
        const accessToken = fakeToken();
        const requests = fakeApi((r) =>
            r.url === '/auth/login'
                ? [200, { accessToken }]
                : [200, { items: [], page: 1, totalPages: 0, totalCount: 0 }],
        );
        const router = renderApp('/login');

        await signIn('secreta123');

        await waitFor(() => expect(router.state.location.pathname).toBe('/products'));
        expect(localStorage.getItem(TOKEN_KEY)).toBe(accessToken);
        expect(JSON.parse(requests[0].data)).toEqual({ userName: 'admin', password: 'secreta123' });
    });

    it('con credenciales inválidas muestra el error y permanece', async () => {
        fakeApi(() => [401, { title: 'Usuario o contraseña inválidos.' }]);
        const router = renderApp('/login');

        await signIn('mala');

        expect((await screen.findByRole('alert')).textContent).toBe(
            'Usuario o contraseña inválidos.',
        );
        expect(router.state.location.pathname).toBe('/login');
        expect(localStorage.getItem(TOKEN_KEY)).toBeNull();
    });

    it('avisa cuando la sesión venció', () => {
        endSession({ becauseExpired: true });

        renderApp('/login');

        expect(screen.getByRole('status').textContent).toContain('La sesión venció');
    });
});
