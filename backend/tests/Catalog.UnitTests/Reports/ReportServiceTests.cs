using Catalog.Application.Options;
using Catalog.Application.Reports;
using Moq;

namespace Catalog.UnitTests.Reports;

/// <summary>Rango y máximo de los reportes con el repositorio simulado (R69F, R70F).</summary>
public class ReportServiceTests
{
    private readonly Mock<IReportRepository> _reports = new(MockBehavior.Strict);

    [Fact]
    public async Task Both_days_of_the_range_are_included_in_utc()
    {
        var expected = new SalesPeriod(
            new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 14, 0, 0, 0, DateTimeKind.Utc));
        _reports.Setup(reports => reports.TopProductsAsync(expected, 4, 5, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _reports.Setup(reports => reports.SalesByEmployeeAsync(expected, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        var query = new TopProductsQuery
        {
            From = new(2026, 12, 1),
            To = new(2026, 12, 13),
            CategoryId = 4,
            SupplierId = 5,
        };

        await Service().TopProductsAsync(query, CancellationToken.None);
        await Service().SalesByEmployeeAsync(query, CancellationToken.None);

        _reports.VerifyAll();
    }

    [Fact]
    public async Task More_products_than_the_maximum_are_rejected_without_querying()
    {
        var result = await Service().TopProductsAsync(new() { Top = 101 }, CancellationToken.None);

        Assert.Null(result);
    }

    private ReportService Service() =>
        new(_reports.Object, Microsoft.Extensions.Options.Options.Create(new PaginationOptions()));
}
