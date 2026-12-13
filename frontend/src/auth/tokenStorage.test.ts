import { describe, expect, it, vi } from 'vitest';
import { fakeToken } from '../test/fakeToken';
import {
    endSession,
    getToken,
    isExpired,
    saveToken,
    sessionExpired,
    subscribe,
} from './tokenStorage';

describe('tokenStorage', () => {
    it('guarda en localStorage el token recibido y avisa', () => {
        const listener = vi.fn();
        const unsubscribe = subscribe(listener);

        saveToken('abc');

        expect(localStorage.getItem('catalog.token')).toBe('abc');
        expect(getToken()).toBe('abc');
        expect(listener).toHaveBeenCalledOnce();
        unsubscribe();
    });

    it('borra el token y recuerda si la sesión venció', () => {
        saveToken('abc');

        endSession({ becauseExpired: true });

        expect(getToken()).toBeNull();
        expect(sessionExpired()).toBe(true);
    });

    it('compara la expiración del JWT con el reloj dado', () => {
        const token = fakeToken(10_000);

        expect(isExpired(token, 9_999)).toBe(false);
        expect(isExpired(token, 10_000)).toBe(true);
        expect(isExpired('no-es-un-jwt', 10_000)).toBe(false);
    });
});
