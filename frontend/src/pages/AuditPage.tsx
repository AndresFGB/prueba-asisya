import { useCallback, useState } from 'react';
import { useSearchParams } from 'react-router';
import { listAudit, type AuditEvent } from '../api/audit';
import { Field } from '../components/Field';
import { useResource } from '../components/useResource';
import { formatDate } from '../orders/orderSchema';

const ACTIONS = [
    'Crear',
    'Actualizar',
    'Eliminar',
    'Generar',
    'Cancelar',
    'Reintentar',
    'Deshacer',
    'Reanudar',
    'IniciarSesión',
];
const ENTITIES = ['Producto', 'Categoría', 'Carga', 'Sesión'];

/** Eventos de auditoría con filtros, guardados en la URL, y su detalle (R50F). */
export function AuditPage() {
    const [params, setParams] = useSearchParams();
    const query = params.toString();
    const [selected, setSelected] = useState<AuditEvent>();
    const load = useCallback(
        (signal: AbortSignal) => listAudit(new URLSearchParams(query), signal),
        [query],
    );
    const { data: page, error } = useResource(load);

    const value = (name: string) => params.get(name) ?? '';

    // Cambiar un criterio vuelve a la primera página.
    const set = (name: string, chosen: string) => {
        const next = new URLSearchParams(params);
        next.delete('page');
        if (chosen) {
            next.set(name, chosen);
        } else {
            next.delete(name);
        }
        setSelected(undefined);
        setParams(next);
    };

    const goTo = (number: number) => {
        const next = new URLSearchParams(params);
        next.set('page', String(number));
        setSelected(undefined);
        setParams(next);
    };

    const select = (name: string, label: string, options: string[]) => (
        <Field id={name} label={label}>
            <select id={name} value={value(name)} onChange={(e) => set(name, e.target.value)}>
                <option value="">Todas</option>
                {options.map((option) => (
                    <option key={option}>{option}</option>
                ))}
            </select>
        </Field>
    );

    const date = (name: string, label: string) => (
        <Field id={name} label={label}>
            <input
                id={name}
                type="date"
                value={value(name)}
                onChange={(e) => set(name, e.target.value)}
            />
        </Field>
    );

    return (
        <>
            <h1>Auditoría</h1>
            <div className="filters">
                {select('action', 'Acción', ACTIONS)}
                {select('entityType', 'Entidad', ENTITIES)}
                {date('from', 'Desde')}
                {date('to', 'Hasta')}
            </div>

            {selected && <Detail event={selected} onClose={() => setSelected(undefined)} />}

            {error ? (
                <p className="error" role="alert">
                    {error.message}
                </p>
            ) : !page ? (
                <p>Cargando…</p>
            ) : (
                <>
                    <div className="table-card">
                        <table>
                            <thead>
                                <tr>
                                    <th>Fecha</th>
                                    <th>Usuario</th>
                                    <th>Acción</th>
                                    <th>Entidad</th>
                                    <th>IP</th>
                                    <th>Resultado</th>
                                    <th>Detalle</th>
                                </tr>
                            </thead>
                            <tbody>
                                {page.items.map((event) => (
                                    <tr key={event.auditId}>
                                        <td>{formatDate(event.occurredAt)}</td>
                                        <td>{event.userName}</td>
                                        <td>{event.action}</td>
                                        <td>
                                            {event.entityType} {event.entityId}
                                        </td>
                                        <td>{event.ipAddress}</td>
                                        <td>{event.result}</td>
                                        <td>
                                            <button
                                                type="button"
                                                className="button-secondary"
                                                aria-label={`Ver evento ${event.auditId}`}
                                                onClick={() => setSelected(event)}
                                            >
                                                Ver
                                            </button>
                                        </td>
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                    </div>
                    {page.items.length === 0 && <p>No hay eventos con esos criterios.</p>}
                    <div className="flex flex-wrap items-center justify-between gap-4 text-sm text-slate-600">
                        <button
                            type="button"
                            className="button-secondary"
                            disabled={page.page <= 1}
                            onClick={() => goTo(page.page - 1)}
                        >
                            Anterior
                        </button>
                        <span>
                            Página {page.page} de {Math.max(page.totalPages, 1)} ({page.totalCount}{' '}
                            eventos)
                        </span>
                        <button
                            type="button"
                            className="button-secondary"
                            disabled={page.page >= page.totalPages}
                            onClick={() => goTo(page.page + 1)}
                        >
                            Siguiente
                        </button>
                    </div>
                </>
            )}
        </>
    );
}

function Detail({ event, onClose }: { event: AuditEvent; onClose: () => void }) {
    const fields = Object.keys({ ...event.oldValues, ...event.newValues });
    const show = (values: AuditEvent['oldValues'], field: string) =>
        values && values[field] !== null && values[field] !== undefined
            ? String(values[field])
            : '—';

    return (
        <section aria-label="Detalle del evento" className="table-card p-4">
            <h2>
                {event.action} {event.entityType} {event.entityId}
            </h2>
            <p>
                {event.userName} · {formatDate(event.occurredAt)} · {event.ipAddress} ·{' '}
                {event.result}
            </p>
            <p>Motivo: {event.reason ?? '—'}</p>
            <p className="text-sm text-slate-600">
                Cliente: {event.userAgent} · Réplica: {event.instance} · Petición:{' '}
                {event.correlationId}
            </p>
            {fields.length > 0 && (
                <table>
                    <thead>
                        <tr>
                            <th>Campo</th>
                            <th>Antes</th>
                            <th>Después</th>
                        </tr>
                    </thead>
                    <tbody>
                        {fields.map((field) => (
                            <tr key={field}>
                                <td>{field}</td>
                                <td>{show(event.oldValues, field)}</td>
                                <td>{show(event.newValues, field)}</td>
                            </tr>
                        ))}
                    </tbody>
                </table>
            )}
            <button type="button" className="button-secondary" onClick={onClose}>
                Cerrar
            </button>
        </section>
    );
}
