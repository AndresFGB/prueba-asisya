using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Catalog.Application.Auth;
using Catalog.Application.Categories;
using Catalog.Application.Products;

namespace Catalog.UnitTests.Catalog;

/// <summary>Reglas de entrada de la API (R02F, R04F, R31NF, S-04, S-15).</summary>
public class RequestValidationTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("/img/categorias/servidores.webp")]
    [InlineData("/")]
    [InlineData("http://ejemplo.test/a.png")]
    [InlineData("HTTPS://ejemplo.test/a.png")]
    public void Picture_accepts_relative_paths_and_web_urls(string? picture)
    {
        Assert.Empty(Invalid(new CreateCategoryRequest { CategoryName = "CLOUD", Picture = picture }));
    }

    [Theory]
    [InlineData("")]
    [InlineData("img/a.png")]
    [InlineData("ftp://ejemplo.test/a.png")]
    [InlineData("javascript:alert(1)")]
    [InlineData("//otro.test/a.png")]
    [InlineData("/\\otro.test/a.png")]
    [InlineData("http://")]
    [InlineData("/con espacio.png")]
    [InlineData("/nulo\0.png")]
    public void Picture_rejects_other_formats(string picture)
    {
        var request = new CreateCategoryRequest { CategoryName = "CLOUD", Picture = picture };

        Assert.Equal(["Picture"], Invalid(request));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("1234567890123456")]
    [InlineData("a\0b")]
    public void Category_name_is_required_and_bounded(string name)
    {
        Assert.Equal(["CategoryName"], Invalid(new CreateCategoryRequest { CategoryName = name }));
    }

    [Fact]
    public void Product_with_only_name_and_category_is_valid()
    {
        Assert.Empty(Invalid(new ProductRequest { ProductName = new string('a', 40), CategoryId = 1 }));
    }

    [Fact]
    public void Product_requires_name_and_category()
    {
        Assert.Equal(["CategoryId", "ProductName"], Invalid(new ProductRequest()));
    }

    [Theory]
    [InlineData("0", true)]
    [InlineData("99999999.99", true)]
    [InlineData("10.500", true)]
    [InlineData("-0.01", false)]
    [InlineData("100000000", false)]
    [InlineData("1.005", false)]
    public void Unit_price_fits_the_column(string price, bool valid)
    {
        var request = Product();
        request.UnitPrice = decimal.Parse(price, CultureInfo.InvariantCulture);

        Assert.Equal(valid ? [] : ["UnitPrice"], Invalid(request));
    }

    [Fact]
    public void Negative_quantities_and_long_texts_are_rejected()
    {
        var request = Product();
        request.ProductName = new string('a', 41);
        request.QuantityPerUnit = new string('a', 21);
        request.UnitsInStock = -1;
        request.UnitsOnOrder = -1;
        request.ReorderLevel = -1;

        Assert.Equal(
            ["ProductName", "QuantityPerUnit", "ReorderLevel", "UnitsInStock", "UnitsOnOrder"],
            Invalid(request));
    }

    [Fact]
    public void Login_user_name_rejects_the_null_character()
    {
        Assert.Equal(["UserName"], Invalid(new LoginRequest { UserName = "a\0", Password = "clave" }));
    }

    private static ProductRequest Product() => new() { ProductName = "VM", CategoryId = 1 };

    private static string[] Invalid(object request)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true);

        return [.. results.SelectMany(result => result.MemberNames).Distinct().Order(StringComparer.Ordinal)];
    }
}
