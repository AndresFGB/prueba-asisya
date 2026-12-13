import { zodResolver } from '@hookform/resolvers/zod';
import axios from 'axios';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { useNavigate, useParams } from 'react-router';
import { z } from 'zod';
import { generateProducts, getBulkLoad, type BulkLoad } from '../api/bulkLoads';
import { toApiError } from '../api/errors';
import { Field } from '../components/Field';

const POLL_MILLISECONDS = 2000;

const STATUS_LABELS = {
    Pendiente: 'Pendiente',
    EnProceso: 'En proceso',
    Completada: 'Completada',
    Fallida: 'Fallida',
};

// El máximo es configurable en la API: su rechazo se muestra tal como llega.
const schema = z.object({
    count: z
        .string()
        .trim()
        .regex(/^\d+$/, 'Escriba una cantidad entera.')
        .transform(Number)
        .pipe(z.number().min(1, 'Debe generar al menos un producto.')),
});

export function BulkLoadPage() {
    const { id } = useParams();
    const navigate = useNavigate();
    const [failure, setFailure] = useState('');
    const {
        register,
        handleSubmit,
        formState: { errors, isSubmitting },
    } = useForm<{ count: string }, unknown, { count: number }>({
        resolver: zodResolver(schema),
        defaultValues: { count: '100000' },
    });

    const submit = handleSubmit(async ({ count }) => {
        setFailure('');
        try {
            const load = await generateProducts(count);
            await navigate(`/bulk-loads/${load.bulkLoadId}`);
        } catch (error) {
            setFailure(toApiError(error).message);
        }
    });

    return (
        <>
            <h1>Generación masiva</h1>
            <form className="form" onSubmit={submit} noValidate>
                <Field id="count" label="Cantidad de productos" error={errors.count?.message}>
                    <input id="count" inputMode="numeric" {...register('count')} />
                </Field>
                {failure && (
                    <p className="error" role="alert">
                        {failure}
                    </p>
                )}
                <button type="submit" disabled={isSubmitting}>
                    Generar
                </button>
            </form>
            {id && !failure && <Progress key={id} id={id} />}
        </>
    );
}

/** Consulta la carga cada pocos segundos, sin peticiones solapadas, hasta que termina (R78F). */
function Progress({ id }: { id: string }) {
    const [load, setLoad] = useState<BulkLoad>();
    const [error, setError] = useState('');

    useEffect(() => {
        const controller = new AbortController();
        let timer: ReturnType<typeof setTimeout>;

        const poll = async () => {
            try {
                const current = await getBulkLoad(id, controller.signal);
                if (controller.signal.aborted) {
                    return;
                }
                setLoad(current);
                setError('');
                if (current.status === 'Completada' || current.status === 'Fallida') {
                    return;
                }
            } catch (failure) {
                if (controller.signal.aborted) {
                    return;
                }
                setError(toApiError(failure).message);
                // Una carga inexistente o un identificador inválido no se arreglan reintentando.
                const status = axios.isAxiosError(failure) ? failure.response?.status : undefined;
                if (status === 400 || status === 404) {
                    return;
                }
            }
            timer = setTimeout(poll, POLL_MILLISECONDS);
        };

        void poll();

        return () => {
            controller.abort();
            clearTimeout(timer);
        };
    }, [id]);

    const percent = load ? Math.floor((load.inserted / load.requested) * 100) : 0;

    return (
        <section aria-label="Avance de la carga" className="card mt-6 grid max-w-lg gap-3 p-6">
            <h2>Carga {id}</h2>
            {error && (
                <p className="error" role="alert">
                    {error}
                </p>
            )}
            {load && (
                <>
                    <progress aria-label="Avance" max={load.requested} value={load.inserted} />
                    <p role="status">
                        {STATUS_LABELS[load.status]}: {percent} % ({load.inserted} de{' '}
                        {load.requested} productos insertados)
                    </p>
                </>
            )}
        </section>
    );
}
