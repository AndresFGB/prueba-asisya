namespace Catalog.Application.BulkLoads;

public interface IOrderGenerator
{
    IReadOnlyList<OrderDraft> Generate(int count, int firstPosition, OrderSeedData data, DateTime nowUtc);
}
