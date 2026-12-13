import axios from 'axios';

export interface ApiError {
    message: string;
    /** Errores por campo, con el nombre en camelCase como en los formularios. */
    fieldErrors: Record<string, string>;
    /** El registro cambió desde que se leyó (R51F). */
    stale?: boolean;
}

interface ProblemDetails {
    type?: string;
    title?: string;
    errors?: Record<string, string[]>;
}

export function toApiError(error: unknown): ApiError {
    if (!axios.isAxiosError<ProblemDetails>(error) || !error.response) {
        return { message: 'No fue posible comunicarse con la API.', fieldErrors: {} };
    }

    const { status, data } = error.response;
    const fieldErrors: Record<string, string> = {};
    for (const [key, messages] of Object.entries(data?.errors ?? {})) {
        const name = key.replace(/^\$\./, '');
        fieldErrors[name.charAt(0).toLowerCase() + name.slice(1)] = messages.join(' ');
    }

    if (Object.keys(fieldErrors).length > 0) {
        return { message: Object.values(fieldErrors).join(' '), fieldErrors };
    }

    const fallback =
        status === 429
            ? 'Demasiadas solicitudes. Espere un momento.'
            : `La API respondió con un error (${status}).`;
    const stale = data?.type === 'urn:catalog:stale-data';
    return { message: data?.title ?? fallback, fieldErrors, ...(stale && { stale }) };
}
