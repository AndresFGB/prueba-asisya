import { zodResolver } from '@hookform/resolvers/zod';
import { useCallback, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Link, useNavigate, useParams } from 'react-router';
import { z } from 'zod';
import {
    generateProducts,
    listBulkLoads,
    undoBulkLoad,
    type BulkLoadPageData,
} from '../api/bulkLoads';
import { toApiError } from '../api/errors';
import { isRunning, percentOf, STATUS_LABELS } from '../bulkLoads/status';
import { BulkLoadActions } from '../components/BulkLoadActions';
import { BulkLoadDetail } from '../components/BulkLoadDetail';
import { DeleteWithReasonForm } from '../components/DeleteWithReasonForm';
import { Field } from '../components/Field';
import { ImportCsvForm } from '../components/ImportCsvForm';
import { usePolling } from '../components/usePolling';

const hasRunning = (page: BulkLoadPageData) => page.items.some(isRunning);

/** El máximo es el que informa la API: fuera de rango no se envía (R46F). */
const schema = (max = Number.MAX_SAFE_INTEGER) =>
    z.object({
        count: z
            .string()
            .trim()
            .regex(/^\d+$/, 'Escriba una cantidad entera.')
            .transform(Number)
            .pipe(
                z
                    .number()
                    .min(1, 'Debe generar al menos un producto.')
                    .max(max, `No puede superar ${max}.`),
            ),
    });

export function BulkLoadPage() {
    const { id } = useParams();
    const navigate = useNavigate();
    const [page, setPage] = useState(1);
    const fetch = useCallback((signal: AbortSignal) => listBulkLoads(page, signal), [page]);
    const list = usePolling(fetch, hasRunning);
    const [failure, setFailure] = useState('');
    const [actionFailure, setActionFailure] = useState('');
    const [notice, setNotice] = useState('');
    const [undoing, setUndoing] = useState<number>();
    // Tras una acción, el detalle vuelve a consultar aunque ya se hubiera detenido.
    const [changes, setChanges] = useState(0);
    const {
        register,
        handleSubmit,
        formState: { errors, isSubmitting },
    } = useForm<{ count: string }, unknown, { count: number }>({
        resolver: zodResolver(schema(list.data?.maxProducts)),
        defaultValues: { count: '100000' },
    });

    const changed = () => {
        setChanges((current) => current + 1);
        list.refresh();
    };

    const submit = handleSubmit(async ({ count }) => {
        setFailure('');
        setNotice('');
        try {
            const load = await generateProducts(count);
            setPage(1);
            list.refresh();
            await navigate(`/bulk-loads/${load.bulkLoadId}`);
        } catch (error) {
            setFailure(toApiError(error).message);
        }
    });

    const loads = list.data?.items ?? [];

    return (
        <>
            <h1>Generación masiva</h1>
            <form className="form" onSubmit={submit} noValidate>
                <Field id="count" label="Cantidad de productos" error={errors.count?.message}>
                    <input id="count" inputMode="numeric" {...register('count')} />
                </Field>
                {list.data && (
                    <p className="text-sm text-slate-600">
                        Máximo por carga: {list.data.maxProducts.toLocaleString('es-CO')}.
                    </p>
                )}
                {failure && (
                    <p className="error" role="alert">
                        {failure}
                    </p>
                )}
                <button type="submit" disabled={isSubmitting}>
                    Generar
                </button>
            </form>
            <ImportCsvForm
                onImported={async (load) => {
                    setFailure('');
                    setNotice('');
                    setPage(1);
                    list.refresh();
                    await navigate(`/bulk-loads/${load.bulkLoadId}`);
                }}
            />
            {id && !failure && <BulkLoadDetail key={`${id}-${changes}`} id={id} />}
            {undoing !== undefined && (
                <DeleteWithReasonForm
                    key={undoing}
                    label="Deshacer carga"
                    question={`¿Deshacer la carga ${undoing}? Sus productos se eliminan; los vendidos se descontinúan.`}
                    remove={async (reason) => {
                        const result = await undoBulkLoad(undoing, reason);
                        setNotice(
                            `Carga ${undoing} deshecha: ${result.deleted} productos eliminados y ${result.discontinued} descontinuados.`,
                        );
                    }}
                    onDeleted={() => {
                        setUndoing(undefined);
                        changed();
                    }}
                    onCancel={() => setUndoing(undefined)}
                />
            )}
            {notice && <p className="my-4">{notice}</p>}
            {(list.error || actionFailure) && (
                <p className="error" role="alert">
                    {actionFailure || list.error}
                </p>
            )}
            <div className="table-card mt-6">
                <table aria-label="Cargas">
                    <thead>
                        <tr>
                            <th>Carga</th>
                            <th>Genera</th>
                            <th>Estado</th>
                            <th>Avance</th>
                            <th>Fallidos</th>
                            <th>Solicitada</th>
                            <th>Acciones</th>
                        </tr>
                    </thead>
                    <tbody>
                        {loads.map((load) => (
                            <tr key={load.bulkLoadId}>
                                <td>
                                    <Link to={`/bulk-loads/${load.bulkLoadId}`}>
                                        Carga {load.bulkLoadId}
                                    </Link>
                                </td>
                                <td>{load.target === 'Ordenes' ? 'Órdenes' : 'Productos'}</td>
                                <td>{STATUS_LABELS[load.status]}</td>
                                <td>
                                    {percentOf(load)} % ({load.inserted} de {load.requested})
                                </td>
                                <td>{load.failed}</td>
                                <td>{new Date(load.requestedAt).toLocaleString()}</td>
                                <td>
                                    <BulkLoadActions
                                        load={load}
                                        onChanged={changed}
                                        onUndo={() => setUndoing(load.bulkLoadId)}
                                        onFailure={setActionFailure}
                                    />
                                </td>
                            </tr>
                        ))}
                    </tbody>
                </table>
            </div>
            {list.data && list.data.totalPages > 1 && (
                <p className="mt-4 flex items-center gap-3">
                    <button type="button" disabled={page <= 1} onClick={() => setPage(page - 1)}>
                        Anterior
                    </button>
                    Página {page} de {list.data.totalPages}
                    <button
                        type="button"
                        disabled={page >= list.data.totalPages}
                        onClick={() => setPage(page + 1)}
                    >
                        Siguiente
                    </button>
                </p>
            )}
        </>
    );
}
