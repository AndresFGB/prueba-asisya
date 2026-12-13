import { useCallback } from 'react';
import { Link, useSearchParams } from 'react-router';
import { listEmployees, listOrders } from '../api/orders';
import { Field } from '../components/Field';
import { Picker } from '../components/Picker';
import { loadCustomerOptions } from '../components/pickers';
import { useResource } from '../components/useResource';
import { formatDate } from '../orders/orderSchema';

/** Listado de órdenes con filtros, guardados en la URL (R76F). */
export function OrderListPage() {
    const [params, setParams] = useSearchParams();
    const query = params.toString();
    const { data: employees } = useResource(listEmployees);
    const load = useCallback(
        (signal: AbortSignal) => listOrders(new URLSearchParams(query), signal),
        [query],
    );
    const { data: page, error } = useResource(load);

    // Cambiar un criterio vuelve a la primera página.
    const set = (name: string, value: string) => {
        const next = new URLSearchParams(params);
        next.delete('page');
        if (value) {
            next.set(name, value);
        } else {
            next.delete(name);
        }
        setParams(next);
    };

    const goTo = (number: number) => {
        const next = new URLSearchParams(params);
        next.set('page', String(number));
        setParams(next);
    };

    const value = (name: string) => params.get(name) ?? '';

    return (
        <>
            <div className="mb-6 flex flex-wrap items-center justify-between gap-4">
                <h1 className="mb-0">Órdenes</h1>
                <Link to="/orders/new" className="button-primary">
                    Nueva orden
                </Link>
            </div>
            <div className="filters">
                <Picker
                    id="customerId"
                    label="Cliente"
                    emptyLabel="Todos"
                    load={loadCustomerOptions}
                    value={value('customerId')}
                    onChange={(chosen) => set('customerId', chosen)}
                />
                <Field id="employeeId" label="Vendedor">
                    <select
                        id="employeeId"
                        value={value('employeeId')}
                        onChange={(event) => set('employeeId', event.target.value)}
                    >
                        <option value="">Todos</option>
                        {employees?.map((employee) => (
                            <option key={employee.employeeId} value={employee.employeeId}>
                                {employee.firstName} {employee.lastName}
                            </option>
                        ))}
                    </select>
                </Field>
                <Field id="status" label="Estado">
                    <select
                        id="status"
                        value={value('status')}
                        onChange={(event) => set('status', event.target.value)}
                    >
                        <option value="">Todos</option>
                        <option>Pendiente</option>
                        <option>Despachada</option>
                        <option>Cancelada</option>
                    </select>
                </Field>
                <Field id="from" label="Desde">
                    <input
                        id="from"
                        type="date"
                        value={value('from')}
                        onChange={(event) => set('from', event.target.value)}
                    />
                </Field>
                <Field id="to" label="Hasta">
                    <input
                        id="to"
                        type="date"
                        value={value('to')}
                        onChange={(event) => set('to', event.target.value)}
                    />
                </Field>
            </div>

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
                                    <th>Orden</th>
                                    <th>Fecha</th>
                                    <th>Cliente</th>
                                    <th>Vendedor</th>
                                    <th>Estado</th>
                                </tr>
                            </thead>
                            <tbody>
                                {page.items.map((order) => (
                                    <tr key={order.orderId}>
                                        <td>
                                            <Link to={`/orders/${order.orderId}`}>
                                                Orden {order.orderId}
                                            </Link>
                                        </td>
                                        <td>{formatDate(order.orderDate)}</td>
                                        <td>{order.customerName}</td>
                                        <td>{order.employeeName}</td>
                                        <td>{order.status}</td>
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                    </div>
                    {page.items.length === 0 && <p>No hay órdenes con esos criterios.</p>}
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
                            órdenes)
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
