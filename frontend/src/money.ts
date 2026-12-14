const pesos = new Intl.NumberFormat('es-CO', {
    style: 'currency',
    currency: 'COP',
    maximumFractionDigits: 0,
});

/** Solo para mostrar: en pesos, con puntos de miles y sin centavos. */
export const formatMoney = (value: number) => pesos.format(value);
