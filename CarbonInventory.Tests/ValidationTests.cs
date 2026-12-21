using System.ComponentModel.DataAnnotations;
using CarbonInventory.Api.Dtos;

namespace CarbonInventory.Tests;

public class ValidationTests
{
    [Fact]
    public void ActivityRequest_Valid_HasNoErrors()
    {
        var request = new ActivityRequest { FacilityId = 1, EmissionFactorId = 1, ReportingPeriodId = 1, Quantity = 5m };

        Assert.Empty(Validate(request));
    }

    [Fact]
    public void ActivityRequest_ZeroQuantity_IsRejected()
    {
        var request = new ActivityRequest { FacilityId = 1, EmissionFactorId = 1, ReportingPeriodId = 1, Quantity = 0m };

        Assert.Contains(Validate(request), e => e.MemberNames.Contains(nameof(ActivityRequest.Quantity)));
    }

    [Fact]
    public void EmissionFactorRequest_ScopeOutOfRange_IsRejected()
    {
        var request = new EmissionFactorRequest { Name = "Газ", Unit = "м3", KgCo2ePerUnit = 2m, Scope = 4 };

        Assert.Contains(Validate(request), e => e.MemberNames.Contains(nameof(EmissionFactorRequest.Scope)));
    }

    private static List<ValidationResult> Validate(object request)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true);
        return results;
    }
}
