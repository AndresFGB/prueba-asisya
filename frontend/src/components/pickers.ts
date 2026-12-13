import { companyId, listCompanies, type CompanyResource } from '../api/companies';
import { listProducts } from '../api/products';
import type { Option } from './Picker';

const companyOptions =
    (resource: CompanyResource) =>
    async (search: string, signal: AbortSignal): Promise<Option[]> => {
        const page = await listCompanies(resource, { search, pageSize: 100 }, signal);
        return page.items.map((company) => ({
            value: String(companyId(company)),
            label: company.companyName,
        }));
    };

export const loadSupplierOptions = companyOptions('suppliers');
export const loadCustomerOptions = companyOptions('customers');

export interface ProductOption extends Option {
    name: string;
    unitPrice: number;
}

export async function loadProductOptions(
    search: string,
    signal: AbortSignal,
): Promise<ProductOption[]> {
    const page = await listProducts(new URLSearchParams(search ? { search } : {}), signal);
    return page.items.map((product) => ({
        value: String(product.productId),
        label: `${product.productName} (#${product.productId})`,
        name: product.productName,
        unitPrice: product.unitPrice ?? 0,
    }));
}
