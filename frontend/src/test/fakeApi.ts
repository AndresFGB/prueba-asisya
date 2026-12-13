import { AxiosError, type InternalAxiosRequestConfig } from 'axios';
import { http } from '../api/http';

type Reply = [status: number, data?: unknown];

/** Sustituye el transporte de axios: los interceptores reales se siguen ejecutando. */
export function fakeApi(handler: (request: InternalAxiosRequestConfig) => Reply | Promise<Reply>) {
    const requests: InternalAxiosRequestConfig[] = [];

    http.defaults.adapter = async (config) => {
        requests.push(config);
        const [status, data] = await handler(config);
        const response = { data, status, statusText: '', headers: {}, config };
        if (status >= 400) {
            throw new AxiosError(
                'Error de la API',
                'ERR_BAD_RESPONSE',
                config,
                undefined,
                response,
            );
        }
        return response;
    };

    return requests;
}
