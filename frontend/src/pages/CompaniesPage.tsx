import { zodResolver } from '@hookform/resolvers/zod';
import { useCallback, useState } from 'react';
import { useForm } from 'react-hook-form';
import {
    companyId,
    createCompany,
    listCompanies,
    updateCompany,
    type Company,
    type CompanyInput,
    type CompanyResource,
} from '../api/companies';
import { toApiError } from '../api/errors';
import {
    COMPANY_FIELDS,
    companySchema,
    toCompanyForm,
    type CompanyForm,
} from '../companies/companySchema';
import { Field } from '../components/Field';
import { useResource } from '../components/useResource';

const TEXTS = {
    suppliers: { title: 'Proveedores', singular: 'proveedor' },
    customers: { title: 'Clientes', singular: 'cliente' },
};

/** Crear, listar, buscar y editar proveedores o clientes (R74F). */
export function CompaniesPage({ resource }: { resource: CompanyResource }) {
    const { title, singular } = TEXTS[resource];
    const [search, setSearch] = useState('');
    const [page, setPage] = useState(1);
    const [editing, setEditing] = useState<Company>();
    const [failure, setFailure] = useState('');
    const load = useCallback(
        (signal: AbortSignal) => listCompanies(resource, { search, page }, signal),
        [resource, search, page],
    );
    const { data, error: loadError, reload } = useResource(load);
    const {
        register,
        handleSubmit,
        reset,
        setError,
        formState: { errors, isSubmitting },
    } = useForm<CompanyForm, unknown, CompanyInput>({
        resolver: zodResolver(companySchema),
        defaultValues: toCompanyForm(),
    });

    const open = (company?: Company) => {
        setFailure('');
        setEditing(company);
        reset(toCompanyForm(company));
    };

    const submit = handleSubmit(async (input) => {
        setFailure('');
        try {
            if (editing) {
                await updateCompany(resource, companyId(editing), input);
            } else {
                await createCompany(resource, input);
            }
            open();
            reload();
        } catch (error) {
            const { message, fieldErrors } = toApiError(error);
            for (const [name, fieldMessage] of Object.entries(fieldErrors)) {
                if (name in companySchema.shape) {
                    setError(name as keyof CompanyForm, { message: fieldMessage });
                }
            }
            setFailure(message);
        }
    });

    const fields = [
        ...COMPANY_FIELDS,
        ...(resource === 'suppliers'
            ? [{ name: 'homePage' as const, label: 'Página web', max: undefined }]
            : []),
    ];

    return (
        <>
            <h1>{title}</h1>
            <form className="form max-w-2xl sm:grid-cols-2" onSubmit={submit} noValidate>
                <h2 className="sm:col-span-2">
                    {editing ? `Editar ${editing.companyName}` : `Nuevo ${singular}`}
                </h2>
                {fields.map(({ name, label, max }) => (
                    <Field key={name} id={name} label={label} error={errors[name]?.message}>
                        <input id={name} maxLength={max} {...register(name)} />
                    </Field>
                ))}
                {failure && (
                    <p className="error sm:col-span-2" role="alert">
                        {failure}
                    </p>
                )}
                <button type="submit" disabled={isSubmitting}>
                    Guardar
                </button>
                {editing && (
                    <button type="button" className="button-secondary" onClick={() => open()}>
                        Cancelar edición
                    </button>
                )}
            </form>

            <div className="my-6 max-w-sm">
                <Field id="companySearch" label="Buscar por nombre">
                    <input
                        id="companySearch"
                        type="search"
                        maxLength={40}
                        value={search}
                        onChange={(event) => {
                            setSearch(event.target.value);
                            setPage(1);
                        }}
                    />
                </Field>
            </div>
            {loadError ? (
                <p className="error" role="alert">
                    {loadError.message}
                </p>
            ) : !data ? (
                <p>Cargando…</p>
            ) : (
                <>
                    <div className="table-card">
                        <table>
                            <thead>
                                <tr>
                                    <th>Nombre</th>
                                    <th>Contacto</th>
                                    <th>Ciudad</th>
                                    <th>Teléfono</th>
                                    <th>Acciones</th>
                                </tr>
                            </thead>
                            <tbody>
                                {data.items.map((company) => (
                                    <tr key={companyId(company)}>
                                        <td>{company.companyName}</td>
                                        <td>{company.contactName}</td>
                                        <td>{company.city}</td>
                                        <td>{company.phone}</td>
                                        <td>
                                            <button
                                                type="button"
                                                className="button-secondary"
                                                aria-label={`Editar ${company.companyName}`}
                                                onClick={() => open(company)}
                                            >
                                                Editar
                                            </button>
                                        </td>
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                    </div>
                    {data.items.length === 0 && <p>No hay resultados.</p>}
                    <div className="flex flex-wrap items-center justify-between gap-4 text-sm text-slate-600">
                        <button
                            type="button"
                            className="button-secondary"
                            disabled={data.page <= 1}
                            onClick={() => setPage(data.page - 1)}
                        >
                            Anterior
                        </button>
                        <span>
                            Página {data.page} de {Math.max(data.totalPages, 1)}
                        </span>
                        <button
                            type="button"
                            className="button-secondary"
                            disabled={data.page >= data.totalPages}
                            onClick={() => setPage(data.page + 1)}
                        >
                            Siguiente
                        </button>
                    </div>
                </>
            )}
        </>
    );
}
