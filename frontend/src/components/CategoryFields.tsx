import type { FieldErrors, UseFormRegister } from 'react-hook-form';
import type { CategoryForm } from '../categories/categorySchema';
import { Field } from './Field';

interface CategoryFieldsProps {
    /** Distingue los campos cuando crear y editar están a la vez en pantalla. */
    prefix?: string;
    register: UseFormRegister<CategoryForm>;
    errors: FieldErrors<CategoryForm>;
}

export function CategoryFields({ prefix = '', register, errors }: CategoryFieldsProps) {
    return (
        <>
            <Field id={`${prefix}categoryName`} label="Nombre" error={errors.categoryName?.message}>
                <input id={`${prefix}categoryName`} {...register('categoryName')} />
            </Field>
            <Field
                id={`${prefix}description`}
                label="Descripción"
                error={errors.description?.message}
            >
                <textarea id={`${prefix}description`} {...register('description')} />
            </Field>
            <Field
                id={`${prefix}picture`}
                label="Imagen (ruta o URL)"
                error={errors.picture?.message}
            >
                <input
                    id={`${prefix}picture`}
                    placeholder="/img/categorias/servidores.svg"
                    {...register('picture')}
                />
            </Field>
        </>
    );
}
