using Catalog.Application.Categories;

namespace Catalog.Application.Products;

/// <summary>Creación, consulta, actualización y eliminación de productos (R04F, R11F–R13F).</summary>
public sealed class ProductService(IProductRepository products, ICategoryRepository categories)
{
    /// <summary>Devuelve el producto creado, o null si la categoría no existe.</summary>
    public async Task<ProductResponse?> CreateAsync(ProductRequest request, CancellationToken cancellationToken)
    {
        // CategoryId llega validado como obligatorio; la existencia se comprueba aquí (diseño D3).
        var category = await categories.FindByIdAsync(request.CategoryId!.Value, cancellationToken);
        if (category is null)
        {
            return null;
        }

        var product = request.ToProduct();
        await products.AddAsync(product, cancellationToken);

        return product.ToResponse(category);
    }

    public async Task<ProductResponse?> GetAsync(int productId, CancellationToken cancellationToken)
    {
        var product = await products.FindWithCategoryAsync(productId, cancellationToken);

        return product?.ToResponse(product.Category);
    }

    public async Task<ProductUpdateResult> UpdateAsync(
        int productId,
        ProductRequest request,
        CancellationToken cancellationToken)
    {
        var product = await products.FindForUpdateAsync(productId, cancellationToken);
        if (product is null)
        {
            return new(ProductUpdateStatus.ProductNotFound);
        }

        var category = await categories.FindByIdAsync(request.CategoryId!.Value, cancellationToken);
        if (category is null)
        {
            return new(ProductUpdateStatus.CategoryNotFound);
        }

        request.ApplyTo(product);

        return await products.TrySaveAsync(product, cancellationToken)
            ? new(ProductUpdateStatus.Updated, product.ToResponse(category))
            : new(ProductUpdateStatus.ProductNotFound);
    }

    public Task<bool> DeleteAsync(int productId, CancellationToken cancellationToken) =>
        products.DeleteAsync(productId, cancellationToken);
}
