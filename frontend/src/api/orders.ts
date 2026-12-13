import { http } from './http';
import type { Page } from './pages';

export type OrderStatus = 'Pendiente' | 'Despachada' | 'Cancelada';

export interface OrderSummary {
    orderId: number;
    orderDate: string;
    status: OrderStatus;
    customerName: string | null;
    employeeName: string | null;
}

export interface OrderLine {
    productId: number;
    productName: string | null;
    unitPrice: number;
    quantity: number;
    discount: number;
    lineTotal: number;
}

export interface Order extends OrderSummary {
    shippedDate: string | null;
    shipperName: string | null;
    lines: OrderLine[];
    total: number;
}

export interface NewOrder {
    customerId: number;
    employeeId: number;
    lines: { productId: number; quantity: number }[];
}

export interface Employee {
    employeeId: number;
    firstName: string;
    lastName: string;
    title: string | null;
}

export interface Shipper {
    shipperId: number;
    companyName: string;
}

export async function listOrders(params: URLSearchParams, signal?: AbortSignal) {
    const { data } = await http.get<Page<OrderSummary>>('/orders', { params, signal });
    return data;
}

export async function getOrder(id: string, signal?: AbortSignal) {
    const { data } = await http.get<Order>(`/orders/${encodeURIComponent(id)}`, { signal });
    return data;
}

export async function createOrder(order: NewOrder) {
    const { data } = await http.post<Order>('/orders', order);
    return data;
}

export async function shipOrder(id: number, shipperId: number) {
    await http.post(`/orders/${id}/ship`, { shipperId });
}

export async function cancelOrder(id: number) {
    await http.post(`/orders/${id}/cancel`);
}

export async function listEmployees(signal?: AbortSignal) {
    const { data } = await http.get<Employee[]>('/employees', { signal });
    return data;
}

export async function listShippers(signal?: AbortSignal) {
    const { data } = await http.get<Shipper[]>('/shippers', { signal });
    return data;
}
