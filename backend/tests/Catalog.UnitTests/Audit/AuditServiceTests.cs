using Catalog.Application.Audit;
using Catalog.Application.Options;
using Catalog.Domain.Entities;
using Moq;

namespace Catalog.UnitTests.Audit;

/// <summary>Filtros de la consulta y forma del evento (R22F, R24F, R27F).</summary>
public class AuditServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 13, 10, 0, 0, DateTimeKind.Utc);

    private readonly Mock<IAuditRepository> _audit = new(MockBehavior.Strict);

    [Fact]
    public async Task Filters_are_normalized_and_both_days_are_included()
    {
        var expected = new AuditFilter(0, 20, "Eliminar", "Producto", Now.Date, Now.Date.AddDays(1));
        _audit.Setup(audit => audit.ListAsync(expected, It.IsAny<CancellationToken>()))
            .ReturnsAsync(([new AuditLog { AuditId = 4, OldValues = """{"unitPrice":100}""" }], 1));

        var page = await Service().ListAsync(
            new AuditQuery
            {
                Action = "eliminar",
                EntityType = "producto",
                From = DateOnly.FromDateTime(Now),
                To = DateOnly.FromDateTime(Now),
            },
            CancellationToken.None);

        var item = Assert.Single(page!.Items);
        Assert.Equal(100, item.OldValues!.Value.GetProperty("unitPrice").GetInt32());
    }

    [Fact]
    public async Task A_page_above_the_maximum_is_rejected_without_querying() =>
        Assert.Null(await Service().ListAsync(new AuditQuery { PageSize = 101 }, CancellationToken.None));

    [Fact]
    public void A_failed_operation_keeps_the_old_values_but_no_new_ones()
    {
        var context = new Mock<IAuditContext>();
        context.SetupGet(request => request.UserName).Returns("admin");
        context.SetupGet(request => request.UserAgent).Returns(new string('a', 500));
        context.SetupGet(request => request.IpAddress).Returns(string.Empty);
        context.SetupGet(request => request.CorrelationId).Returns("c");
        context.SetupGet(request => request.Instance).Returns("r1");
        var draft = new AuditDraft(AuditActions.Update, AuditEntities.Product)
        {
            OldValues = new { UnitPrice = 100 },
            NewValues = new { UnitPrice = 150 },
            Failure = "x",
        };

        var log = draft.ToLog(context.Object, Now);

        Assert.Equal("Fallo: x", log.Result);
        Assert.Equal("""{"unitPrice":100}""", log.OldValues);
        Assert.Null(log.NewValues);
        Assert.Equal(AuditLog.UserAgentMaxLength, log.UserAgent.Length);
        Assert.Equal("desconocido", log.IpAddress);
    }

    private AuditService Service() =>
        new(_audit.Object, Microsoft.Extensions.Options.Options.Create(new PaginationOptions()));
}
