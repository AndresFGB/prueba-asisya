import { describe, expect, it } from 'vitest';
import { readFilters, toSearchParams } from './listParams';

describe('listParams', () => {
    it('lee la URL y omite los criterios vacíos', () => {
        const filters = readFilters(
            new URLSearchParams('search=rack&minPrice=&sortBy=price&page=3'),
        );

        expect(toSearchParams(filters).toString()).toBe('search=rack&sortBy=price');
    });

    it('conserva la página solo cuando se pide', () => {
        const filters = readFilters(new URLSearchParams('categoryId=2'));

        expect(toSearchParams(filters, 4).toString()).toBe('categoryId=2&page=4');
        expect(toSearchParams(filters, 1).toString()).toBe('categoryId=2');
    });
});
