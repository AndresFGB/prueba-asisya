import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it } from 'vitest';
import { saveToken } from '../auth/tokenStorage';
import { fakeApi } from '../test/fakeApi';
import { fakeToken } from '../test/fakeToken';
import { renderApp } from '../test/renderApp';

const summary = {
    orderId: 12,
    orderDate: '2026-12-13T15:00:00Z',
    status: 'Pendiente',
    customerName: 'Andes Tec',
    employeeName: 'Julián Peña',
};

describe('OrderListPage', () => {
    beforeEach(() => saveToken(fakeToken()));

    it('lista las órdenes y envía los filtros de la URL', async () => {
        const requests = fakeApi((r) => {
            if (r.url === '/employees') {
                return [200, [{ employeeId: 2, firstName: 'Julián', lastName: 'Peña' }]];
            }
            return r.url === '/orders'
                ? [200, { items: [summary], page: 1, totalPages: 1, totalCount: 1 }]
                : [200, { items: [] }];
        });
        const router = renderApp('/orders?page=2');

        expect(await screen.findByRole('link', { name: 'Orden 12' })).toBeDefined();
        await userEvent.selectOptions(screen.getByLabelText('Estado'), 'Despachada');
        await screen.findByRole('option', { name: 'Julián Peña' });
        await userEvent.selectOptions(screen.getByLabelText('Vendedor'), 'Julián Peña');

        await waitFor(() =>
            expect(router.state.location.search).toBe('?status=Despachada&employeeId=2'),
        );
        const last = requests.filter((r) => r.url === '/orders').at(-1)!;
        expect(String(last.params)).toBe('status=Despachada&employeeId=2');
    });
});
