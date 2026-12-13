using Catalog.Application.Products;
using Catalog.Domain.Entities;
using Moq;

namespace Catalog.UnitTests.Catalog;

/// <summary>La exportación usa los criterios del listado sin paginar (R35F).</summary>
public class ProductExportServiceTests
{
    [Fact]
    public async Task Every_product_of_the_filter_is_written_ignoring_the_page()
    {
        var repository = new Mock<IProductRepository>(MockBehavior.Strict);
        var exporter = new Mock<IProductExporter>(MockBehavior.Strict);
        var found = Mock.Of<IAsyncEnumerable<Product>>();
        var output = new MemoryStream();
        var expected = new ProductListFilter(
            0, int.MaxValue, 3, null, null, null, "serv", ProductSortField.Price, ProductSortDirection.Descending);
        repository.Setup(products => products.StreamAsync(expected, CancellationToken.None)).Returns(found);
        exporter.Setup(writer => writer.WriteAsync(output, found, CancellationToken.None)).Returns(Task.CompletedTask);

        await new ProductExportService(repository.Object, exporter.Object).WriteAsync(
            new ProductListQuery
            {
                Page = 4,
                PageSize = 5,
                CategoryId = 3,
                Search = " serv ",
                SortBy = "price",
                SortDirection = "desc",
            },
            output,
            CancellationToken.None);

        exporter.VerifyAll();
    }
}
