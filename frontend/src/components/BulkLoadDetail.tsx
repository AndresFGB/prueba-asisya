import { useCallback } from 'react';
import { getBulkLoad } from '../api/bulkLoads';
import { isRunning, percentOf, STATUS_LABELS } from '../bulkLoads/status';
import { usePolling } from './usePolling';

/** Avance y errores de una carga (R47F, R78F). */
export function BulkLoadDetail({ id }: { id: string }) {
    const fetch = useCallback((signal: AbortSignal) => getBulkLoad(id, signal), [id]);
    const { data: load, error } = usePolling(fetch, isRunning);
    const errors = load?.errors ?? [];

    return (
        <section aria-label="Avance de la carga" className="card my-6 grid gap-3 p-6">
            <h2>Carga {id}</h2>
            {error && (
                <p className="error" role="alert">
                    {error}
                </p>
            )}
            {load && (
                <>
                    <progress aria-label="Avance" max={load.requested} value={load.inserted} />
                    <p role="status">
                        {STATUS_LABELS[load.status]}: {percentOf(load)} % ({load.inserted} de{' '}
                        {load.requested}{' '}
                        {load.target === 'Ordenes' ? 'órdenes' : 'productos insertados'})
                    </p>
                    {load.resumeCount > 0 && (
                        <p>Reanudada tras una interrupción: {load.resumeCount}.</p>
                    )}
                </>
            )}
            {load && load.failed > 0 && (
                <>
                    <p>
                        Registros fallidos: {load.failed}. Se muestran {errors.length}.
                    </p>
                    <div className="table-card max-h-80 overflow-auto">
                        <table>
                            <thead>
                                <tr>
                                    <th>Posición</th>
                                    <th>Lote</th>
                                    <th>Campo</th>
                                    <th>Motivo</th>
                                </tr>
                            </thead>
                            <tbody>
                                {errors.map((item) => (
                                    <tr key={`${item.batchNumber}-${item.position}`}>
                                        <td>{item.position}</td>
                                        <td>{item.batchNumber}</td>
                                        <td>{item.field ?? 'Lote completo'}</td>
                                        <td>{item.message}</td>
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                    </div>
                </>
            )}
        </section>
    );
}
