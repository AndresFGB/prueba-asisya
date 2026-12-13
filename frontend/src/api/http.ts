import axios, { CanceledError } from 'axios';
import { endSession, getToken, isExpired } from '../auth/tokenStorage';

export const LOGIN_URL = '/auth/login';

/** Pide saltar la caché de la API: se va a editar lo que llegue (R51F). */
export const NO_CACHE = { 'Cache-Control': 'no-cache' };

/** Única instancia de axios de la SPA (R16F, R44F). */
export const http = axios.create({ baseURL: '/api' });

http.interceptors.request.use((config) => {
    const token = getToken();
    if (!token) {
        return config;
    }

    // Los GET públicos no responden 401 con un token vencido: se comprueba antes de enviar.
    if (isExpired(token)) {
        endSession({ becauseExpired: true });
        if (config.url === LOGIN_URL) {
            return config;
        }
        throw new CanceledError('La sesión venció.');
    }

    config.headers.Authorization = `Bearer ${token}`;
    return config;
});

http.interceptors.response.use(undefined, (error: unknown) => {
    if (axios.isAxiosError(error) && error.response?.status === 401) {
        const token = getToken();
        // Solo si la petición llevaba el token vigente: ni el 401 del login ni el de una sesión anterior.
        if (token && error.config?.url !== LOGIN_URL) {
            if (error.config?.headers.Authorization === `Bearer ${token}`) {
                endSession({ becauseExpired: true });
            }
        }
    }
    return Promise.reject(error);
});
