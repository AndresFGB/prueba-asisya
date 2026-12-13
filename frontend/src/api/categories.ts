import { http, NO_CACHE } from './http';

export interface Category {
    categoryId: number;
    categoryName: string;
    description: string | null;
    picture: string | null;
    version: number;
}

export type NewCategory = Omit<Category, 'categoryId' | 'version'>;

export async function listCategories(signal?: AbortSignal) {
    const { data } = await http.get<Category[]>('/categories', { signal, headers: NO_CACHE });
    return data;
}

export async function createCategory(category: NewCategory) {
    const { data } = await http.post<Category>('/categories', category);
    return data;
}

export async function updateCategory(id: number, category: NewCategory, version: number) {
    await http.put(`/categories/${id}`, { ...category, version });
}

export async function deleteCategory(id: number, reason: string) {
    await http.delete(`/categories/${id}`, { params: { reason } });
}
