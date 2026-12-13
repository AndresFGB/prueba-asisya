import { describe, expect, it } from 'vitest';
import { productSchema, toFormValues } from './productSchema';

const valid = { ...toFormValues(), productName: 'Rack', categoryId: '2' };

const messages = (changes: object) =>
    productSchema.safeParse({ ...valid, ...changes }).error?.issues.map((issue) => issue.message);

describe('productSchema', () => {
    it('convierte a la petición y envía null en lo opcional vacío', () => {
        expect(productSchema.parse({ ...valid, unitPrice: '10,50', unitsInStock: '3' })).toEqual({
            productName: 'Rack',
            categoryId: 2,
            supplierId: null,
            quantityPerUnit: null,
            unitPrice: 10.5,
            unitsInStock: 3,
            unitsOnOrder: null,
            reorderLevel: null,
            discontinued: false,
        });
    });

    it.each([
        [{ productName: ' ' }, 'El nombre es obligatorio.'],
        [{ categoryId: '' }, 'La categoría es obligatoria.'],
        [{ unitPrice: '-1' }, 'No puede ser negativo.'],
        [{ unitsInStock: '-1' }, 'No puede ser negativo.'],
        [{ unitPrice: '1.005' }, 'Máximo dos decimales.'],
        [{ unitsInStock: '1.5' }, 'Debe ser un número entero.'],
        [{ reorderLevel: '32768' }, 'El máximo es 32767.'],
        [{ unitsOnOrder: '1e3' }, 'Escriba un número.'],
    ])('rechaza %o', (changes, message) => {
        expect(messages(changes)).toEqual([message]);
    });
});
