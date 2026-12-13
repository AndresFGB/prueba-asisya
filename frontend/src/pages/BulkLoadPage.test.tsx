import { act, fireEvent, render, screen } from '@testing-library/react';
import { createMemoryRouter } from 'react-router';
import { RouterProvider } from 'react-router/dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { routes } from '../App';
import type { BulkLoad } from '../api/bulkLoads';
import { saveToken } from '../auth/tokenStorage';
import { fakeApi } from '../test/fakeApi';
import { fakeToken } from '../test/fakeToken';

const load = (status: BulkLoad['status'], inserted: number) => ({
    bulkLoadId: 3,
    status,
    inserted,
    requested: 100000,
});

const advance = (milliseconds = 0) => act(() => vi.advanceTimersByTimeAsync(milliseconds));

const open = async (path: string) => {
    render(<RouterProvider router={createMemoryRouter(routes, { initialEntries: [path] })} />);
    await advance();
};

const generate = async (count: string) => {
    fireEvent.change(screen.getByLabelText('Cantidad de productos'), { target: { value: count } });
    fireEvent.click(screen.getByRole('button', { name: 'Generar' }));
    await advance();
};

describe('BulkLoadPage', () => {
    beforeEach(() => {
        vi.useFakeTimers();
        saveToken(fakeToken());
    });
    afterEach(() => vi.useRealTimers());

    it('consulta cada 2 s hasta completar y deja de consultar', async () => {
        const states = [load('Pendiente', 0), load('EnProceso', 45000), load('Completada', 100000)];
        const requests = fakeApi((r) =>
            r.method === 'post' ? [202, states[0]] : [200, states.shift()],
        );
        await open('/bulk-loads');

        await generate('100000');
        expect(screen.getByRole('status').textContent).toContain('Pendiente: 0 %');
        await advance(2000);
        expect(screen.getByRole('status').textContent).toContain('En proceso: 45 %');
        await advance(2000);
        expect(screen.getByRole('status').textContent).toBe(
            'Completada: 100 % (100000 de 100000 productos insertados)',
        );
        await advance(10000);

        expect(requests.filter((r) => r.method === 'get')).toHaveLength(3);
        expect(JSON.parse(requests[0].data)).toEqual({ count: 100000 });
    });

    it('muestra una carga fallida y deja de consultar', async () => {
        const requests = fakeApi(() => [200, load('Fallida', 5000)]);

        await open('/bulk-loads/3');
        await advance(10000);

        expect(screen.getByRole('status').textContent).toContain('Fallida: 5 %');
        expect(requests).toHaveLength(1);
    });

    it('reintenta tras un fallo pasajero', async () => {
        const replies: [number, unknown?][] = [[500], [200, load('Completada', 100000)]];
        fakeApi(() => replies.shift()!);

        await open('/bulk-loads/3');
        expect(screen.getByRole('alert').textContent).toContain('500');
        await advance(2000);

        expect(screen.queryByRole('alert')).toBeNull();
        expect(screen.getByRole('status').textContent).toContain('Completada');
    });

    it('no envía una cantidad inválida', async () => {
        const requests = fakeApi(() => [200]);
        await open('/bulk-loads');

        await generate('0');

        expect(screen.getByText('Debe generar al menos un producto.')).toBeDefined();
        expect(requests).toHaveLength(0);
    });

    it('muestra por qué la API rechaza la solicitud y no muestra avance', async () => {
        fakeApi(() => [409, { title: 'Deben existir las categorías SERVIDORES y CLOUD.' }]);
        await open('/bulk-loads');

        await generate('10');

        expect(screen.getByRole('alert').textContent).toContain('SERVIDORES y CLOUD');
        expect(screen.queryByRole('progressbar')).toBeNull();
    });
});
