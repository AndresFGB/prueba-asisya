import axios from 'axios';
import { useCallback, useEffect, useState } from 'react';
import { toApiError } from '../api/errors';

const POLL_MILLISECONDS = 2000;

/**
 * Consulta cada pocos segundos, sin peticiones solapadas, mientras lo recibido siga activo (R47F,
 * R78F). `load` e `isActive` deben ser estables entre renderizados.
 */
export function usePolling<T>(
    load: (signal: AbortSignal) => Promise<T>,
    isActive: (data: T) => boolean,
) {
    const [state, setState] = useState<{ data?: T; error?: string }>({});
    const [round, setRound] = useState(0);

    useEffect(() => {
        const controller = new AbortController();
        let timer: ReturnType<typeof setTimeout>;

        const poll = async () => {
            try {
                const data = await load(controller.signal);
                if (controller.signal.aborted) {
                    return;
                }
                setState({ data });
                if (!isActive(data)) {
                    return;
                }
            } catch (failure) {
                if (controller.signal.aborted) {
                    return;
                }
                setState((previous) => ({ ...previous, error: toApiError(failure).message }));
                // Lo inexistente o inválido no se arregla reintentando.
                const status = axios.isAxiosError(failure) ? failure.response?.status : undefined;
                if (status === 400 || status === 404) {
                    return;
                }
            }
            timer = setTimeout(poll, POLL_MILLISECONDS);
        };

        void poll();

        return () => {
            controller.abort();
            clearTimeout(timer);
        };
    }, [load, isActive, round]);

    const refresh = useCallback(() => setRound((current) => current + 1), []);

    return { ...state, refresh };
}
