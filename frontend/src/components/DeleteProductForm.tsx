import { useState, type FormEvent } from 'react';
import { toApiError } from '../api/errors';
import { deleteProduct, type Product } from '../api/products';
import { Field } from './Field';

interface DeleteProductFormProps {
    product: Product;
    onDeleted: () => void;
    onCancel: () => void;
}

/** Confirmación con el motivo obligatorio (R49F). */
export function DeleteProductForm({ product, onDeleted, onCancel }: DeleteProductFormProps) {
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
            await deleteProduct(product.productId, reason.trim());
            onDeleted();
        } catch (caught) {
            setFailure(toApiError(caught).message);
            setSending(false);
        }
    };

    return (
        <form className="form my-6 max-w-2xl" onSubmit={submit} aria-label="Eliminar producto">
            <p>¿Eliminar «{product.productName}»? Esta acción no se puede deshacer.</p>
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
