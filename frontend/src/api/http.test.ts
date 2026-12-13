import { describe, expect, it } from 'vitest';
import { getToken, saveToken, sessionExpired } from '../auth/tokenStorage';
import { fakeApi } from '../test/fakeApi';
import { fakeToken } from '../test/fakeToken';
import { http, LOGIN_URL } from './http';

describe('http', () => {
    it('adjunta el token a cada petición', async () => {
        const token = fakeToken();
        saveToken(token);
        const requests = fakeApi(() => [200]);

        await http.get('/products');
        await http.post('/categories', {});

        expect(requests.map((r) => r.headers.Authorization)).toEqual([
            `Bearer ${token}`,
            `Bearer ${token}`,
        ]);
        expect(requests[0].baseURL).toBe('/api');
    });

    it('sin token no envía Authorization', async () => {
        const requests = fakeApi(() => [200]);

        await http.get('/products');

        expect(requests[0].headers.Authorization).toBeUndefined();
    });

    it('un 401 borra el token y marca la sesión como vencida', async () => {
        saveToken(fakeToken());
        fakeApi(() => [401]);

        await expect(http.post('/categories', {})).rejects.toThrow();

        expect(getToken()).toBeNull();
        expect(sessionExpired()).toBe(true);
    });

    it('el 401 del inicio de sesión no vence la sesión', async () => {
        saveToken(fakeToken());
        fakeApi(() => [401]);

        await expect(http.post(LOGIN_URL, {})).rejects.toThrow();

        expect(getToken()).not.toBeNull();
        expect(sessionExpired()).toBe(false);
    });

    it('un token expirado no se envía y vence la sesión', async () => {
        saveToken(fakeToken(Date.now() - 1000));
        const requests = fakeApi(() => [200]);

        await expect(http.get('/products')).rejects.toThrow('La sesión venció.');

        expect(requests).toHaveLength(0);
        expect(sessionExpired()).toBe(true);
    });
});
