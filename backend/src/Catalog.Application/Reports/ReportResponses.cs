namespace Catalog.Application.Reports;

public sealed record TopProductResponse(int ProductId, string ProductName, long UnitsSold);

/// <summary><see cref="Total"/> es la suma de las líneas, sin flete (R70F).</summary>
public sealed record EmployeeSalesResponse(int EmployeeId, string EmployeeName, int OrderCount, decimal Total);
