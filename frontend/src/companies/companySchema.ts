import { z } from 'zod';
import type { Company } from '../api/companies';

/** Campos de proveedores y clientes con las longitudes de la API (R54F, R59F). */
export const COMPANY_FIELDS = [
    { name: 'companyName', label: 'Nombre de la empresa', max: 40 },
    { name: 'contactName', label: 'Contacto', max: 30 },
    { name: 'contactTitle', label: 'Cargo del contacto', max: 30 },
    { name: 'address', label: 'Dirección', max: 60 },
    { name: 'city', label: 'Ciudad', max: 15 },
    { name: 'region', label: 'Región', max: 15 },
    { name: 'postalCode', label: 'Código postal', max: 10 },
    { name: 'country', label: 'País', max: 15 },
    { name: 'phone', label: 'Teléfono', max: 24 },
    { name: 'fax', label: 'Fax', max: 24 },
] as const;

const optional = (max?: number) =>
    z
        .string()
        .trim()
        .max(max ?? Number.MAX_SAFE_INTEGER, `Máximo ${max} caracteres.`)
        .transform((value) => value || null);

export const companySchema = z.object({
    companyName: z
        .string()
        .trim()
        .min(1, 'El nombre es obligatorio.')
        .max(40, 'Máximo 40 caracteres.'),
    contactName: optional(30),
    contactTitle: optional(30),
    address: optional(60),
    city: optional(15),
    region: optional(15),
    postalCode: optional(10),
    country: optional(15),
    phone: optional(24),
    fax: optional(24),
    homePage: optional(),
});

export type CompanyForm = z.input<typeof companySchema>;

export function toCompanyForm(company?: Company): CompanyForm {
    return Object.fromEntries(
        Object.keys(companySchema.shape).map((name) => [
            name,
            company?.[name as keyof CompanyForm] ?? '',
        ]),
    ) as CompanyForm;
}
