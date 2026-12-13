namespace Catalog.Application.Customers;

public sealed class CustomerResponse
{
    public int CustomerId { get; init; }

    public string CompanyName { get; init; } = string.Empty;

    public string? ContactName { get; init; }

    public string? ContactTitle { get; init; }

    public string? Address { get; init; }

    public string? City { get; init; }

    public string? Region { get; init; }

    public string? PostalCode { get; init; }

    public string? Country { get; init; }

    public string? Phone { get; init; }

    public string? Fax { get; init; }
}
