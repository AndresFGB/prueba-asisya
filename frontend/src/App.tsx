import { Navigate, type RouteObject } from 'react-router';
import { ProtectedRoute } from './auth/ProtectedRoute';
import { AppLayout } from './components/AppLayout';
import { AuditPage } from './pages/AuditPage';
import { BulkLoadPage } from './pages/BulkLoadPage';
import { CategoriesPage } from './pages/CategoriesPage';
import { CompaniesPage } from './pages/CompaniesPage';
import { LoginPage } from './pages/LoginPage';
import { OrderDetailPage } from './pages/OrderDetailPage';
import { OrderFormPage } from './pages/OrderFormPage';
import { OrderListPage } from './pages/OrderListPage';
import { ProductFormPage } from './pages/ProductFormPage';
import { ProductListPage } from './pages/ProductListPage';
import { ReportsPage } from './pages/ReportsPage';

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
                    {
                        path: '/suppliers',
                        element: <CompaniesPage key="suppliers" resource="suppliers" />,
                    },
                    {
                        path: '/customers',
                        element: <CompaniesPage key="customers" resource="customers" />,
                    },
                    { path: '/orders', element: <OrderListPage /> },
                    { path: '/orders/new', element: <OrderFormPage /> },
                    { path: '/orders/:id', element: <OrderDetailPage /> },
                    { path: '/reports', element: <ReportsPage /> },
                    { path: '/audit', element: <AuditPage /> },
                    { path: '/bulk-loads', element: <BulkLoadPage /> },
                    { path: '/bulk-loads/:id', element: <BulkLoadPage /> },
                ],
            },
        ],
    },
    { path: '*', element: <Navigate to="/products" replace /> },
];
