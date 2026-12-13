using Catalog.Domain.Entities;

namespace Catalog.Application.Orders;

public static class OrderMappings
{
    public static Order ToOrder(this CreateOrderRequest request, DateTime nowUtc) =>
        new()
        {
            CustomerId = request.CustomerId,
            EmployeeId = request.EmployeeId,
            OrderDate = nowUtc,
            RequiredDate = request.RequiredDate?.UtcDateTime,
            Freight = request.Freight ?? 0m,
            ShipName = request.ShipName,
            ShipAddress = request.ShipAddress,
            ShipCity = request.ShipCity,
            ShipRegion = request.ShipRegion,
            ShipPostalCode = request.ShipPostalCode,
            ShipCountry = request.ShipCountry,
            Status = OrderStatus.Pendiente,
            Details =
            [
                .. request.Lines.Select(line => new OrderDetail
                {
                    ProductId = line.ProductId!.Value,
                    Quantity = line.Quantity!.Value,
                    Discount = line.Discount ?? 0m,
                }),
            ],
        };

    public static OrderSummaryResponse ToSummary(this Order order) =>
        new()
        {
            OrderId = order.OrderId,
            OrderDate = order.OrderDate,
            Status = order.Status.ToString(),
            CustomerId = order.CustomerId,
            CustomerName = order.Customer?.CompanyName,
            EmployeeId = order.EmployeeId,
            EmployeeName = FullName(order.Employee),
        };

    public static OrderResponse ToResponse(this Order order) =>
        new()
        {
            OrderId = order.OrderId,
            OrderDate = order.OrderDate,
            RequiredDate = order.RequiredDate,
            ShippedDate = order.ShippedDate,
            Status = order.Status.ToString(),
            CustomerId = order.CustomerId,
            CustomerName = order.Customer?.CompanyName,
            EmployeeId = order.EmployeeId,
            EmployeeName = FullName(order.Employee),
            ShipperId = order.ShipVia,
            ShipperName = order.Shipper?.CompanyName,
            Freight = order.Freight,
            ShipName = order.ShipName,
            ShipAddress = order.ShipAddress,
            ShipCity = order.ShipCity,
            ShipRegion = order.ShipRegion,
            ShipPostalCode = order.ShipPostalCode,
            ShipCountry = order.ShipCountry,
            Lines =
            [
                .. order.Details.OrderBy(detail => detail.ProductId).Select(detail => new OrderLineResponse
                {
                    ProductId = detail.ProductId,
                    ProductName = detail.Product?.ProductName,
                    UnitPrice = detail.UnitPrice,
                    Quantity = detail.Quantity,
                    Discount = detail.Discount,
                    LineTotal = detail.LineTotal,
                }),
            ],
            Total = order.Total,
        };

    private static string? FullName(Employee? employee) =>
        employee is null ? null : $"{employee.FirstName} {employee.LastName}";
}
