import { NavLink, Outlet } from 'react-router';
import { endSession } from '../auth/tokenStorage';

export function AppLayout() {
    return (
        <>
            <header>
                <nav>
                    <NavLink to="/products">Productos</NavLink>
                    <NavLink to="/categories">Categorías</NavLink>
                    <NavLink to="/bulk-loads">Generación masiva</NavLink>
                    <button type="button" onClick={() => endSession()}>
                        Cerrar sesión
                    </button>
                </nav>
            </header>
            <main>
                <Outlet />
            </main>
        </>
    );
}
