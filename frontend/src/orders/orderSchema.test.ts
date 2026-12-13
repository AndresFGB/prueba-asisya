import { describe, expect, it } from 'vitest';
import { orderSchema, orderTotal } from './orderSchema';

const line = (quantity: string, unitPrice = 2.5) => ({
    productId: 1,
    productName: 'Rack',
    unitPrice,
    quantity,
});

const parse = (quantity: string) =>
    orderSchema.safeParse({ customerId: '1', employeeId: '2', lines: [line(quantity)] });

describe('orderSchema', () => {
    it('convierte a números', () => {
        expect(parse('3').data).toMatchObject({
            customerId: 1,
            employeeId: 2,
            lines: [{ quantity: 3 }],
        });
    });

    it.each(['0', '-1', '1.5', '', 'dos', '32768'])('rechaza la cantidad «%s»', (quantity) => {
        expect(parse(quantity).success).toBe(false);
    });

    it('exige al menos una línea', () => {
        const result = orderSchema.safeParse({ customerId: '1', employeeId: '2', lines: [] });
        expect(result.error?.issues[0].message).toBe('Agregue al menos un producto.');
    });

    it('suma solo las cantidades válidas', () => {
        expect(orderTotal([line('2'), line('0'), line('x'), line('1', 10)])).toBe(15);
    });
});
