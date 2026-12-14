import { zodResolver } from '@hookform/resolvers/zod';
import { useState } from 'react';
import { useController, useFieldArray, useForm, useWatch } from 'react-hook-form';
import { Link, useNavigate } from 'react-router';
import { toApiError } from '../api/errors';
import { createOrder, listEmployees, type Employee } from '../api/orders';
import { Field } from '../components/Field';
import { Picker } from '../components/Picker';
import { loadCustomerOptions, loadProductOptions } from '../components/pickers';
import { useResource } from '../components/useResource';
import { orderSchema, orderTotal, type OrderForm, type OrderValues } from '../orders/orderSchema';
import { formatMoney } from '../money';

/** Registrar una orden (R75F). */
export function OrderFormPage() {
    const { data: employees, error } = useResource(listEmployees);

    return (
        <>
            <h1>Nueva orden</h1>
            {error ? (
                <p className="error" role="alert">
                    {error.message}
                </p>
            ) : !employees ? (
                <p>Cargando…</p>
            ) : (
                <OrderFields employees={employees} />
            )}
        </>
    );
}

function OrderFields({ employees }: { employees: Employee[] }) {
    const navigate = useNavigate();
    const [failure, setFailure] = useState('');
    const {
        control,
        register,
        handleSubmit,
        formState: { errors, isSubmitting },
    } = useForm<OrderForm, unknown, OrderValues>({
        resolver: zodResolver(orderSchema),
        defaultValues: { customerId: '', employeeId: '', lines: [] },
    });
    const { field: customer } = useController({ control, name: 'customerId' });
    const { fields, append, remove } = useFieldArray({ control, name: 'lines' });
    const lines = useWatch({ control, name: 'lines' });

    const submit = handleSubmit(async ({ customerId, employeeId, lines: chosen }) => {
        setFailure('');
        try {
            const order = await createOrder({
                customerId,
                employeeId,
                lines: chosen.map(({ productId, quantity }) => ({ productId, quantity })),
            });
            await navigate(`/orders/${order.orderId}`);
        } catch (error) {
            setFailure(toApiError(error).message);
        }
    });

    return (
        <form className="form max-w-3xl" onSubmit={submit} noValidate>
            <Picker
                id="customerId"
                label="Cliente"
                emptyLabel="Seleccione…"
                load={loadCustomerOptions}
                value={customer.value}
                onChange={customer.onChange}
                error={errors.customerId?.message}
            />
            <Field id="employeeId" label="Vendedor" error={errors.employeeId?.message}>
                <select id="employeeId" {...register('employeeId')}>
                    <option value="">Seleccione…</option>
                    {employees.map((employee) => (
                        <option key={employee.employeeId} value={employee.employeeId}>
                            {employee.firstName} {employee.lastName}
                        </option>
                    ))}
                </select>
            </Field>
            <Picker
                id="product"
                label="Producto"
                emptyLabel="Agregar un producto…"
                load={loadProductOptions}
                value=""
                onChange={(_, option) => {
                    // Cada producto va en una sola línea.
                    if (option && !lines.some((line) => String(line.productId) === option.value)) {
                        append({
                            productId: Number(option.value),
                            productName: option.name,
                            unitPrice: option.unitPrice,
                            quantity: '1',
                        });
                    }
                }}
                error={errors.lines?.message ?? errors.lines?.root?.message}
            />
            {fields.map((line, index) => (
                <div key={line.id} className="grid items-end gap-3 sm:grid-cols-[1fr_8rem_auto]">
                    <span>
                        {line.productName} — {formatMoney(line.unitPrice)}
                    </span>
                    <Field
                        id={`quantity-${line.productId}`}
                        label={`Cantidad de ${line.productName}`}
                        error={errors.lines?.[index]?.quantity?.message}
                    >
                        <input
                            id={`quantity-${line.productId}`}
                            inputMode="numeric"
                            {...register(`lines.${index}.quantity`)}
                        />
                    </Field>
                    <button
                        type="button"
                        className="button-secondary"
                        onClick={() => remove(index)}
                    >
                        Quitar
                    </button>
                </div>
            ))}
            <p className="text-lg font-semibold">Total: {formatMoney(orderTotal(lines))}</p>
            {failure && (
                <p className="error" role="alert">
                    {failure}
                </p>
            )}
            <button type="submit" disabled={isSubmitting}>
                Registrar orden
            </button>
            <Link to="/orders" className="text-center">
                Cancelar
            </Link>
        </form>
    );
}
