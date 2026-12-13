import { useEffect } from 'react';
import { Navigate, Outlet, useLocation } from 'react-router';
import { endSession, isExpired } from './tokenStorage';
import { useSession } from './useSession';

/** Guarda de experiencia de usuario; la seguridad real está en la API (R17F). */
export function ProtectedRoute() {
    const { token } = useSession();
    // Se vuelve a evaluar en cada navegación.
    useLocation();
    const expired = token !== null && isExpired(token);

    useEffect(() => {
        if (expired) {
            endSession({ becauseExpired: true });
        }
    }, [expired]);

    return token === null || expired ? <Navigate to="/login" replace /> : <Outlet />;
}
