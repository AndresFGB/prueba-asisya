import { zodResolver } from '@hookform/resolvers/zod';
import { useCallback, useState } from 'react';
import { useController, useForm, useWatch } from 'react-hook-form';
import { Link, useLocation, useNavigate, useParams } from 'react-router';
import { listCategories, type Category } from '../api/categories';
import { toApiError, type ApiError } from '../api/errors';
import {
    createProduct,
    getProduct,
    updateProduct,
    type Product,
    type ProductInput,
} from '../api/products';
import { Field } from '../components/Field';
import { Picker } from '../components/Picker';
import { loadSupplierOptions } from '../components/pickers';
import { StaleNotice } from '../components/StaleNotice';
import { useResource } from '../components/useResource';
import { productSchema, toFormValues, type ProductForm } from '../products/productSchema';

/** Crear (sin `id`) o editar: los mismos campos y validaciones (R19F, R20F). */
export function ProductFormPage() {
    const { id } = useParams();
    const loadProduct = useCallback(
        async (signal: AbortSignal) => (id ? getProduct(id, signal) : null),
        [id],
    );
    const product = useResource(loadProduct);
    const categories = useResource(listCategories);
    const error = product.error ?? categories.error;

    return (
        <>
            <h1>{id ? 'Editar producto' : 'Nuevo producto'}</h1>
            {error ? (
                <p className="error" role="alert">
                    {error.message}
                </p>
            ) : product.data === undefined || !categories.data ? (
                <p>Cargando…</p>
            ) : (
                // Al recargar cambia la versión y el formulario se llena de nuevo (R51F).
                <ProductFields
                    key={product.data?.version}
                    id={id}
                    product={product.data}
                    categories={categories.data}
                    onReload={product.reload}
                />
            )}
        </>
    );
}

interface ProductFieldsProps {
    id?: string;
    product: Product | null;
    categories: Category[];
    onReload: () => void;
}

function ProductFields({ id, product, categories, onReload }: ProductFieldsProps) {
    const navigate = useNavigate();
    const location = useLocation();
    const from = (location.state as { from?: string } | null)?.from ?? '';
    const listUrl = from ? `/products?${from}` : '/products';
    const [failure, setFailure] = useState<ApiError>();
    const {
        control,
        register,
        handleSubmit,
        setError,
        formState: { errors, isSubmitting },
    } = useForm<ProductForm, unknown, ProductInput>({
        resolver: zodResolver(productSchema),
        defaultValues: toFormValues(product ?? undefined),
    });

    const { field: supplier } = useController({ control, name: 'supplierId' });

    // La foto es de la categoría (R11F): cambia con la elegida, antes de guardar.
    const categoryId = useWatch({ control, name: 'categoryId' });
    const category = categories.find((option) => String(option.categoryId) === categoryId);

    const submit = handleSubmit(async (input) => {
        setFailure(undefined);
        try {
            if (id) {
                await updateProduct(id, input, product!.version);
                await navigate(listUrl);
            } else {
                await createProduct(input);
                // Con muchos productos el nuevo quedaría en la última página: se muestra buscándolo.
                await navigate(`/products?${new URLSearchParams({ search: input.productName })}`);
            }
        } catch (error) {
            const apiError = toApiError(error);
            const { fieldErrors } = apiError;
            for (const [name, fieldMessage] of Object.entries(fieldErrors)) {
                if (name in productSchema.shape) {
                    setError(name as keyof ProductForm, { message: fieldMessage });
                }
            }
            setFailure(apiError);
        }
    });

    const numberField = (
        name: 'unitPrice' | 'unitsInStock' | 'unitsOnOrder' | 'reorderLevel',
        label: string,
    ) => (
        <Field id={name} label={label} error={errors[name]?.message}>
            <input id={name} inputMode="decimal" {...register(name)} />
        </Field>
    );

    return (
        <form className="form max-w-2xl sm:grid-cols-2" onSubmit={submit} noValidate>
            <Field id="productName" label="Nombre" error={errors.productName?.message}>
                <input id="productName" {...register('productName')} />
            </Field>
            <Field id="categoryId" label="Categoría" error={errors.categoryId?.message}>
                <select id="categoryId" {...register('categoryId')}>
                    <option value="">Seleccione…</option>
                    {categories.map((category) => (
                        <option key={category.categoryId} value={category.categoryId}>
                            {category.categoryName}
                        </option>
                    ))}
                </select>
            </Field>
            {id && category?.picture && (
                <figure className="sm:col-span-2">
                    <img
                        className="h-32 w-32 rounded-lg object-cover"
                        src={category.picture}
                        alt={`Foto de la categoría ${category.categoryName}`}
                    />
                    <figcaption className="text-sm text-slate-600">
                        Foto de la categoría {category.categoryName}
                    </figcaption>
                </figure>
            )}
            {categories.length === 0 && (
                <p>
                    No hay categorías. <Link to="/categories">Cree una primero.</Link>
                </p>
            )}
            <Picker
                id="supplierId"
                label="Proveedor"
                emptyLabel="Sin proveedor"
                load={loadSupplierOptions}
                value={supplier.value}
                onChange={supplier.onChange}
                selectedLabel={
                    supplier.value === String(product?.supplierId) ? product?.supplierName : null
                }
                error={errors.supplierId?.message}
            />
            <Field
                id="quantityPerUnit"
                label="Cantidad por unidad"
                error={errors.quantityPerUnit?.message}
            >
                <input id="quantityPerUnit" {...register('quantityPerUnit')} />
            </Field>
            {numberField('unitPrice', 'Precio')}
            {numberField('unitsInStock', 'Existencias')}
            {numberField('unitsOnOrder', 'Unidades en pedido')}
            {numberField('reorderLevel', 'Nivel de reorden')}
            <div className="field check sm:col-span-2">
                <input id="discontinued" type="checkbox" {...register('discontinued')} />
                <label htmlFor="discontinued">Descontinuado</label>
            </div>
            {failure?.stale ? (
                <StaleNotice message={failure.message} onReload={onReload} />
            ) : (
                failure && (
                    <p className="error sm:col-span-2" role="alert">
                        {failure.message}
                    </p>
                )
            )}
            <button type="submit" disabled={isSubmitting}>
                Guardar
            </button>
            <Link to={listUrl} className="self-center text-center">
                Cancelar
            </Link>
        </form>
    );
}
