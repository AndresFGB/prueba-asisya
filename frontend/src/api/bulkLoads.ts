import { http } from './http';

export type BulkLoadStatus =
    'Pendiente' | 'EnProceso' | 'Completada' | 'Fallida' | 'Parcial' | 'Cancelada' | 'Deshecha';

export interface BulkLoadError {
    position: number;
    batchNumber: number;
    field: string | null;
    code: string;
    message: string;
}

export interface BulkLoad {
    bulkLoadId: number;
    status: BulkLoadStatus;
    target: 'Productos' | 'Ordenes';
    requested: number;
    inserted: number;
    failed: number;
    confirmedBatches: number;
    totalBatches: number;
    cancelRequested: boolean;
    resumeCount: number;
    requestedAt: string;
    errors: BulkLoadError[];
}

export interface BulkLoadPageData {
    items: BulkLoad[];
    page: number;
    totalPages: number;
    totalCount: number;
    maxProducts: number;
}

const BASE = '/products/bulk-loads';

export async function generateProducts(count: number) {
    const { data } = await http.post<BulkLoad>(`${BASE}/generate`, { count });
    return data;
}

export async function listBulkLoads(page: number, signal?: AbortSignal) {
    const { data } = await http.get<BulkLoadPageData>(BASE, { params: { page }, signal });
    return data;
}

export async function getBulkLoad(id: string, signal?: AbortSignal) {
    const { data } = await http.get<BulkLoad>(`${BASE}/${encodeURIComponent(id)}`, { signal });
    return data;
}

export async function cancelBulkLoad(id: number) {
    await http.post(`${BASE}/${id}/cancel`);
}

export async function retryBulkLoad(id: number) {
    await http.post(`${BASE}/${id}/retry`);
}

export async function undoBulkLoad(id: number, reason: string) {
    const { data } = await http.delete<{ deleted: number; discontinued: number }>(`${BASE}/${id}`, {
        params: { reason },
    });
    return data;
}

export async function importProducts(file: File) {
    const form = new FormData();
    form.append('file', file);
    const { data } = await http.post<BulkLoad>(`${BASE}/import`, form);
    return data;
}
