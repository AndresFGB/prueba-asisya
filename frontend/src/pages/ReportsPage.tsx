import { useCallback, type ReactNode } from 'react';
import { useSearchParams } from 'react-router';
import { listCategories } from '../api/categories';
import { listSalesByEmployee, listTopProducts } from '../api/reports';
import { Field } from '../components/Field';
import { Picker } from '../components/Picker';
import { loadSupplierOptions } from '../components/pickers';
import { useResource } from '../components/useResource';
import { formatMoney } from '../money';

/** Reportes de ventas con sus filtros, guardados en la URL (R77F). */
export function ReportsPage() {
    const [params, setParams] = useSearchParams();
    const value = (name: string) => params.get(name) ?? '';
    const set = (name: string, chosen: string) => {
        const next = new URLSearchParams(params);
        if (chosen) {
            next.set(name, chosen);
        } else {
            next.delete(name);
        }
        setParams(next);
    };

    const { data: categories } = useResource(listCategories);

    const topQuery = params.toString();
    const loadTop = useCallback(
        (signal: AbortSignal) => listTopProducts(new URLSearchParams(topQuery), signal),
        [topQuery],
    );
    const top = useResource(loadTop);

    // Las ventas por vendedor solo se filtran por fechas.
    const period = new URLSearchParams(
        [...params].filter(([name]) => name === 'from' || name === 'to'),
    ).toString();
    const loadSales = useCallback(
        (signal: AbortSignal) => listSalesByEmployee(new URLSearchParams(period), signal),
        [period],
    );
    const sales = useResource(loadSales);

    return (
        <>
            <h1>Reportes de ventas</h1>
            <div className="filters">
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
                <Field id="categoryId" label="Categoría">
                    <select
                        id="categoryId"
                        value={value('categoryId')}
                        onChange={(event) => set('categoryId', event.target.value)}
                    >
                        <option value="">Todas</option>
                        {categories?.map((category) => (
                            <option key={category.categoryId} value={category.categoryId}>
                                {category.categoryName}
                            </option>
                        ))}
                    </select>
                </Field>
                <Picker
                    id="supplierId"
                    label="Proveedor"
                    emptyLabel="Todos"
                    load={loadSupplierOptions}
                    value={value('supplierId')}
                    onChange={(chosen) => set('supplierId', chosen)}
                />
                <Field id="top" label="Cantidad de productos">
                    <select
                        id="top"
                        value={value('top')}
                        onChange={(event) => set('top', event.target.value)}
                    >
                        <option value="">10</option>
                        <option value="20">20</option>
                        <option value="50">50</option>
                        <option value="100">100</option>
                    </select>
                </Field>
            </div>

            <Report
                title="Productos más vendidos"
                headers={['Producto', 'Unidades vendidas']}
                error={top.error?.message}
                rows={top.data?.map((product) => ({
                    key: product.productId,
                    cells: [product.productName, product.unitsSold],
                }))}
            />
            <Report
                title="Ventas por vendedor"
                headers={['Vendedor', 'Órdenes', 'Total']}
                error={sales.error?.message}
                rows={sales.data?.map((seller) => ({
                    key: seller.employeeId,
                    cells: [seller.employeeName, seller.orderCount, formatMoney(seller.total)],
                }))}
            />
        </>
    );
}

interface ReportProps {
    title: string;
    headers: string[];
    rows?: { key: number; cells: ReactNode[] }[];
    error?: string;
}

function Report({ title, headers, rows, error }: ReportProps) {
    return (
        <section aria-label={title} className="mt-6">
            <h2>{title}</h2>
            {error ? (
                <p className="error" role="alert">
                    {error}
                </p>
            ) : !rows ? (
                <p>Cargando…</p>
            ) : rows.length === 0 ? (
                <p>No hay ventas con esos criterios.</p>
            ) : (
                <div className="table-card">
                    <table>
                        <thead>
                            <tr>
                                {headers.map((header) => (
                                    <th key={header}>{header}</th>
                                ))}
                            </tr>
                        </thead>
                        <tbody>
                            {rows.map((row) => (
                                <tr key={row.key}>
                                    {row.cells.map((cell, index) => (
                                        <td key={headers[index]}>{cell}</td>
                                    ))}
                                </tr>
                            ))}
                        </tbody>
                    </table>
                </div>
            )}
        </section>
    );
}
