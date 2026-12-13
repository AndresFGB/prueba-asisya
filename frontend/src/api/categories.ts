import { http } from './http';

export interface Category {
    categoryId: number;
    categoryName: string;
    description: string | null;
    picture: string | null;
}

export type NewCategory = Omit<Category, 'categoryId'>;

export async function listCategories(signal?: AbortSignal) {
    const { data } = await http.get<Category[]>('/categories', { signal });
    return data;
}

export async function createCategory(category: NewCategory) {
    const { data } = await http.post<Category>('/categories', category);
    return data;
}
