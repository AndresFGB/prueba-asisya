import { useCallback, useEffect, useRef, useState, type ChangeEvent, type FormEvent } from 'react';
import { Link, useSearchParams } from 'react-router';
import { listCategories } from '../api/categories';
import { exportProducts, listProducts, type Product } from '../api/products';
import { toApiError } from '../api/errors';
import { DeleteProductForm } from '../components/DeleteProductForm';
import { Field } from '../components/Field';
import { useResource } from '../components/useResource';
import { saveFile } from '../products/saveFile';
import { FILTER_NAMES, readFilters, toSearchParams, type Filters } from '../products/listParams';
import { formatMoney } from '../money';

export function ProductListPage() {
    const [params, setParams] = useSearchParams();
    const query = params.toString();
    const form = useRef<HTMLFormElement>(null);
    const { data: categories } = useResource(listCategories);
    const load = useCallback(
        (signal: AbortSignal) => listProducts(new URLSearchParams(query), signal),
        [query],
    );
    const { data: page, error, reload } = useResource(load);
    const [deleting, setDeleting] = useState<Product>();

    const [exporting, setExporting] = useState(false);
    const [exportFailure, setExportFailure] = useState('');

    /** Los criterios aplicados, sin la página: salen todos (R53F). */
    const download = async () => {
        const filters = new URLSearchParams(query);
        filters.delete('page');
        setExportFailure('');
        setExporting(true);
        try {
            saveFile(await exportProducts(filters), 'productos.csv');
        } catch (error) {
            setExportFailure(toApiError(error).message);
        } finally {
            setExporting(false);
        }
    };

    // La URL manda: al volver «atrás», los controles muestran los criterios de esa consulta.
    useEffect(() => {
        const filters = readFilters(new URLSearchParams(query));
        for (const name of FILTER_NAMES) {
            const control = form.current!.elements.namedItem(name) as HTMLInputElement;
            control.value = filters[name];
        }
    }, [query, categories]);

    // Cambiar un criterio vuelve a la primera página.
    const apply = () => {
        const values = new FormData(form.current!);
        const filters = Object.fromEntries(
            FILTER_NAMES.map((name) => [name, String(values.get(name) ?? '')]),
        ) as Filters;
        setParams(toSearchParams(filters));
    };

    const submit = (event: FormEvent) => {
        event.preventDefault();
        apply();
    };

    const applyOnSelect = (event: ChangeEvent<HTMLFormElement>) => {
        if (event.target instanceof HTMLSelectElement) {
            apply();
        }
    };

    const goTo = (number: number) => setParams(toSearchParams(readFilters(params), number));

    return (
        <>
            <div className="mb-6 flex flex-wrap items-center justify-between gap-4">
                <h1 className="mb-0">Productos</h1>
                <div className="flex flex-wrap gap-3">
                    <button
                        type="button"
                        className="button-secondary"
                        disabled={exporting}
                        onClick={download}
                    >
                        {exporting ? 'Exportando…' : 'Exportar CSV'}
                    </button>
                    <Link to="/products/new" className="button-primary">
                        Nuevo producto
                    </Link>
                </div>
            </div>
            <form
                ref={form}
                className="filters"
                onSubmit={submit}
                onChange={applyOnSelect}
                noValidate
            >
                <Field id="search" label="Buscar por nombre">
                    <input id="search" name="search" type="search" maxLength={40} />
                </Field>
                <Field id="categoryId" label="Categoría">
                    <select id="categoryId" name="categoryId">
                        <option value="">Todas</option>
                        {categories?.map((category) => (
                            <option key={category.categoryId} value={category.categoryId}>
                                {category.categoryName}
                            </option>
                        ))}
                    </select>
                </Field>
                <Field id="minPrice" label="Precio mínimo">
                    <input id="minPrice" name="minPrice" type="number" min="0" step="0.01" />
                </Field>
                <Field id="maxPrice" label="Precio máximo">
                    <input id="maxPrice" name="maxPrice" type="number" min="0" step="0.01" />
                </Field>
                <Field id="sortBy" label="Ordenar por">
                    <select id="sortBy" name="sortBy">
                        <option value="">Identificador</option>
                        <option value="name">Nombre</option>
                        <option value="price">Precio</option>
                    </select>
                </Field>
                <Field id="sortDirection" label="Sentido">
                    <select id="sortDirection" name="sortDirection">
                        <option value="">Ascendente</option>
                        <option value="desc">Descendente</option>
                    </select>
                </Field>
                <button type="submit">Buscar</button>
            </form>

            {exportFailure && (
                <p className="error" role="alert">
                    {exportFailure}
                </p>
            )}

            {deleting && (
                <DeleteProductForm
                    key={deleting.productId}
                    product={deleting}
                    onCancel={() => setDeleting(undefined)}
                    onDeleted={() => {
                        setDeleting(undefined);
                        reload();
                    }}
                />
            )}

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
                                    <th>Id</th>
                                    <th>Nombre</th>
                                    <th>Categoría</th>
                                    <th>Precio</th>
                                    <th>Existencias</th>
                                    <th>Descontinuado</th>
                                    <th>Acciones</th>
                                </tr>
                            </thead>
                            <tbody>
                                {page.items.map((product) => (
                                    <tr key={product.productId}>
                                        <td>{product.productId}</td>
                                        <td>{product.productName}</td>
                                        <td>{product.categoryName}</td>
                                        <td>
                                            {product.unitPrice !== null &&
                                                formatMoney(product.unitPrice)}
                                        </td>
                                        <td>{product.unitsInStock}</td>
                                        <td>{product.discontinued ? 'Sí' : 'No'}</td>
                                        <td>
                                            <Link
                                                to={`/products/${product.productId}/edit`}
                                                state={{ from: query }}
                                                aria-label={`Editar ${product.productName}`}
                                            >
                                                Editar
                                            </Link>{' '}
                                            <button
                                                type="button"
                                                className="button-secondary"
                                                aria-label={`Eliminar ${product.productName}`}
                                                onClick={() => setDeleting(product)}
                                            >
                                                Eliminar
                                            </button>
                                        </td>
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                    </div>
                    {page.items.length === 0 && <p>No hay productos con esos criterios.</p>}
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
                            productos)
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
