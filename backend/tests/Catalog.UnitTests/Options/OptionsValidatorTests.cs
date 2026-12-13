using Catalog.Application.Options;
using Microsoft.Extensions.Options;

namespace Catalog.UnitTests.Options;

/// <summary>Validación de los parámetros configurables (R35NF), sin host ni base de datos.</summary>
public class OptionsValidatorTests
{
    [Fact]
    public void Default_values_are_valid()
    {
        Assert.True(new PaginationOptionsValidator().Validate(null, new PaginationOptions()).Succeeded);
        Assert.True(new BulkLoadOptionsValidator().Validate(null, new BulkLoadOptions()).Succeeded);
        Assert.True(new JwtOptionsValidator().Validate(null, new JwtOptions { SigningKey = new string('k', 32) }).Succeeded);
        Assert.True(new CacheOptionsValidator().Validate(null, new CacheOptions()).Succeeded);
    }

    [Fact]
    public void Default_values_match_the_configuration_table()
    {
        var pagination = new PaginationOptions();
        var bulkLoad = new BulkLoadOptions();

        Assert.Equal(20, pagination.DefaultPageSize);
        Assert.Equal(100, pagination.MaxPageSize);
        Assert.Equal(100_000, bulkLoad.MaxProducts);
        Assert.Equal(5_000, bulkLoad.BatchSize);
        Assert.Equal(1_000, bulkLoad.MaxErrors);
        Assert.Equal(60, new JwtOptions().ExpirationMinutes);
        Assert.Equal(30, new CacheOptions().DurationSeconds);
    }

    [Theory]
    [InlineData(0, 100, "DefaultPageSize")]
    [InlineData(-1, 100, "DefaultPageSize")]
    [InlineData(20, 0, "MaxPageSize")]
    public void Pagination_rejects_non_positive_values(int defaultPageSize, int maxPageSize, string parameter)
    {
        var options = new PaginationOptions { DefaultPageSize = defaultPageSize, MaxPageSize = maxPageSize };

        AssertFailsNaming(new PaginationOptionsValidator().Validate(null, options), $"Pagination:{parameter}");
    }

    [Fact]
    public void Pagination_rejects_default_page_size_greater_than_maximum()
    {
        var options = new PaginationOptions { DefaultPageSize = 101, MaxPageSize = 100 };

        AssertFailsNaming(new PaginationOptionsValidator().Validate(null, options), "Pagination:DefaultPageSize");
    }

    [Fact]
    public void Pagination_accepts_default_page_size_equal_to_maximum()
    {
        var options = new PaginationOptions { DefaultPageSize = 50, MaxPageSize = 50 };

        Assert.True(new PaginationOptionsValidator().Validate(null, options).Succeeded);
    }

    [Theory]
    [InlineData(0, 5_000, 1_000, "MaxProducts")]
    [InlineData(100_000, 0, 1_000, "BatchSize")]
    [InlineData(100_000, 5_000, -5, "MaxErrors")]
    public void Bulk_load_rejects_non_positive_values(int maxProducts, int batchSize, int maxErrors, string parameter)
    {
        var options = new BulkLoadOptions { MaxProducts = maxProducts, BatchSize = batchSize, MaxErrors = maxErrors };

        AssertFailsNaming(new BulkLoadOptionsValidator().Validate(null, options), $"BulkLoad:{parameter}");
    }

    [Fact]
    public void Bulk_load_rejects_a_non_positive_poll_interval()
    {
        var options = new BulkLoadOptions { PollIntervalMilliseconds = 0 };

        AssertFailsNaming(
            new BulkLoadOptionsValidator().Validate(null, options),
            "BulkLoad:PollIntervalMilliseconds");
    }

    [Fact]
    public void Jwt_rejects_non_positive_expiration()
    {
        AssertFailsNaming(
            new JwtOptionsValidator().Validate(null, new JwtOptions { ExpirationMinutes = 0 }),
            "Jwt:ExpirationMinutes");
    }

    [Fact]
    public void Cache_rejects_non_positive_duration()
    {
        AssertFailsNaming(
            new CacheOptionsValidator().Validate(null, new CacheOptions { DurationSeconds = -30 }),
            "Cache:DurationSeconds");
    }

    private static void AssertFailsNaming(ValidateOptionsResult result, string parameter)
    {
        Assert.True(result.Failed);
        Assert.Contains(result.Failures!, failure => failure.Contains(parameter, StringComparison.Ordinal));
    }
}
