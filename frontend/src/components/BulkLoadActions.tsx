import { useState } from 'react';
import { cancelBulkLoad, retryBulkLoad, type BulkLoad } from '../api/bulkLoads';
import { toApiError } from '../api/errors';
import { actionsFor } from '../bulkLoads/status';

interface BulkLoadActionsProps {
    load: BulkLoad;
    onChanged: () => void;
    onUndo: () => void;
    onFailure: (message: string) => void;
}

export function BulkLoadActions({ load, onChanged, onUndo, onFailure }: BulkLoadActionsProps) {
    const [sending, setSending] = useState(false);
    const actions = actionsFor(load);

    const send = async (action: (id: number) => Promise<void>) => {
        setSending(true);
        onFailure('');
        try {
            await action(load.bulkLoadId);
        } catch (error) {
            onFailure(toApiError(error).message);
        }
        setSending(false);
        // También tras un rechazo: la carga ya cambió de estado.
        onChanged();
    };

    const button = (label: string, onClick: () => void, disabled = sending) => (
        <button
            type="button"
            className="button-secondary"
            aria-label={`${label} carga ${load.bulkLoadId}`}
            disabled={disabled}
            onClick={onClick}
        >
            {label}
        </button>
    );

    return (
        <>
            {actions.cancel &&
                button(
                    'Cancelar',
                    () => void send(cancelBulkLoad),
                    sending || load.cancelRequested,
                )}
            {actions.retry && button('Reintentar', () => void send(retryBulkLoad))}
            {actions.undo && button('Deshacer', onUndo)}
        </>
    );
}
