import { http } from './http';
import type { Page } from './pages';

/** Proveedores y clientes comparten contrato; `homePage` solo lo tienen los proveedores. */
export interface CompanyInput {
    companyName: string;
    contactName: string | null;
    contactTitle: string | null;
    address: string | null;
    city: string | null;
    region: string | null;
    postalCode: string | null;
    country: string | null;
    phone: string | null;
    fax: string | null;
    homePage: string | null;
}

export type Company = CompanyInput & { supplierId?: number; customerId?: number };

export type CompanyResource = 'suppliers' | 'customers';

export const companyId = (company: Company) => (company.supplierId ?? company.customerId)!;

export async function listCompanies(
    resource: CompanyResource,
    params: { search?: string; page?: number; pageSize?: number },
    signal?: AbortSignal,
) {
    const { data } = await http.get<Page<Company>>(`/${resource}`, { params, signal });
    return data;
}

export async function createCompany(resource: CompanyResource, company: CompanyInput) {
    const { data } = await http.post<Company>(`/${resource}`, company);
    return data;
}

export async function updateCompany(resource: CompanyResource, id: number, company: CompanyInput) {
    const { data } = await http.put<Company>(`/${resource}/${id}`, company);
    return data;
}
