import { http } from './http';

export interface TopProduct {
    productId: number;
    productName: string;
    unitsSold: number;
}

export interface EmployeeSales {
    employeeId: number;
    employeeName: string;
    orderCount: number;
    total: number;
}

export async function listTopProducts(params: URLSearchParams, signal?: AbortSignal) {
    const { data } = await http.get<TopProduct[]>('/reports/top-products', { params, signal });
    return data;
}

export async function listSalesByEmployee(params: URLSearchParams, signal?: AbortSignal) {
    const { data } = await http.get<EmployeeSales[]>('/reports/sales-by-employee', {
        params,
        signal,
    });
    return data;
}
