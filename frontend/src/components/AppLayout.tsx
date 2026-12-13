import { NavLink, Outlet } from 'react-router';
import { endSession } from '../auth/tokenStorage';

export function AppLayout() {
    return (
        <>
            <header className="bg-slate-900 shadow">
                <nav className="mx-auto flex max-w-6xl flex-wrap items-center gap-2 px-4 py-3">
                    <NavLink to="/products" className="nav-link">
                        Productos
                    </NavLink>
                    <NavLink to="/categories" className="nav-link">
                        Categorías
                    </NavLink>
                    <NavLink to="/bulk-loads" className="nav-link">
                        Generación masiva
                    </NavLink>
                    <NavLink to="/orders" className="nav-link">
                        Órdenes
                    </NavLink>
                    <NavLink to="/reports" className="nav-link">
                        Reportes
                    </NavLink>
                    <NavLink to="/audit" className="nav-link">
                        Auditoría
                    </NavLink>
                    <NavLink to="/suppliers" className="nav-link">
                        Proveedores
                    </NavLink>
                    <NavLink to="/customers" className="nav-link">
                        Clientes
                    </NavLink>
                    <button
                        type="button"
                        className="ml-auto text-slate-300 hover:bg-slate-800 hover:text-white"
                        onClick={() => endSession()}
                    >
                        Cerrar sesión
                    </button>
                </nav>
            </header>
            <main className="page">
                <Outlet />
            </main>
        </>
    );
}
