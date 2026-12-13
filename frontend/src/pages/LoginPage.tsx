import { zodResolver } from '@hookform/resolvers/zod';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { Navigate } from 'react-router';
import { z } from 'zod';
import { login, type Credentials } from '../api/auth';
import { toApiError } from '../api/errors';
import { saveToken } from '../auth/tokenStorage';
import { useSession } from '../auth/useSession';
import { Field } from '../components/Field';

const schema = z.object({
    userName: z.string().trim().min(1, 'El usuario es obligatorio.'),
    password: z.string().min(1, 'La contraseña es obligatoria.').max(128, 'Máximo 128 caracteres.'),
});

export function LoginPage() {
    const { token, expired } = useSession();
    const [failure, setFailure] = useState('');
    const {
        register,
        handleSubmit,
        formState: { errors, isSubmitting },
    } = useForm<Credentials>({
        resolver: zodResolver(schema),
        defaultValues: { userName: '', password: '' },
    });

    if (token) {
        return <Navigate to="/products" replace />;
    }

    const submit = handleSubmit(async (values) => {
        setFailure('');
        try {
            saveToken(await login(values));
        } catch (error) {
            setFailure(toApiError(error).message);
        }
    });

    return (
        <main className="mx-auto flex min-h-screen max-w-sm flex-col justify-center px-4">
            <h1 className="text-center">Iniciar sesión</h1>
            {expired && (
                <p className="notice mb-4" role="status">
                    La sesión venció. Inicie sesión de nuevo.
                </p>
            )}
            <form className="form" onSubmit={submit} noValidate>
                <Field id="userName" label="Usuario" error={errors.userName?.message}>
                    <input id="userName" autoComplete="username" {...register('userName')} />
                </Field>
                <Field id="password" label="Contraseña" error={errors.password?.message}>
                    <input
                        id="password"
                        type="password"
                        autoComplete="current-password"
                        {...register('password')}
                    />
                </Field>
                {failure && (
                    <p className="error" role="alert">
                        {failure}
                    </p>
                )}
                <button type="submit" disabled={isSubmitting}>
                    Entrar
                </button>
            </form>
        </main>
    );
}
