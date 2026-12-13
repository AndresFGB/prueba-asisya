import { describe, expect, it } from 'vitest';
import { categorySchema, isImageUrl } from './categorySchema';

const valid = { categoryName: 'CLOUD', description: '', picture: '' };

describe('categorySchema', () => {
    it('envía como null lo opcional vacío', () => {
        expect(categorySchema.parse(valid)).toEqual({
            categoryName: 'CLOUD',
            description: null,
            picture: null,
        });
    });

    it.each(['', '   ', 'x'.repeat(16)])('rechaza el nombre «%s»', (categoryName) => {
        expect(categorySchema.safeParse({ ...valid, categoryName }).success).toBe(false);
    });

    it('acepta rutas y URL http; rechaza lo demás', () => {
        expect(isImageUrl('/img/categorias/cloud.svg')).toBe(true);
        expect(isImageUrl('https://ejemplo.test/a.png')).toBe(true);
        expect(isImageUrl('//otro.test/a.png')).toBe(false);
        expect(isImageUrl('javascript:alert(1)')).toBe(false);
        expect(isImageUrl('img/a.png')).toBe(false);
    });
});
