import { useRef, useState, type FormEvent } from 'react';
import { importProducts, type BulkLoad } from '../api/bulkLoads';
import { toApiError } from '../api/errors';
import { Field } from './Field';

/** Sube un CSV y entrega la carga registrada; otra extensión no se envía (R52F). */
export function ImportCsvForm({ onImported }: { onImported: (load: BulkLoad) => Promise<void> }) {
    const input = useRef<HTMLInputElement>(null);
    const [failure, setFailure] = useState('');
    const [sending, setSending] = useState(false);

    const submit = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        const form = event.currentTarget;
        const file = input.current?.files?.[0];
        if (!file || !file.name.toLowerCase().endsWith('.csv')) {
            setFailure('Elija un archivo .csv.');
            return;
        }

        setFailure('');
        setSending(true);
        try {
            const load = await importProducts(file);
            form.reset();
            await onImported(load);
        } catch (error) {
            setFailure(toApiError(error).message);
        } finally {
            setSending(false);
        }
    };

    return (
        <form className="form mt-6" aria-label="Importar CSV" onSubmit={submit} noValidate>
            <Field id="file" label="Archivo CSV" error={failure}>
                <input ref={input} id="file" type="file" accept=".csv,text/csv" />
            </Field>
            <p className="text-sm text-slate-600">
                Columnas obligatorias: ProductName y CategoryId.
            </p>
            <button type="submit" disabled={sending}>
                Importar
            </button>
        </form>
    );
}
