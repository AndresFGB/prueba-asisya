import { useCallback, useState } from 'react';
import { Field } from './Field';
import { useResource } from './useResource';

export interface Option {
    value: string;
    label: string;
}

interface PickerProps<T extends Option> {
    id: string;
    label: string;
    value: string;
    emptyLabel: string;
    /** Debe ser estable (definida fuera del componente): cambiarla vuelve a cargar. */
    load: (search: string, signal: AbortSignal) => Promise<T[]>;
    onChange: (value: string, option?: T) => void;
    /** Nombre de la opción inicial, por si no está en la primera página. */
    selectedLabel?: string | null;
    error?: string;
}

/** Lista con búsqueda por nombre, para recursos que la API entrega por páginas. */
export function Picker<T extends Option>(props: PickerProps<T>) {
    const { id, label, value, emptyLabel, load, onChange, selectedLabel, error } = props;
    const [search, setSearch] = useState('');
    const [chosen, setChosen] = useState<Option>();
    const loadOptions = useCallback((signal: AbortSignal) => load(search, signal), [load, search]);
    const { data: options = [], error: loadError } = useResource(loadOptions);
    const hidden = value !== '' && !options.some((option) => option.value === value);

    return (
        <Field id={id} label={label} error={error ?? loadError?.message}>
            <input
                type="search"
                aria-label={`Buscar ${label.toLowerCase()}`}
                placeholder="Buscar por nombre"
                maxLength={40}
                value={search}
                onChange={(event) => setSearch(event.target.value)}
                // Intro no debe enviar el formulario que contiene la búsqueda.
                onKeyDown={(event) => event.key === 'Enter' && event.preventDefault()}
            />
            <select
                id={id}
                value={value}
                onChange={(event) => {
                    const option = options.find((item) => item.value === event.target.value);
                    setChosen(option);
                    onChange(event.target.value, option);
                }}
            >
                <option value="">{emptyLabel}</option>
                {hidden && (
                    <option value={value}>
                        {chosen?.value === value ? chosen.label : (selectedLabel ?? `#${value}`)}
                    </option>
                )}
                {options.map((option) => (
                    <option key={option.value} value={option.value}>
                        {option.label}
                    </option>
                ))}
            </select>
        </Field>
    );
}
