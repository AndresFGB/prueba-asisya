import { useCallback, useState } from 'react';
import { Link, useParams } from 'react-router';
import { toApiError } from '../api/errors';
import { cancelOrder, getOrder, listShippers, shipOrder, type Order } from '../api/orders';
import { Field } from '../components/Field';
import { useResource } from '../components/useResource';
import { formatDate } from '../orders/orderSchema';
import { formatMoney } from '../money';

/** Detalle de una orden con las acciones que admite su estado (R76F). */
export function OrderDetailPage() {
    const { id } = useParams();
    const load = useCallback((signal: AbortSignal) => getOrder(id!, signal), [id]);
    const { data: order, error, reload } = useResource(load);

    return (
        <>
            <h1>Orden {id}</h1>
            <Link to="/orders">Volver a las órdenes</Link>
            {error ? (
                <p className="error" role="alert">
                    {error.message}
                </p>
            ) : !order ? (
                <p>Cargando…</p>
            ) : (
                <OrderView order={order} reload={reload} />
            )}
        </>
    );
}

function OrderView({ order, reload }: { order: Order; reload: () => void }) {
    const [failure, setFailure] = useState('');
    const [busy, setBusy] = useState(false);

    // Aun si falla, se recarga: otro pudo haber cambiado el estado.
    const run = async (action: () => Promise<void>) => {
        setFailure('');
        setBusy(true);
        try {
            await action();
        } catch (error) {
            setFailure(toApiError(error).message);
        }
        setBusy(false);
        reload();
    };

    return (
        <>
            <dl className="card my-4 grid gap-x-6 gap-y-1 p-4 sm:grid-cols-[auto_1fr]">
                <dt>Estado</dt>
                <dd>{order.status}</dd>
                <dt>Fecha</dt>
                <dd>{formatDate(order.orderDate)}</dd>
                <dt>Cliente</dt>
                <dd>{order.customerName}</dd>
                <dt>Vendedor</dt>
                <dd>{order.employeeName}</dd>
                {order.shippedDate && (
                    <>
                        <dt>Transportadora</dt>
                        <dd>{order.shipperName}</dd>
                        <dt>Despachada el</dt>
                        <dd>{formatDate(order.shippedDate)}</dd>
                    </>
                )}
            </dl>
            <div className="table-card">
                <table>
                    <thead>
                        <tr>
                            <th>Producto</th>
                            <th>Precio</th>
                            <th>Cantidad</th>
                            <th>Descuento</th>
                            <th>Subtotal</th>
                        </tr>
                    </thead>
                    <tbody>
                        {order.lines.map((line) => (
                            <tr key={line.productId}>
                                <td>{line.productName}</td>
                                <td>{formatMoney(line.unitPrice)}</td>
                                <td>{line.quantity}</td>
                                <td>{Math.round(line.discount * 100)} %</td>
                                <td>{formatMoney(line.lineTotal)}</td>
                            </tr>
                        ))}
                    </tbody>
                </table>
            </div>
            <p className="text-lg font-semibold">Total: {formatMoney(order.total)}</p>
            {failure && (
                <p className="error" role="alert">
                    {failure}
                </p>
            )}
            {order.status === 'Pendiente' && (
                <PendingActions order={order} busy={busy} run={run} fail={setFailure} />
            )}
        </>
    );
}

interface PendingActionsProps {
    order: Order;
    busy: boolean;
    run: (action: () => Promise<void>) => Promise<void>;
    fail: (message: string) => void;
}

function PendingActions({ order, busy, run, fail }: PendingActionsProps) {
    const { data: shippers, error } = useResource(listShippers);
    const [shipperId, setShipperId] = useState('');

    const ship = () => {
        if (!shipperId) {
            fail('Elija una transportadora.');
            return;
        }
        void run(() => shipOrder(order.orderId, Number(shipperId)));
    };

    return (
        <div className="mt-4 flex flex-wrap items-end gap-3">
            <Field id="shipperId" label="Transportadora" error={error?.message}>
                <select
                    id="shipperId"
                    value={shipperId}
                    onChange={(event) => setShipperId(event.target.value)}
                >
                    <option value="">Seleccione…</option>
                    {shippers?.map((shipper) => (
                        <option key={shipper.shipperId} value={shipper.shipperId}>
                            {shipper.companyName}
                        </option>
                    ))}
                </select>
            </Field>
            <button type="button" className="button-primary" disabled={busy} onClick={ship}>
                Despachar
            </button>
            <button
                type="button"
                className="button-secondary"
                disabled={busy}
                onClick={() => void run(() => cancelOrder(order.orderId))}
            >
                Cancelar
            </button>
        </div>
    );
}
