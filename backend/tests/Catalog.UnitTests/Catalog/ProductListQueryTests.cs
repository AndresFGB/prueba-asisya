using System.ComponentModel.DataAnnotations;
using Catalog.Application.Products;

namespace Catalog.UnitTests.Catalog;

/// <summary>Parámetros del listado (SRS 0.6; R07F–R10F, R31NF, R36F).</summary>
public class ProductListQueryTests
{
    [Fact]
    public void Defaults_are_page_one_size_twenty_and_no_filters()
    {
        var query = new ProductListQuery();

        Assert.Empty(Invalid(query));
        Assert.Equal((1, 20), (query.Page, query.PageSize));
        Assert.Null(query.CategoryId);
        Assert.Null(query.MinPrice);
        Assert.Null(query.MaxPrice);
        Assert.Null(query.Search);
        Assert.Null(query.SortBy);
        Assert.Null(query.SortDirection);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Page_must_be_at_least_one(int page)
    {
        var query = new ProductListQuery { Page = page };

        Assert.Equal(["Page"], Invalid(query));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Page_size_must_be_at_least_one(int pageSize)
    {
        var query = new ProductListQuery { PageSize = pageSize };

        Assert.Equal(["PageSize"], Invalid(query));
    }

    [Theory]
    [InlineData("-0.01")]
    [InlineData("-100")]
    public void Negative_prices_are_rejected(string price)
    {
        var query = new ProductListQuery { MinPrice = decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture) };

        Assert.Equal(["MinPrice"], Invalid(query));
    }

    [Fact]
    public void Minimum_greater_than_maximum_is_rejected()
    {
        var query = new ProductListQuery { MinPrice = 500, MaxPrice = 100 };

        Assert.Equal(["MaxPrice"], Invalid(query));
    }

    [Fact]
    public void Equal_prices_and_open_ends_are_valid()
    {
        Assert.Empty(Invalid(new ProductListQuery { MinPrice = 100, MaxPrice = 100 }));
        Assert.Empty(Invalid(new ProductListQuery { MinPrice = 100 }));
        Assert.Empty(Invalid(new ProductListQuery { MaxPrice = 100 }));
    }

    [Theory]
    [InlineData("", true)]
    [InlineData("   ", true)]
    [InlineData("serv", true)]
    [InlineData("1234567890123456789012345678901234567890", true)]
    [InlineData("12345678901234567890123456789012345678901", false)]
    [InlineData("a\0b", false)]
    public void Search_is_bounded_and_rejects_the_null_character(string search, bool valid)
    {
        var query = new ProductListQuery { Search = search };

        Assert.Equal(valid ? [] : ["Search"], Invalid(query));
    }

    [Theory]
    [InlineData("name", ProductSortField.Name)]
    [InlineData("NAME", ProductSortField.Name)]
    [InlineData("nAmE", ProductSortField.Name)]
    [InlineData(" name ", ProductSortField.Name)]
    [InlineData("price", ProductSortField.Price)]
    [InlineData("PRICE", ProductSortField.Price)]
    [InlineData("pRiCe", ProductSortField.Price)]
    public void Allowed_sort_fields_are_case_insensitive(string sortBy, ProductSortField expected)
    {
        var query = new ProductListQuery { SortBy = sortBy };

        Assert.Empty(Invalid(query));
        Assert.True(ProductSorting.TryParseField(query.SortBy, out var field));
        Assert.Equal(expected, field);
    }

    [Theory]
    [InlineData("asc", ProductSortDirection.Ascending)]
    [InlineData("ASC", ProductSortDirection.Ascending)]
    [InlineData("aSc", ProductSortDirection.Ascending)]
    [InlineData("desc", ProductSortDirection.Descending)]
    [InlineData("DESC", ProductSortDirection.Descending)]
    [InlineData("dEsC", ProductSortDirection.Descending)]
    public void Allowed_directions_are_case_insensitive(string direction, ProductSortDirection expected)
    {
        var query = new ProductListQuery { SortDirection = direction };

        Assert.Empty(Invalid(query));
        Assert.True(ProductSorting.TryParseDirection(query.SortDirection, out var parsed));
        Assert.Equal(expected, parsed);
    }

    [Theory]
    [InlineData("id")]
    [InlineData("nombre")]
    [InlineData("ProductName; DROP TABLE \"Products\"")]
    [InlineData("name;--")]
    public void Unknown_sort_fields_are_rejected(string sortBy)
    {
        var query = new ProductListQuery { SortBy = sortBy };

        Assert.Equal(["SortBy"], Invalid(query));
        Assert.False(ProductSorting.TryParseField(sortBy, out _));
    }

    [Theory]
    [InlineData("ascending")]
    [InlineData("desc;--")]
    [InlineData("up")]
    public void Unknown_directions_are_rejected(string direction)
    {
        var query = new ProductListQuery { SortDirection = direction };

        Assert.Equal(["SortDirection"], Invalid(query));
        Assert.False(ProductSorting.TryParseDirection(direction, out _));
    }

    [Fact]
    public void Absent_sort_sorts_by_identifier_ascending()
    {
        var query = new ProductListQuery();

        Assert.True(ProductSorting.TryParseField(query.SortBy, out var field));
        Assert.True(ProductSorting.TryParseDirection(query.SortDirection, out var direction));
        Assert.Equal(ProductSortField.ProductId, field);
        Assert.Equal(ProductSortDirection.Ascending, direction);
    }

    private static string[] Invalid(object request)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true);

        return [.. results.SelectMany(result => result.MemberNames).Distinct().Order(StringComparer.Ordinal)];
    }
}
