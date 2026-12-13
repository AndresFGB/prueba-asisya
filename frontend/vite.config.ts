import react from '@vitejs/plugin-react';
import { defineConfig } from 'vitest/config';

export default defineConfig({
    plugins: [react()],
    build: {
        // Las librerías cambian menos que la aplicación: en un archivo aparte, el navegador las conserva.
        rolldownOptions: {
            output: { codeSplitting: { groups: [{ name: 'vendor', test: /node_modules/ }] } },
        },
    },
    server: {
        port: 5173,
        strictPort: true,
        // Mismo origen que la API, igual que detrás de Nginx.
        proxy: { '/api': 'http://localhost:5092' },
    },
    test: {
        environment: 'jsdom',
        setupFiles: ['./src/test/setup.ts'],
        restoreMocks: true,
        coverage: {
            include: ['src/**/*.{ts,tsx}'],
            exclude: ['src/test/**', 'src/**/*.test.{ts,tsx}'],
        },
    },
});
