import { act, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import type { InternalAxiosRequestConfig } from 'axios';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { saveToken } from '../auth/tokenStorage';
import * as files from '../products/saveFile';
import { fakeApi } from '../test/fakeApi';
import { fakeToken } from '../test/fakeToken';
import { renderApp } from '../test/renderApp';

function productsApi() {
    return fakeApi((r) => {
        if (r.url === '/categories') {
            return [200, [{ categoryId: 2, categoryName: 'CLOUD' }]];
        }
        const params = r.params as URLSearchParams;
        if (r.url === '/products/export') {
            return [200, new Blob()];
        }
        const page = Number(params.get('page') ?? 1);
        const productName = `${params.get('search') ?? 'Servidor'} p${page}`;
        return [
            200,
            { items: [{ productId: page, productName }], page, totalPages: 3, totalCount: 41 },
        ];
    });
}

const lastQuery = (requests: InternalAxiosRequestConfig[]) =>
    requests
        .filter((r) => r.url === '/products')
        .at(-1)!
        .params.toString();

describe('ProductListPage', () => {
    beforeEach(() => saveToken(fakeToken()));

    it('busca, filtra y ordena pidiendo esos parámetros', async () => {
        const requests = productsApi();
        renderApp('/products?page=2');
        await screen.findByText('Servidor p2');
        await screen.findByRole('option', { name: 'CLOUD' });

        await userEvent.type(screen.getByLabelText('Buscar por nombre'), 'rack');
        await userEvent.type(screen.getByLabelText('Precio mínimo'), '10');
        await userEvent.click(screen.getByRole('button', { name: 'Buscar' }));
        await screen.findByText('rack p1');
        await userEvent.selectOptions(screen.getByLabelText('Categoría'), 'CLOUD');
        await userEvent.selectOptions(screen.getByLabelText('Ordenar por'), 'price');
        await userEvent.selectOptions(screen.getByLabelText('Sentido'), 'desc');

        await waitFor(() =>
            expect(lastQuery(requests)).toBe(
                'search=rack&categoryId=2&minPrice=10&sortBy=price&sortDirection=desc',
            ),
        );
    });

    it('pagina conservando los criterios y «atrás» los restaura', async () => {
        const requests = productsApi();
        const router = renderApp('/products?search=rack');
        await screen.findByText('rack p1');

        await userEvent.click(screen.getByRole('button', { name: 'Siguiente' }));
        await screen.findByText('rack p2');
        expect(lastQuery(requests)).toBe('search=rack&page=2');

        await act(() => router.navigate(-1));
        await screen.findByText('rack p1');
        expect((screen.getByLabelText('Buscar por nombre') as HTMLInputElement).value).toBe('rack');
    });

    it('elimina solo con motivo y vuelve a cargar el listado', async () => {
        let items = [{ productId: 4, productName: 'Servidor' }];
        const requests = fakeApi((r) => {
            if (r.method === 'delete') {
                items = [];
                return [204];
            }
            return r.url === '/categories'
                ? [200, []]
                : [200, { items, page: 1, totalPages: 1, totalCount: items.length }];
        });
        renderApp('/products');

        await userEvent.click(await screen.findByRole('button', { name: 'Eliminar Servidor' }));
        await userEvent.click(screen.getByRole('button', { name: 'Confirmar eliminación' }));
        expect((await screen.findByRole('alert')).textContent).toContain('motivo');
        expect(requests.some((r) => r.method === 'delete')).toBe(false);

        await userEvent.type(screen.getByLabelText('Motivo'), 'obsoleto');
        await userEvent.click(screen.getByRole('button', { name: 'Confirmar eliminación' }));

        expect(await screen.findByText('No hay productos con esos criterios.')).toBeDefined();
        const sent = requests.find((r) => r.method === 'delete')!;
        expect([sent.url, sent.params]).toEqual(['/products/4', { reason: 'obsoleto' }]);
    });

    it('informa el error de la API', async () => {
        fakeApi((r) =>
            r.url === '/categories'
                ? [200, []]
                : [
                      400,
                      {
                          errors: {
                              MaxPrice: ['El precio mínimo no puede ser mayor que el máximo.'],
                          },
                      },
                  ],
        );

        renderApp('/products?minPrice=9&maxPrice=1');

        expect((await screen.findByRole('alert')).textContent).toContain('no puede ser mayor');
    });

    it('descarga la exportación con los filtros aplicados y sin la página', async () => {
        const saved = vi.spyOn(files, 'saveFile').mockImplementation(() => {});
        const requests = productsApi();
        renderApp('/products?categoryId=2&page=2');
        await screen.findByText('Servidor p2');

        await userEvent.click(screen.getByRole('button', { name: 'Exportar CSV' }));

        await waitFor(() => expect(saved).toHaveBeenCalledWith(expect.anything(), 'productos.csv'));
        const request = requests.find((r) => r.url === '/products/export')!;
        expect((request.params as URLSearchParams).toString()).toBe('categoryId=2');
        expect(request.responseType).toBe('blob');
    });
});
