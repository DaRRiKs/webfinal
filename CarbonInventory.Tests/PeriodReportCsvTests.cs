using System.Text;
using CarbonInventory.Api.Dtos;
using CarbonInventory.Api.Entities;
using CarbonInventory.Api.Services;

namespace CarbonInventory.Tests;

public class PeriodReportCsvTests
{
    [Fact]
    public void Encode_FormatsTotalsAndEscapesUntrustedFacilityLabels()
    {
        var report = new PeriodReport("2026-Q4", PeriodStatus.Draft, 1.25m, 1,
            [new ScopeTotal(1, 1.25m, 100m)],
            [new FacilityTotal("=1+2, \"Завод\"\nСеверный", 1.25m, 100m)]);

        var bytes = PeriodReportCsv.Encode(report);
        var csv = Encoding.UTF8.GetString(bytes);

        Assert.StartsWith("\uFEFFperiod,status,group,label,tonnes_co2e,share_percent,record_count\r\n", csv);
        Assert.Contains("2026-Q4,Draft,total,,1.25,,1\r\n", csv);
        Assert.Contains("2026-Q4,Draft,scope,1,1.25,100,\r\n", csv);
        Assert.EndsWith("2026-Q4,Draft,facility,\"'=1+2, \"\"Завод\"\"\nСеверный\",1.25,100,\r\n", csv);
    }
}
