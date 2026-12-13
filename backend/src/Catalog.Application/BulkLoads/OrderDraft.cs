namespace Catalog.Application.BulkLoads;

/// <summary>Orden aleatoria aún sin guardar. <see cref="Position"/> es su lugar en la carga, desde 1.</summary>
public sealed record OrderDraft(
    int Position,
    int CustomerId,
    int EmployeeId,
    DateTime OrderDate,
    IReadOnlyList<OrderDraftLine> Lines);

public sealed record OrderDraftLine(int ProductId, short Quantity);

/// <summary>De dónde salen las órdenes: clientes, vendedores y productos sin descontinuar.</summary>
public sealed record OrderSeedData(
    IReadOnlyList<int> CustomerIds,
    IReadOnlyList<int> EmployeeIds,
    IReadOnlyList<int> ProductIds);
