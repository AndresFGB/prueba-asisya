using Catalog.Application.BulkLoads;

namespace Catalog.UnitTests.BulkLoads;

/// <summary>Productos aleatorios de SERVIDORES y CLOUD con valores controlados (R05I, R06F).</summary>
public class ProductGeneratorTests
{
    [Fact]
    public void Generate_with_minimum_values_builds_a_server_with_the_lowest_price_and_zeros()
    {
        var product = Assert.Single(new ProductGenerator().Generate(1, 7, new(10, 20), new MinRandom()));

        Assert.Equal(10, product.CategoryId);
        Assert.Equal("Servidor rack 1U 32 GB", product.ProductName);
        Assert.Equal(100_000m, product.UnitPrice);
        Assert.Equal((short)0, product.UnitsInStock);
        Assert.Equal((short)0, product.UnitsOnOrder);
        Assert.Equal((short)0, product.ReorderLevel);
        Assert.True(product.Discontinued);
        Assert.Equal("1 unidad", product.QuantityPerUnit);
        Assert.Equal(7, product.BulkLoadId);
    }

    [Fact]
    public void Generate_with_maximum_values_builds_a_cloud_product_with_the_highest_numbers()
    {
        var product = Assert.Single(new ProductGenerator().Generate(1, 7, new(10, 20), new MaxRandom()));

        Assert.Equal(20, product.CategoryId);
        Assert.Equal("Respaldo en la nube 1000 GB", product.ProductName);
        Assert.Equal(99_999_999m, product.UnitPrice);
        Assert.Equal((short)1_000, product.UnitsInStock);
        Assert.Equal((short)100, product.UnitsOnOrder);
        Assert.Equal((short)50, product.ReorderLevel);
        Assert.False(product.Discontinued);
        Assert.Equal("1 mes", product.QuantityPerUnit);
        Assert.Equal(7, product.BulkLoadId);
    }

    [Fact]
    public void Generate_returns_the_requested_number_of_products()
    {
        var products = new ProductGenerator().Generate(5, 3, new(10, 20), new MinRandom());

        Assert.Equal(5, products.Count);
        Assert.All(products, product => Assert.Equal(3, product.BulkLoadId));
    }

    [Fact]
    public void Every_template_name_fits_in_the_forty_character_column()
    {
        var names = ProductGenerator.ServerTemplates
            .Concat(ProductGenerator.CloudTemplates)
            .SelectMany(template => template.AllNames())
            .ToArray();

        Assert.NotEmpty(names);
        Assert.All(names, name => Assert.True(name.Length <= 40, name));
    }

    private sealed class MinRandom : IRandomSource
    {
        public int Next(int minInclusive, int maxExclusive) => minInclusive;
    }

    private sealed class MaxRandom : IRandomSource
    {
        public int Next(int minInclusive, int maxExclusive) => maxExclusive - 1;
    }
}
