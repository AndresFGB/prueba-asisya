import { Navigate, type RouteObject } from 'react-router';
import { ProtectedRoute } from './auth/ProtectedRoute';
import { AppLayout } from './components/AppLayout';
import { BulkLoadPage } from './pages/BulkLoadPage';
import { CategoriesPage } from './pages/CategoriesPage';
import { LoginPage } from './pages/LoginPage';
import { ProductFormPage } from './pages/ProductFormPage';
import { ProductListPage } from './pages/ProductListPage';

export const routes: RouteObject[] = [
    { path: '/login', element: <LoginPage /> },
    {
        element: <ProtectedRoute />,
        children: [
            {
                element: <AppLayout />,
                children: [
                    { path: '/products', element: <ProductListPage /> },
                    { path: '/products/new', element: <ProductFormPage key="new" /> },
                    { path: '/products/:id/edit', element: <ProductFormPage key="edit" /> },
                    { path: '/categories', element: <CategoriesPage /> },
                    { path: '/bulk-loads', element: <BulkLoadPage /> },
                    { path: '/bulk-loads/:id', element: <BulkLoadPage /> },
                ],
            },
        ],
    },
    { path: '*', element: <Navigate to="/products" replace /> },
];
