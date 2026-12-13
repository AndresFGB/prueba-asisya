export const TOKEN_KEY = 'catalog.token';

type Listener = () => void;

const listeners = new Set<Listener>();
let expired = false;

export const getToken = () => localStorage.getItem(TOKEN_KEY);

/** La última sesión terminó porque venció, no porque el administrador la cerrara (R44F). */
export const sessionExpired = () => expired;

export function subscribe(listener: Listener) {
    listeners.add(listener);
    return () => {
        listeners.delete(listener);
    };
}

export function saveToken(token: string) {
    localStorage.setItem(TOKEN_KEY, token);
    expired = false;
    listeners.forEach((listener) => listener());
}

export function endSession({ becauseExpired = false } = {}) {
    localStorage.removeItem(TOKEN_KEY);
    expired = becauseExpired;
    listeners.forEach((listener) => listener());
}

/** Lee `exp` del JWT. Un token ilegible no se da por vencido: la API lo rechazará con 401. */
export function isExpired(token: string, now = Date.now()) {
    try {
        const payload = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
        const { exp } = JSON.parse(atob(payload)) as { exp?: unknown };
        return typeof exp === 'number' && exp * 1000 <= now;
    } catch {
        return false;
    }
}
