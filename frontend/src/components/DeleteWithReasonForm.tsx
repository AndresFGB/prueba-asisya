import { useState, type FormEvent } from 'react';
import { toApiError } from '../api/errors';
import { Field } from './Field';

interface DeleteWithReasonFormProps {
    label: string;
    question: string;
    remove: (reason: string) => Promise<unknown>;
    onDeleted: () => void;
    onCancel: () => void;
}

/** Confirmación con el motivo obligatorio (R25F). Si la API rechaza, muestra por qué. */
export function DeleteWithReasonForm({
    label,
    question,
    remove,
    onDeleted,
    onCancel,
}: DeleteWithReasonFormProps) {
    const [reason, setReason] = useState('');
    const [error, setError] = useState('');
    const [failure, setFailure] = useState('');
    const [sending, setSending] = useState(false);

    const submit = async (event: FormEvent) => {
        event.preventDefault();
        setFailure('');
        if (!reason.trim()) {
            setError('El motivo es obligatorio.');
            return;
        }

        setSending(true);
        try {
            await remove(reason.trim());
            onDeleted();
        } catch (caught) {
            setFailure(toApiError(caught).message);
            setSending(false);
        }
    };

    return (
        <form className="form my-6 max-w-2xl" onSubmit={submit} aria-label={label}>
            <p>{question}</p>
            <Field id="reason" label="Motivo" error={error}>
                <input
                    id="reason"
                    maxLength={200}
                    autoFocus
                    value={reason}
                    onChange={(event) => {
                        setReason(event.target.value);
                        setError('');
                    }}
                />
            </Field>
            {failure && (
                <p className="error" role="alert">
                    {failure}
                </p>
            )}
            <button type="submit" disabled={sending}>
                Confirmar eliminación
            </button>
            <button type="button" className="button-secondary" onClick={onCancel}>
                Cancelar
            </button>
        </form>
    );
}
