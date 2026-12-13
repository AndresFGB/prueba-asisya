import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it } from 'vitest';
import { saveToken } from '../auth/tokenStorage';
import { fakeApi } from '../test/fakeApi';
import { fakeToken } from '../test/fakeToken';
import { renderApp } from '../test/renderApp';

const event = {
    auditId: 7,
    userName: 'admin',
    action: 'Actualizar',
    entityType: 'Producto',
    entityId: '3',
    occurredAt: '2026-12-13T15:00:00Z',
    ipAddress: '10.0.0.1',
    userAgent: 'Firefox',
    correlationId: 'abc',
    instance: 'api-1',
    oldValues: { unitPrice: 100 },
    newValues: { unitPrice: 150 },
    reason: 'ajuste',
    result: 'Éxito',
};

describe('AuditPage', () => {
    beforeEach(() => saveToken(fakeToken()));

    it('filtra y muestra los valores antes y después', async () => {
        const requests = fakeApi(() => [
            200,
            { items: [event], page: 1, totalPages: 1, totalCount: 1 },
        ]);
        const router = renderApp('/audit');

        await userEvent.click(await screen.findByRole('button', { name: 'Ver evento 7' }));
        expect(screen.getByRole('cell', { name: '100' })).toBeDefined();
        expect(screen.getByRole('cell', { name: '150' })).toBeDefined();
        expect(screen.getByText('Motivo: ajuste')).toBeDefined();

        await userEvent.selectOptions(screen.getByLabelText('Acción'), 'Eliminar');

        await waitFor(() => expect(router.state.location.search).toBe('?action=Eliminar'));
        await waitFor(() => expect(String(requests.at(-1)!.params)).toBe('action=Eliminar'));
    });
});
