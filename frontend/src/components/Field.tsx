import type { ReactNode } from 'react';

interface FieldProps {
    id: string;
    label: string;
    error?: string;
    children: ReactNode;
}

/** Etiqueta, control y mensaje junto al campo. */
export function Field({ id, label, error, children }: FieldProps) {
    return (
        <div className="field">
            <label htmlFor={id}>{label}</label>
            {children}
            {error && (
                <span className="error" role="alert">
                    {error}
                </span>
            )}
        </div>
    );
}
