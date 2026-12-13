import { z } from 'zod';

const QUANTITY_MESSAGE = 'La cantidad debe ser un entero mayor que cero.';
const MAX_QUANTITY = 32767;

const required = (message: string) => z.string().min(1, message).transform(Number);

export const orderSchema = z.object({
    customerId: required('El cliente es obligatorio.'),
    employeeId: required('El vendedor es obligatorio.'),
    lines: z
        .array(
            z.object({
                productId: z.number(),
                productName: z.string(),
                unitPrice: z.number(),
                quantity: z
                    .string()
                    .trim()
                    .regex(/^\d+$/, QUANTITY_MESSAGE)
                    .transform(Number)
                    .pipe(
                        z
                            .number()
                            .min(1, QUANTITY_MESSAGE)
                            .max(MAX_QUANTITY, `El máximo es ${MAX_QUANTITY}.`),
                    ),
            }),
        )
        .min(1, 'Agregue al menos un producto.'),
});

export type OrderForm = z.input<typeof orderSchema>;
export type OrderValues = z.output<typeof orderSchema>;

/** Total con el precio actual; las cantidades que aún no son válidas no suman. */
export function orderTotal(lines: OrderForm['lines']) {
    return lines.reduce((total, line) => {
        const quantity = Number(line.quantity);
        return Number.isInteger(quantity) && quantity > 0
            ? total + quantity * line.unitPrice
            : total;
    }, 0);
}

export const formatDate = (value: string) => new Date(value).toLocaleString('es-CO');
