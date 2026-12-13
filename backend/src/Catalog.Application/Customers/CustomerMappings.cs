using Catalog.Domain.Entities;

namespace Catalog.Application.Customers;

public static class CustomerMappings
{
    public static Customer ToCustomer(this CustomerRequest request)
    {
        var customer = new Customer();
        request.ApplyTo(customer);
        return customer;
    }

    public static void ApplyTo(this CustomerRequest request, Customer customer)
    {
        customer.CompanyName = request.CompanyName.Trim();
        customer.ContactName = request.ContactName;
        customer.ContactTitle = request.ContactTitle;
        customer.Address = request.Address;
        customer.City = request.City;
        customer.Region = request.Region;
        customer.PostalCode = request.PostalCode;
        customer.Country = request.Country;
        customer.Phone = request.Phone;
        customer.Fax = request.Fax;
    }

    public static CustomerResponse ToResponse(this Customer customer) =>
        new()
        {
            CustomerId = customer.CustomerId,
            CompanyName = customer.CompanyName,
            ContactName = customer.ContactName,
            ContactTitle = customer.ContactTitle,
            Address = customer.Address,
            City = customer.City,
            Region = customer.Region,
            PostalCode = customer.PostalCode,
            Country = customer.Country,
            Phone = customer.Phone,
            Fax = customer.Fax,
        };
}
