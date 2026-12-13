/** Criterios del listado; sus nombres son los parámetros de `GET /products` y de la URL. */
export const FILTER_NAMES = [
    'search',
    'categoryId',
    'minPrice',
    'maxPrice',
    'sortBy',
    'sortDirection',
] as const;

export type Filters = Record<(typeof FILTER_NAMES)[number], string>;

export function readFilters(params: URLSearchParams): Filters {
    return Object.fromEntries(
        FILTER_NAMES.map((name) => [name, params.get(name) ?? '']),
    ) as Filters;
}

/** Omite los vacíos y la primera página, que son los valores por defecto. */
export function toSearchParams(filters: Filters, page = 1) {
    const params = new URLSearchParams();
    for (const name of FILTER_NAMES) {
        const value = filters[name].trim();
        if (value) {
            params.set(name, value);
        }
    }
    if (page > 1) {
        params.set('page', String(page));
    }
    return params;
}
