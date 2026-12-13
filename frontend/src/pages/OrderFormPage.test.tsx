import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it } from 'vitest';
import { saveToken } from '../auth/tokenStorage';
import { fakeApi } from '../test/fakeApi';
import { fakeToken } from '../test/fakeToken';
import { renderApp } from '../test/renderApp';

const order = {
    orderId: 12,
    orderDate: '2026-12-13T15:00:00Z',
    status: 'Pendiente',
    customerName: 'Andes Tec',
    employeeName: 'Julián Peña',
    shippedDate: null,
    shipperName: null,
    lines: [],
    total: 20,
};

function api(write: [number, unknown?]) {
    return fakeApi((r) => {
        if (r.method === 'post') {
            return write;
        }
        switch (r.url) {
            case '/employees':
                return [200, [{ employeeId: 2, firstName: 'Julián', lastName: 'Peña' }]];
            case '/customers':
                return [200, { items: [{ customerId: 4, companyName: 'Andes Tec' }] }];
            case '/products':
                return [200, { items: [{ productId: 7, productName: 'Rack', unitPrice: 10 }] }];
            case '/shippers':
                return [200, []];
            default:
                return [200, order];
        }
    });
}

async function fill(quantity: string) {
    await screen.findByLabelText('Vendedor');
    await screen.findByRole('option', { name: 'Andes Tec' });
    await userEvent.selectOptions(screen.getByLabelText('Cliente'), 'Andes Tec');
    await userEvent.selectOptions(screen.getByLabelText('Vendedor'), 'Julián Peña');
    await screen.findByRole('option', { name: 'Rack (#7)' });
    await userEvent.selectOptions(screen.getByLabelText('Producto'), 'Rack (#7)');
    const input = screen.getByLabelText('Cantidad de Rack');
    await userEvent.clear(input);
    await userEvent.type(input, quantity);
    await userEvent.click(screen.getByRole('button', { name: 'Registrar orden' }));
}

describe('OrderFormPage', () => {
    beforeEach(() => saveToken(fakeToken()));

    it('calcula el total, registra la orden y muestra su detalle', async () => {
        const requests = api([201, order]);
        const router = renderApp('/orders/new');

        await fill('2');

        await waitFor(() => expect(router.state.location.pathname).toBe('/orders/12'));
        const post = requests.find((r) => r.method === 'post')!;
        expect(JSON.parse(post.data)).toEqual({
            customerId: 4,
            employeeId: 2,
            lines: [{ productId: 7, quantity: 2 }],
        });
    });

    it('con cantidad cero no envía', async () => {
        const requests = api([201, order]);
        renderApp('/orders/new');

        await fill('0');

        expect(screen.getByText('La cantidad debe ser un entero mayor que cero.')).toBeDefined();
        expect(requests.filter((r) => r.method === 'post')).toHaveLength(0);
    });

    it('muestra el error de la API y no da la orden por creada', async () => {
        const title = 'No hay existencias suficientes del producto 7.';
        api([409, { title }]);
        const router = renderApp('/orders/new');

        await fill('99');

        expect((await screen.findByRole('alert')).textContent).toBe(title);
        expect(screen.getByText('Total: 990.00')).toBeDefined();
        expect(router.state.location.pathname).toBe('/orders/new');
    });
});
