import { fireEvent, screen, waitFor } from '@testing-library/react';
import { beforeEach, describe, expect, it } from 'vitest';
import { saveToken } from '../auth/tokenStorage';
import { fakeApi } from '../test/fakeApi';
import { fakeToken } from '../test/fakeToken';
import { renderApp } from '../test/renderApp';

describe('ReportsPage', () => {
    beforeEach(() => saveToken(fakeToken()));

    it('cambiar el rango de fechas actualiza ambos reportes', async () => {
        const requests = fakeApi((r) => {
            const since = (r.params as URLSearchParams | undefined)?.get('from');
            if (r.url === '/reports/top-products') {
                const name = since ? 'Servidor nuevo' : 'Servidor';
                return [200, [{ productId: 1, productName: name, unitsSold: 5 }]];
            }
            if (r.url === '/reports/sales-by-employee') {
                const total = since ? 20 : 100;
                return [200, [{ employeeId: 2, employeeName: 'Julián', orderCount: 1, total }]];
            }
            return r.url === '/categories' ? [200, []] : [200, { items: [] }];
        });
        renderApp('/reports?top=20');

        expect(await screen.findByRole('cell', { name: 'Servidor' })).toBeDefined();
        expect(await screen.findByRole('cell', { name: /^\$\s100$/ })).toBeDefined();
        fireEvent.change(screen.getByLabelText('Desde'), { target: { value: '2026-12-01' } });

        expect(await screen.findByRole('cell', { name: 'Servidor nuevo' })).toBeDefined();
        expect(await screen.findByRole('cell', { name: /^\$\s20$/ })).toBeDefined();
        const last = (url: string) => String(requests.filter((r) => r.url === url).at(-1)!.params);
        await waitFor(() => {
            expect(last('/reports/top-products')).toBe('top=20&from=2026-12-01');
            expect(last('/reports/sales-by-employee')).toBe('from=2026-12-01');
        });
    });

    it('muestra el mensaje con el que la API rechaza los filtros', async () => {
        fakeApi((r) => {
            if (r.url?.startsWith('/reports')) {
                return [400, { errors: { To: ['El rango no es válido.'] } }];
            }
            return r.url === '/categories' ? [200, []] : [200, { items: [] }];
        });
        renderApp('/reports?from=2026-12-02&to=2026-12-01');

        expect(await screen.findAllByRole('alert')).toHaveLength(2);
    });
});
