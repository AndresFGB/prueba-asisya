using System.ComponentModel.DataAnnotations;
using Catalog.Application.BulkLoads;
using Catalog.Domain.Entities;

namespace Catalog.UnitTests.BulkLoads;

/// <summary>Mapeo de la carga y validación del cuerpo de la solicitud (R05F, R28F).</summary>
public class BulkLoadMappingsTests
{
    private static readonly DateTime RequestedAt = new(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime StartedAt = new(2026, 12, 12, 10, 1, 0, DateTimeKind.Utc);
    private static readonly DateTime FinishedAt = new(2026, 12, 12, 10, 2, 0, DateTimeKind.Utc);

    [Fact]
    public void ToResponse_copies_every_field()
    {
        var load = new BulkLoad
        {
            BulkLoadId = 5,
            Status = BulkLoadStatus.EnProceso,
            Source = "Generador",
            Requested = 10_001,
            BatchSize = 5_000,
            TotalBatches = 3,
            ConfirmedBatches = 1,
            Inserted = 5_000,
            ProcessedBy = "r1",
            RequestedBy = 42,
            RequestedAt = RequestedAt,
            StartedAt = StartedAt,
            FinishedAt = FinishedAt,
        };

        var response = load.ToResponse();

        Assert.Equal(5, response.BulkLoadId);
        Assert.Equal("EnProceso", response.Status);
        Assert.Equal("Generador", response.Source);
        Assert.Equal(10_001, response.Requested);
        Assert.Equal(5_000, response.BatchSize);
        Assert.Equal(3, response.TotalBatches);
        Assert.Equal(1, response.ConfirmedBatches);
        Assert.Equal(5_000, response.Inserted);
        Assert.Equal("r1", response.ProcessedBy);
        Assert.Equal(42, response.RequestedBy);
        Assert.Equal(RequestedAt, response.RequestedAt);
        Assert.Equal(StartedAt, response.StartedAt);
        Assert.Equal(FinishedAt, response.FinishedAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-1)]
    public void Count_must_be_at_least_one(int? count)
    {
        var request = new GenerateBulkLoadRequest { Count = count };

        Assert.NotEmpty(Validate(request));
    }

    [Fact]
    public void Count_of_one_is_valid()
    {
        var request = new GenerateBulkLoadRequest { Count = 1 };

        Assert.Empty(Validate(request));
    }

    private static List<ValidationResult> Validate(GenerateBulkLoadRequest request)
    {
        var results = new List<ValidationResult>();
        _ = Validator.TryValidateObject(
            request,
            new ValidationContext(request),
            results,
            validateAllProperties: true);
        return results;
    }
}
