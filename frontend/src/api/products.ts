import { http, NO_CACHE } from './http';

export interface ProductInput {
    productName: string;
    categoryId: number;
    supplierId: number | null;
    quantityPerUnit: string | null;
    unitPrice: number | null;
    unitsInStock: number | null;
    unitsOnOrder: number | null;
    reorderLevel: number | null;
    discontinued: boolean;
}

export interface Product {
    productId: number;
    productName: string;
    categoryId: number | null;
    categoryName: string | null;
    supplierId: number | null;
    supplierName: string | null;
    categoryPicture: string | null;
    quantityPerUnit: string | null;
    unitPrice: number | null;
    unitsInStock: number | null;
    unitsOnOrder: number | null;
    reorderLevel: number | null;
    discontinued: boolean | null;
    version: number;
}

export interface ProductPage {
    items: Product[];
    page: number;
    pageSize: number;
    totalCount: number;
    totalPages: number;
}

export async function listProducts(params: URLSearchParams, signal?: AbortSignal) {
    const { data } = await http.get<ProductPage>('/products', { params, signal });
    return data;
}

export async function getProduct(id: string, signal?: AbortSignal) {
    const { data } = await http.get<Product>(`/products/${encodeURIComponent(id)}`, {
        signal,
        headers: NO_CACHE,
    });
    return data;
}

export async function createProduct(product: ProductInput) {
    const { data } = await http.post<Product>('/products', product);
    return data;
}

export async function updateProduct(id: string, product: ProductInput, version: number) {
    const { data } = await http.put<Product>(`/products/${encodeURIComponent(id)}`, {
        ...product,
        version,
    });
    return data;
}

export async function deleteProduct(id: number, reason: string) {
    await http.delete(`/products/${id}`, { params: { reason } });
}

/** La descarga pasa por axios porque el token viaja en la cabecera. */
export async function exportProducts(params: URLSearchParams) {
    const { data } = await http.get<Blob>('/products/export', { params, responseType: 'blob' });
    return data;
}
