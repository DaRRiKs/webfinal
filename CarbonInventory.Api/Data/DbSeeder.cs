using CarbonInventory.Api.Entities;
using CarbonInventory.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace CarbonInventory.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.Facilities.AnyAsync())
        {
            return;
        }

        var plant = new Facility { Name = "Завод «Северный»", City = "Павлодар" };
        var office = new Facility { Name = "Головной офис", City = "Астана" };
        var fleet = new Facility { Name = "Автопарк", City = "Алматы" };

        const string demoSource = "Демонстрационные данные";
        var diesel = new EmissionFactor { Name = "Дизельное топливо", Unit = "л", KgCo2ePerUnit = 2.687m, Scope = 1, Source = demoSource };
        var gas = new EmissionFactor { Name = "Природный газ", Unit = "м3", KgCo2ePerUnit = 2.02m, Scope = 1, Source = demoSource };
        var electricity = new EmissionFactor { Name = "Электроэнергия сети", Unit = "кВт·ч", KgCo2ePerUnit = 0.636m, Scope = 2, Source = demoSource };
        var heat = new EmissionFactor { Name = "Теплоэнергия", Unit = "Гкал", KgCo2ePerUnit = 280m, Scope = 2, Source = demoSource };
        var flights = new EmissionFactor { Name = "Авиаперелёты", Unit = "пасс·км", KgCo2ePerUnit = 0.156m, Scope = 3, Source = demoSource };

        var approved = new ReportingPeriod
        {
            Year = 2026,
            Quarter = 3,
            Status = PeriodStatus.Approved,
            ApprovedAt = new DateTime(2026, 10, 20, 0, 0, 0, DateTimeKind.Utc)
        };
        var draft = new ReportingPeriod { Year = 2026, Quarter = 4 };

        db.Facilities.AddRange(plant, office, fleet);
        db.EmissionFactors.AddRange(diesel, gas, electricity, heat, flights);
        db.ReportingPeriods.AddRange(approved, draft);
        db.ActivityRecords.AddRange(
            CreateRecord(plant, gas, approved, 85_000m),
            CreateRecord(plant, electricity, approved, 820_000m),
            CreateRecord(office, electricity, approved, 58_000m),
            CreateRecord(office, flights, approved, 90_000m),
            CreateRecord(fleet, diesel, approved, 17_500m),
            CreateRecord(plant, gas, draft, 150_000m),
            CreateRecord(plant, electricity, draft, 790_000m),
            CreateRecord(office, heat, draft, 210m),
            CreateRecord(fleet, diesel, draft, 16_800m));

        await db.SaveChangesAsync();
    }

    private static ActivityRecord CreateRecord(Facility facility, EmissionFactor factor, ReportingPeriod period, decimal quantity) =>
        new()
        {
            Facility = facility,
            EmissionFactor = factor,
            ReportingPeriod = period,
            Quantity = quantity,
            FactorValueUsed = factor.KgCo2ePerUnit,
            EmissionsTonnes = EmissionCalculator.ToTonnes(quantity, factor.KgCo2ePerUnit)
        };
}
