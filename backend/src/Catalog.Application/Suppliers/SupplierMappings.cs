using Catalog.Domain.Entities;

namespace Catalog.Application.Suppliers;

public static class SupplierMappings
{
    public static Supplier ToSupplier(this SupplierRequest request)
    {
        var supplier = new Supplier();
        request.ApplyTo(supplier);
        return supplier;
    }

    public static void ApplyTo(this SupplierRequest request, Supplier supplier)
    {
        supplier.CompanyName = request.CompanyName.Trim();
        supplier.ContactName = request.ContactName;
        supplier.ContactTitle = request.ContactTitle;
        supplier.Address = request.Address;
        supplier.City = request.City;
        supplier.Region = request.Region;
        supplier.PostalCode = request.PostalCode;
        supplier.Country = request.Country;
        supplier.Phone = request.Phone;
        supplier.Fax = request.Fax;
        supplier.HomePage = request.HomePage;
    }

    public static SupplierResponse ToResponse(this Supplier supplier) =>
        new()
        {
            SupplierId = supplier.SupplierId,
            CompanyName = supplier.CompanyName,
            ContactName = supplier.ContactName,
            ContactTitle = supplier.ContactTitle,
            Address = supplier.Address,
            City = supplier.City,
            Region = supplier.Region,
            PostalCode = supplier.PostalCode,
            Country = supplier.Country,
            Phone = supplier.Phone,
            Fax = supplier.Fax,
            HomePage = supplier.HomePage,
        };
}
