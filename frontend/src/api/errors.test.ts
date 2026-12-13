import { AxiosError, type AxiosResponse } from 'axios';
import { describe, expect, it } from 'vitest';
import { toApiError } from './errors';

const failure = (status: number, data: unknown) =>
    new AxiosError('x', 'x', undefined, undefined, { status, data } as AxiosResponse);

describe('toApiError', () => {
    it('asigna los errores de validación a los campos en camelCase', () => {
        const error = toApiError(failure(400, { errors: { ProductName: ['Obligatorio.'] } }));

        expect(error.fieldErrors).toEqual({ productName: 'Obligatorio.' });
        expect(error.message).toBe('Obligatorio.');
    });

    it('usa el título del Problem Details', () => {
        expect(toApiError(failure(409, { title: 'Ya existe.' })).message).toBe('Ya existe.');
    });

    it('informa cuando no hay respuesta', () => {
        expect(toApiError(new Error('red')).message).toBe('No fue posible comunicarse con la API.');
    });
});
