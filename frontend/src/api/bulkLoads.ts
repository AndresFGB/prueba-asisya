import { http } from './http';

export type BulkLoadStatus = 'Pendiente' | 'EnProceso' | 'Completada' | 'Fallida';

export interface BulkLoad {
    bulkLoadId: number;
    status: BulkLoadStatus;
    requested: number;
    inserted: number;
    confirmedBatches: number;
    totalBatches: number;
}

export async function generateProducts(count: number) {
    const { data } = await http.post<BulkLoad>('/products/bulk-loads/generate', { count });
    return data;
}

export async function getBulkLoad(id: string, signal?: AbortSignal) {
    const { data } = await http.get<BulkLoad>(`/products/bulk-loads/${encodeURIComponent(id)}`, {
        signal,
    });
    return data;
}
