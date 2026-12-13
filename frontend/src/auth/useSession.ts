import { useSyncExternalStore } from 'react';
import { getToken, sessionExpired, subscribe } from './tokenStorage';

export function useSession() {
    return {
        token: useSyncExternalStore(subscribe, getToken),
        expired: useSyncExternalStore(subscribe, sessionExpired),
    };
}
