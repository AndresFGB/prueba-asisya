import { z } from 'zod';

/** Ruta que empieza con «/» (no «//host») o URL http o https, como en la API (S-04). */
export function isImageUrl(value: string) {
    if (/\s/.test(value)) {
        return false;
    }
    if (value.startsWith('/')) {
        return !/^\/[/\\]/.test(value);
    }
    return /^https?:\/\//i.test(value) && URL.canParse(value);
}

export const categorySchema = z.object({
    categoryName: z
        .string()
        .trim()
        .min(1, 'El nombre es obligatorio.')
        .max(15, 'Máximo 15 caracteres.'),
    description: z
        .string()
        .trim()
        .transform((value) => value || null),
    picture: z
        .string()
        .trim()
        .max(500, 'Máximo 500 caracteres.')
        .refine(
            (value) => value === '' || isImageUrl(value),
            'Use una ruta que empiece con «/» o una URL http o https.',
        )
        .transform((value) => value || null),
});

export type CategoryForm = z.input<typeof categorySchema>;
