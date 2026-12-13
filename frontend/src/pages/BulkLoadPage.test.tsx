import { act, fireEvent, render, screen, within } from '@testing-library/react';
import type { InternalAxiosRequestConfig } from 'axios';
import { createMemoryRouter } from 'react-router';
import { RouterProvider } from 'react-router/dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { routes } from '../App';
import type { BulkLoad, BulkLoadStatus } from '../api/bulkLoads';
import { saveToken } from '../auth/tokenStorage';
import { fakeApi } from '../test/fakeApi';
import { fakeToken } from '../test/fakeToken';

const load = (status: BulkLoadStatus, inserted: number, more: Partial<BulkLoad> = {}) => ({
    bulkLoadId: 3,
    status,
    target: 'Productos',
    inserted,
    failed: 0,
    requested: 100000,
    requestedAt: '2026-12-13T10:00:00Z',
    errors: [],
    ...more,
});

const pageOf = (...items: unknown[]) => ({
    items,
    page: 1,
    totalPages: 1,
    totalCount: items.length,
    maxProducts: 100000,
});

const isList = (r: InternalAxiosRequestConfig) =>
    r.method === 'get' && r.url === '/products/bulk-loads';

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

const click = async (name: string) => {
    fireEvent.click(screen.getByRole('button', { name }));
    await advance();
};

const rowButtons = (id: number) =>
    within(screen.getByRole('link', { name: `Carga ${id}` }).closest('tr')!)
        .queryAllByRole('button')
        .map((button) => button.textContent);

describe('BulkLoadPage', () => {
    beforeEach(() => {
        vi.useFakeTimers();
        saveToken(fakeToken());
    });
    afterEach(() => vi.useRealTimers());

    it('lanza una carga, la muestra, sigue su avance cada 2 s y deja de consultar', async () => {
        let current: unknown;
        const requests = fakeApi((r) => {
            if (r.method === 'post') {
                current = load('Pendiente', 0);
                return [202, current];
            }
            return [200, isList(r) ? pageOf(...(current ? [current] : [])) : current];
        });
        await open('/bulk-loads');

        await generate('100000');
        expect(screen.getByRole('status').textContent).toContain('Pendiente: 0 %');
        expect(screen.getByRole('link', { name: 'Carga 3' })).toBeDefined();
        current = load('EnProceso', 45000);
        await advance(2000);
        expect(screen.getByRole('status').textContent).toContain('En proceso: 45 %');
        current = load('Completada', 100000);
        await advance(2000);
        expect(screen.getByRole('status').textContent).toBe(
            'Completada: 100 % (100000 de 100000 productos insertados)',
        );
        const sent = requests.length;
        await advance(10000);

        expect(requests).toHaveLength(sent);
        const post = requests.find((r) => r.method === 'post')!;
        expect(JSON.parse(post.data)).toEqual({ count: 100000 });
    });

    it('reintenta la consulta tras un fallo pasajero', async () => {
        let attempts = 0;
        fakeApi((r) => {
            if (isList(r)) {
                return [200, pageOf()];
            }
            attempts += 1;
            return attempts === 1 ? [500] : [200, load('Completada', 100000)];
        });

        await open('/bulk-loads/3');
        expect(screen.getByRole('alert').textContent).toContain('500');
        await advance(2000);

        expect(screen.queryByRole('alert')).toBeNull();
        expect(screen.getByRole('status').textContent).toContain('Completada');
    });

    it('muestra los errores de una carga', async () => {
        const failed = load('Parcial', 95000, {
            failed: 1,
            errors: [
                {
                    position: 7342,
                    batchNumber: 2,
                    field: 'ProductName',
                    code: '22001',
                    message: 'valor demasiado largo',
                },
            ],
        });
        fakeApi((r) => [200, isList(r) ? pageOf(failed) : failed]);

        await open('/bulk-loads/3');

        expect(screen.getByRole('cell', { name: '7342' })).toBeDefined();
        expect(screen.getByRole('cell', { name: 'valor demasiado largo' })).toBeDefined();
    });

    it('no envía una cantidad fuera de rango', async () => {
        const requests = fakeApi(() => [200, pageOf()]);
        await open('/bulk-loads');

        await generate('0');
        expect(screen.getByText('Debe generar al menos un producto.')).toBeDefined();
        await generate('100001');
        expect(screen.getByText('No puede superar 100000.')).toBeDefined();

        expect(requests.filter((r) => r.method === 'post')).toHaveLength(0);
    });

    it('muestra por qué la API rechaza la solicitud y no muestra avance', async () => {
        fakeApi((r) =>
            r.method === 'post'
                ? [409, { title: 'Deben existir las categorías SERVIDORES y CLOUD.' }]
                : [200, pageOf()],
        );
        await open('/bulk-loads');

        await generate('10');

        expect(screen.getByRole('alert').textContent).toContain('SERVIDORES y CLOUD');
        expect(screen.queryByRole('progressbar')).toBeNull();
    });

    it('ofrece en cada carga solo las acciones de su estado', async () => {
        const of = (bulkLoadId: number, status: BulkLoadStatus, target?: BulkLoad['target']) =>
            load(status, 0, { bulkLoadId, ...(target && { target }) });
        fakeApi(() => [
            200,
            pageOf(
                of(1, 'Completada'),
                of(2, 'EnProceso'),
                of(3, 'Parcial'),
                of(4, 'Deshecha'),
                of(5, 'Completada', 'Ordenes'),
            ),
        ]);

        await open('/bulk-loads');

        expect(rowButtons(1)).toEqual(['Deshacer']);
        expect(rowButtons(2)).toEqual(['Cancelar']);
        expect(rowButtons(3)).toEqual(['Reintentar', 'Deshacer']);
        expect(rowButtons(4)).toEqual([]);
        expect(rowButtons(5)).toEqual([]);
    });

    it('cancela una carga y vuelve a consultar', async () => {
        let current = load('EnProceso', 500);
        const requests = fakeApi((r) => {
            if (r.method === 'post') {
                current = load('Cancelada', 500);
                return [200, current];
            }
            return [200, pageOf(current)];
        });
        await open('/bulk-loads');

        await click('Cancelar carga 3');

        expect(requests.find((r) => r.method === 'post')!.url).toBe(
            '/products/bulk-loads/3/cancel',
        );
        expect(screen.getByRole('cell', { name: 'Cancelada' })).toBeDefined();
    });

    it('no deshace sin motivo y con motivo informa los dos conteos', async () => {
        const requests = fakeApi((r) =>
            r.method === 'delete'
                ? [200, { deleted: 97, discontinued: 3 }]
                : [200, pageOf(load('Completada', 100))],
        );
        await open('/bulk-loads');

        await click('Deshacer carga 3');
        await click('Confirmar eliminación');
        expect(screen.getByText('El motivo es obligatorio.')).toBeDefined();
        expect(requests.filter((r) => r.method === 'delete')).toHaveLength(0);
        fireEvent.change(screen.getByLabelText('Motivo'), { target: { value: 'equivocada' } });
        await click('Confirmar eliminación');

        expect(requests.find((r) => r.method === 'delete')!.params).toEqual({
            reason: 'equivocada',
        });
        expect(screen.getByText(/97 productos eliminados y 3 descontinuados/)).toBeDefined();
    });

    const upload = async (name: string) => {
        const file = new File(['ProductName,CategoryId\nx,1\n'], name);
        fireEvent.change(screen.getByLabelText('Archivo CSV'), { target: { files: [file] } });
        fireEvent.submit(screen.getByRole('form', { name: 'Importar CSV' }));
        await advance();
    };

    it('sube un CSV y muestra la carga que resulta', async () => {
        let current: unknown;
        const requests = fakeApi((r) => {
            if (r.method === 'post') {
                current = load('Pendiente', 0);
                return [202, current];
            }
            return [200, isList(r) ? pageOf(...(current ? [current] : [])) : current];
        });
        await open('/bulk-loads');

        await upload('datos.CSV');

        const post = requests.find((r) => r.method === 'post')!;
        expect(post.url).toBe('/products/bulk-loads/import');
        expect((post.data as FormData).get('file')).toBeInstanceOf(File);
        expect(screen.getByRole('link', { name: 'Carga 3' })).toBeDefined();
        expect(screen.getByRole('status').textContent).toContain('Pendiente: 0 %');
    });

    it('no envía un archivo de otra extensión y explica el rechazo de la API', async () => {
        const requests = fakeApi((r) =>
            r.method === 'post'
                ? [400, { errors: { file: ['Faltan las columnas: CategoryId.'] } }]
                : [200, pageOf()],
        );
        await open('/bulk-loads');

        await upload('datos.xlsx');
        expect(screen.getByText('Elija un archivo .csv.')).toBeDefined();
        expect(requests.filter((r) => r.method === 'post')).toHaveLength(0);

        await upload('datos.csv');
        expect(screen.getByText('Faltan las columnas: CategoryId.')).toBeDefined();
    });
});
