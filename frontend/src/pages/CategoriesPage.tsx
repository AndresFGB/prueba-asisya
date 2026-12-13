import { zodResolver } from '@hookform/resolvers/zod';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { createCategory, listCategories, type NewCategory } from '../api/categories';
import { toApiError } from '../api/errors';
import { categorySchema, type CategoryForm } from '../categories/categorySchema';
import { Field } from '../components/Field';
import { useResource } from '../components/useResource';

export function CategoriesPage() {
    const { data: categories, error: loadError, reload } = useResource(listCategories);
    const [failure, setFailure] = useState('');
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

    return (
        <>
            <h1>Categorías</h1>
            <form className="form" onSubmit={submit} noValidate>
                <Field id="categoryName" label="Nombre" error={errors.categoryName?.message}>
                    <input id="categoryName" {...register('categoryName')} />
                </Field>
                <Field id="description" label="Descripción" error={errors.description?.message}>
                    <textarea id="description" {...register('description')} />
                </Field>
                <Field id="picture" label="Imagen (ruta o URL)" error={errors.picture?.message}>
                    <input
                        id="picture"
                        placeholder="/img/categorias/servidores.svg"
                        {...register('picture')}
                    />
                </Field>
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
            <div className="table-card">
                <table>
                    <thead>
                        <tr>
                            <th>Imagen</th>
                            <th>Nombre</th>
                            <th>Descripción</th>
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
                            </tr>
                        ))}
                    </tbody>
                </table>
            </div>
        </>
    );
}
