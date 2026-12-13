import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it } from 'vitest';
import { saveToken } from '../auth/tokenStorage';
import { fakeApi } from '../test/fakeApi';
import { fakeToken } from '../test/fakeToken';
import { renderApp } from '../test/renderApp';

const line = {
    productId: 7,
    productName: 'Rack',
    unitPrice: 10,
    quantity: 2,
    discount: 0,
    lineTotal: 20,
};

const order = (status: string) => ({
    orderId: 12,
    orderDate: '2026-12-13T15:00:00Z',
    status,
    customerName: 'Andes Tec',
    employeeName: 'Julián Peña',
    shippedDate: status === 'Despachada' ? '2026-12-14T10:00:00Z' : null,
    shipperName: status === 'Despachada' ? 'Envíos Cóndor' : null,
    lines: [line],
    total: 20,
});

/** La orden cambia de estado con la primera escritura. */
function api(before: string, after = before, write: [number, unknown?] = [200]) {
    let status = before;
    return fakeApi((r) => {
        if (r.method === 'post') {
            status = after;
            return write;
        }
        return r.url === '/shippers'
            ? [200, [{ shipperId: 3, companyName: 'Envíos Cóndor' }]]
            : [200, order(status)];
    });
}

const button = (name: string) => screen.queryByRole('button', { name });

describe('OrderDetailPage', () => {
    beforeEach(() => saveToken(fakeToken()));

    it('despacha una pendiente con la transportadora elegida', async () => {
        const requests = api('Pendiente', 'Despachada');
        renderApp('/orders/12');

        await screen.findByRole('button', { name: 'Despachar' });
        expect(button('Cancelar')).not.toBeNull();
        await userEvent.click(button('Despachar')!);
        expect(screen.getByRole('alert').textContent).toBe('Elija una transportadora.');
        await screen.findByRole('option', { name: 'Envíos Cóndor' });
        await userEvent.selectOptions(screen.getByLabelText('Transportadora'), 'Envíos Cóndor');
        await userEvent.click(button('Despachar')!);

        await waitFor(() => expect(button('Despachar')).toBeNull());
        const post = requests.find((r) => r.method === 'post')!;
        expect(post.url).toBe('/orders/12/ship');
        expect(JSON.parse(post.data)).toEqual({ shipperId: 3 });
    });

    it.each(['Despachada', 'Cancelada'])('una orden %s no muestra acciones', async (status) => {
        api(status);
        renderApp('/orders/12');

        expect(await screen.findByText('Total: 20.00')).toBeDefined();
        expect(button('Despachar')).toBeNull();
        expect(button('Cancelar')).toBeNull();
    });

    it('muestra el rechazo de la API al cancelar y actualiza el estado', async () => {
        const requests = api('Pendiente', 'Despachada', [
            409,
            { title: 'La orden ya no está pendiente.' },
        ]);
        renderApp('/orders/12');

        await userEvent.click(await screen.findByRole('button', { name: 'Cancelar' }));

        expect((await screen.findByRole('alert')).textContent).toBe(
            'La orden ya no está pendiente.',
        );
        await waitFor(() => expect(button('Cancelar')).toBeNull());
        expect(requests.find((r) => r.method === 'post')!.url).toBe('/orders/12/cancel');
    });
});
