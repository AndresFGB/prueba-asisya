import { zodResolver } from '@hookform/resolvers/zod';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import {
    createCategory,
    deleteCategory,
    listCategories,
    type NewCategory,
} from '../api/categories';
import { toApiError } from '../api/errors';
import { categorySchema, type CategoryForm } from '../categories/categorySchema';
import { CategoryEditForm } from '../components/CategoryEditForm';
import { CategoryFields } from '../components/CategoryFields';
import { DeleteWithReasonForm } from '../components/DeleteWithReasonForm';
import { useResource } from '../components/useResource';

export function CategoriesPage() {
    const { data: categories, error: loadError, reload } = useResource(listCategories);
    const [failure, setFailure] = useState('');
    const [selected, setSelected] = useState<{ id: number; action: 'edit' | 'delete' }>();
    const {
        register,
        handleSubmit,
        reset,
        formState: { errors, isSubmitting },
    } = useForm<CategoryForm, unknown, NewCategory>({
        resolver: zodResolver(categorySchema),
        defaultValues: { categoryName: '', description: '', picture: '' },
    });

    const submit = handleSubmit(async (category) => {
        setFailure('');
        try {
            await createCategory(category);
            reset();
            reload();
        } catch (error) {
            setFailure(toApiError(error).message);
        }
    });

    const target = categories?.find((category) => category.categoryId === selected?.id);
    const close = () => setSelected(undefined);
    const done = () => {
        close();
        reload();
    };

    return (
        <>
            <h1>Categorías</h1>
            <form className="form" onSubmit={submit} noValidate>
                <CategoryFields register={register} errors={errors} />
                {failure && (
                    <p className="error" role="alert">
                        {failure}
                    </p>
                )}
                <button type="submit" disabled={isSubmitting}>
                    Crear categoría
                </button>
            </form>

            {loadError && (
                <p className="error" role="alert">
                    {loadError.message}
                </p>
            )}
            {target && selected?.action === 'edit' && (
                <CategoryEditForm
                    // Al recargar cambia la versión y el formulario se llena de nuevo (R51F).
                    key={`${target.categoryId}-${target.version}`}
                    category={target}
                    onSaved={done}
                    onReload={reload}
                    onCancel={close}
                />
            )}
            {target && selected?.action === 'delete' && (
                <DeleteWithReasonForm
                    key={target.categoryId}
                    label="Eliminar categoría"
                    question={`¿Eliminar «${target.categoryName}»? Esta acción no se puede deshacer.`}
                    remove={(reason) => deleteCategory(target.categoryId, reason)}
                    onDeleted={done}
                    onCancel={close}
                />
            )}
            <div className="table-card">
                <table>
                    <thead>
                        <tr>
                            <th>Imagen</th>
                            <th>Nombre</th>
                            <th>Descripción</th>
                            <th>Acciones</th>
                        </tr>
                    </thead>
                    <tbody>
                        {categories?.map((category) => (
                            <tr key={category.categoryId}>
                                <td>
                                    {category.picture && (
                                        <img
                                            className="h-16 w-16 rounded-lg object-cover"
                                            src={category.picture}
                                            alt={category.categoryName}
                                        />
                                    )}
                                </td>
                                <td>{category.categoryName}</td>
                                <td>{category.description}</td>
                                <td>
                                    <button
                                        type="button"
                                        className="button-secondary"
                                        aria-label={`Editar ${category.categoryName}`}
                                        onClick={() =>
                                            setSelected({ id: category.categoryId, action: 'edit' })
                                        }
                                    >
                                        Editar
                                    </button>
                                    <button
                                        type="button"
                                        className="button-secondary"
                                        aria-label={`Eliminar ${category.categoryName}`}
                                        onClick={() =>
                                            setSelected({
                                                id: category.categoryId,
                                                action: 'delete',
                                            })
                                        }
                                    >
                                        Eliminar
                                    </button>
                                </td>
                            </tr>
                        ))}
                    </tbody>
                </table>
            </div>
        </>
    );
}
