import { zodResolver } from '@hookform/resolvers/zod';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { updateCategory, type Category, type NewCategory } from '../api/categories';
import { toApiError, type ApiError } from '../api/errors';
import { categorySchema, type CategoryForm } from '../categories/categorySchema';
import { CategoryFields } from './CategoryFields';
import { StaleNotice } from './StaleNotice';

interface CategoryEditFormProps {
    category: Category;
    onSaved: () => void;
    onReload: () => void;
    onCancel: () => void;
}

/** Edición con la versión que se leyó (R79F, R51F). */
export function CategoryEditForm({ category, onSaved, onReload, onCancel }: CategoryEditFormProps) {
    const [failure, setFailure] = useState<ApiError>();
    const {
        register,
        handleSubmit,
        formState: { errors, isSubmitting },
    } = useForm<CategoryForm, unknown, NewCategory>({
        resolver: zodResolver(categorySchema),
        defaultValues: {
            categoryName: category.categoryName,
            description: category.description ?? '',
            picture: category.picture ?? '',
        },
    });

    const submit = handleSubmit(async (input) => {
        setFailure(undefined);
        try {
            await updateCategory(category.categoryId, input, category.version);
            onSaved();
        } catch (error) {
            setFailure(toApiError(error));
        }
    });

    return (
        <form className="form my-6" onSubmit={submit} aria-label="Editar categoría" noValidate>
            <CategoryFields prefix="edit-" register={register} errors={errors} />
            {failure?.stale ? (
                <StaleNotice message={failure.message} onReload={onReload} />
            ) : (
                failure && (
                    <p className="error" role="alert">
                        {failure.message}
                    </p>
                )
            )}
            <button type="submit" disabled={isSubmitting}>
                Guardar cambios
            </button>
            <button type="button" className="button-secondary" onClick={onCancel}>
                Cancelar
            </button>
        </form>
    );
}
