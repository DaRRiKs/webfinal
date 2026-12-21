using CarbonInventory.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace CarbonInventory.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Facility> Facilities => Set<Facility>();

    public DbSet<EmissionFactor> EmissionFactors => Set<EmissionFactor>();

    public DbSet<ReportingPeriod> ReportingPeriods => Set<ReportingPeriod>();

    public DbSet<ActivityRecord> ActivityRecords => Set<ActivityRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Facility>(entity =>
        {
            entity.Property(f => f.Name).HasMaxLength(200);
            entity.Property(f => f.City).HasMaxLength(100);
            entity.HasIndex(f => f.Name).IsUnique();
        });

        modelBuilder.Entity<EmissionFactor>(entity =>
        {
            entity.Property(f => f.Name).HasMaxLength(200);
            entity.Property(f => f.Unit).HasMaxLength(20);
            entity.Property(f => f.Source).HasMaxLength(500);
            entity.Property(f => f.KgCo2ePerUnit).HasPrecision(18, 4);
            entity.HasIndex(f => f.Name).IsUnique();
        });

        modelBuilder.Entity<ReportingPeriod>(entity =>
        {
            entity.Property(p => p.Status).HasConversion<string>().HasMaxLength(20);
            entity.HasIndex(p => new { p.Year, p.Quarter }).IsUnique();
        });

        modelBuilder.Entity<ActivityRecord>(entity =>
        {
            entity.Property(r => r.Quantity).HasPrecision(18, 4);
            entity.Property(r => r.FactorValueUsed).HasPrecision(18, 4);
            entity.Property(r => r.EmissionsTonnes).HasPrecision(18, 6);
            entity.Property(r => r.Comment).HasMaxLength(500);

            entity.HasOne(r => r.Facility).WithMany().HasForeignKey(r => r.FacilityId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(r => r.EmissionFactor).WithMany().HasForeignKey(r => r.EmissionFactorId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(r => r.ReportingPeriod).WithMany().HasForeignKey(r => r.ReportingPeriodId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
