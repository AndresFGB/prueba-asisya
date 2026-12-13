import { useCallback, useEffect, useState } from 'react';
import { toApiError, type ApiError } from '../api/errors';

/** Carga un recurso y aborta la petición anterior, para que una respuesta lenta no pise a la nueva. */
export function useResource<T>(load: (signal: AbortSignal) => Promise<T>) {
    const [state, setState] = useState<{ data?: T; error?: ApiError }>({});
    const [version, setVersion] = useState(0);

    useEffect(() => {
        const controller = new AbortController();
        load(controller.signal).then(
            (data) => {
                if (!controller.signal.aborted) {
                    setState({ data });
                }
            },
            (error: unknown) => {
                if (!controller.signal.aborted) {
                    setState({ error: toApiError(error) });
                }
            },
        );
        return () => controller.abort();
    }, [load, version]);

    const reload = useCallback(() => setVersion((current) => current + 1), []);

    return { ...state, reload };
}
