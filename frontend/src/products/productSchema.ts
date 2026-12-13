import { z } from 'zod';
import type { Product } from '../api/products';

const MAX_PRICE = 99999999.99;
const MAX_SHORT = 32767;

/** Texto de un campo numérico opcional, con las reglas de la API (R19F). Vacío se envía como null. */
const optionalNumber = ({ max, decimals }: { max: number; decimals: number }) =>
    z
        .string()
        .trim()
        .transform((text, context) => {
            if (text === '') {
                return null;
            }
            const normalized = text.replace(',', '.');
            const value = Number(normalized);
            let message = '';
            if (!/^-?\d+(\.\d+)?$/.test(normalized)) {
                message = 'Escriba un número.';
            } else if (value < 0) {
                message = 'No puede ser negativo.';
            } else if ((normalized.split('.')[1]?.length ?? 0) > decimals) {
                message = decimals === 0 ? 'Debe ser un número entero.' : 'Máximo dos decimales.';
            } else if (value > max) {
                message = `El máximo es ${max}.`;
            }
            if (message) {
                context.addIssue({ code: 'custom', message });
                return z.NEVER;
            }
            return value;
        });

export const productSchema = z.object({
    productName: z
        .string()
        .trim()
        .min(1, 'El nombre es obligatorio.')
        .max(40, 'Máximo 40 caracteres.'),
    categoryId: z.string().min(1, 'La categoría es obligatoria.').transform(Number),
    // Sin campo visible: se devuelve al guardar para no borrar el proveedor (R57F).
    supplierId: z.string().transform((value) => (value ? Number(value) : null)),
    quantityPerUnit: z
        .string()
        .trim()
        .max(20, 'Máximo 20 caracteres.')
        .transform((value) => value || null),
    unitPrice: optionalNumber({ max: MAX_PRICE, decimals: 2 }),
    unitsInStock: optionalNumber({ max: MAX_SHORT, decimals: 0 }),
    unitsOnOrder: optionalNumber({ max: MAX_SHORT, decimals: 0 }),
    reorderLevel: optionalNumber({ max: MAX_SHORT, decimals: 0 }),
    discontinued: z.boolean(),
});

export type ProductForm = z.input<typeof productSchema>;

const text = (value: string | number | null | undefined) => String(value ?? '');

export function toFormValues(product?: Product): ProductForm {
    return {
        productName: product?.productName ?? '',
        categoryId: text(product?.categoryId),
        supplierId: text(product?.supplierId),
        quantityPerUnit: text(product?.quantityPerUnit),
        unitPrice: text(product?.unitPrice),
        unitsInStock: text(product?.unitsInStock),
        unitsOnOrder: text(product?.unitsOnOrder),
        reorderLevel: text(product?.reorderLevel),
        discontinued: product?.discontinued ?? false,
    };
}
