using FluentAssertions;
using GastroSpot.Shared.Models;
using GastroSpot.Web.Services;

namespace GastroSpot.Tests.Unit.Reports;

public class PdfReportServiceTests
{
    [Fact]
    public void BuildOrdersReport_ShouldReturnReadablePdfWithReportHeader()
    {
        var bytes = PdfReportService.BuildOrdersReport([
            new Order
            {
                Id = 7,
                CustomerName = "Łukasz Test",
                Status = OrderStatus.Pending,
                Type = OrderType.TakeAway,
                TotalAmount = 42.50m,
                OrderDate = new DateTime(2026, 8, 24, 12, 0, 0, DateTimeKind.Utc)
            }
        ]);

        bytes.Should().NotBeEmpty();
        System.Text.Encoding.ASCII.GetString(bytes).Should().Contain("%PDF-1.4");
        System.Text.Encoding.ASCII.GetString(bytes).Should().Contain("GASTRO-SPOT - Raport zamowien");
        System.Text.Encoding.ASCII.GetString(bytes).Should().Contain("%%EOF");
    }
}
