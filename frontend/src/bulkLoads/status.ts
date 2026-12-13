import type { BulkLoad, BulkLoadStatus } from '../api/bulkLoads';

export const STATUS_LABELS: Record<BulkLoadStatus, string> = {
    Pendiente: 'Pendiente',
    EnProceso: 'En proceso',
    Completada: 'Completada',
    Fallida: 'Fallida',
    Parcial: 'Parcial',
    Cancelada: 'Cancelada',
    Deshecha: 'Deshecha',
};

export const isRunning = (load: BulkLoad) =>
    load.status === 'Pendiente' || load.status === 'EnProceso';

export const percentOf = (load: BulkLoad) => Math.floor((load.inserted / load.requested) * 100);

/** Solo las acciones que la API admite en ese estado (R48F). */
export function actionsFor(load: BulkLoad) {
    const retry = load.status === 'Parcial' || load.status === 'Fallida';
    return {
        cancel: isRunning(load),
        retry,
        // Una carga de órdenes no crea productos: no hay nada que deshacer.
        undo:
            load.target !== 'Ordenes' &&
            (retry || load.status === 'Completada' || load.status === 'Cancelada'),
    };
}
