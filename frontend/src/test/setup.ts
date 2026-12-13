import { cleanup } from '@testing-library/react';
import { afterEach } from 'vitest';
import { http } from '../api/http';
import { endSession } from '../auth/tokenStorage';

const adapter = http.defaults.adapter;

afterEach(() => {
    cleanup();
    endSession();
    localStorage.clear();
    http.defaults.adapter = adapter;
});
