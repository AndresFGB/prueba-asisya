interface StaleNoticeProps {
    message: string;
    onReload: () => void;
}

/** Alguien cambió el registro mientras se editaba (R51F). */
export function StaleNotice({ message, onReload }: StaleNoticeProps) {
    return (
        <div className="error sm:col-span-2" role="alert">
            <p>{message}</p>
            <button type="button" className="button-secondary" onClick={onReload}>
                Recargar datos
            </button>
        </div>
    );
}
