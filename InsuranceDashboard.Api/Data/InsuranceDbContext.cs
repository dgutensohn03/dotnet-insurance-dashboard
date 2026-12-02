using InsuranceDashboard.Shared.Models;
using Microsoft.EntityFrameworkCore;

namespace InsuranceDashboard.Api.Data;

public sealed class InsuranceDbContext(DbContextOptions<InsuranceDbContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<PolicyEntity> Policies => Set<PolicyEntity>();
    public DbSet<ClaimEntity> Claims => Set<ClaimEntity>();

    protected override void OnModelCreating(ModelBuilder model) => Configure(model);

    internal static void Configure(ModelBuilder model)
    {
        model.Entity<Customer>(e => {
            e.ToTable("Customers"); e.HasKey(x => x.Id);
            e.Ignore(x => x.PolicyCount); e.Ignore(x => x.TotalPremium);
            e.Property(x => x.Name).HasMaxLength(80);
            e.Property(x => x.State).HasMaxLength(2);
        });
        model.Entity<PolicyEntity>(e => {
            e.ToTable("Policies", t => t.HasCheckConstraint("CK_Policies_Premium", "PremiumCents >= 0"));
            e.HasKey(x => x.Id); e.HasIndex(x => x.PolicyNumber).IsUnique();
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<ClaimEntity>(e => {
            e.ToTable("Claims", t => t.HasCheckConstraint("CK_Claims_Amount", "AmountCents >= 0 AND AmountCents <= 100000000"));
            e.HasKey(x => x.Id); e.HasIndex(x => x.ClaimNumber).IsUnique();
            e.HasOne(x => x.Policy).WithMany().HasForeignKey(x => x.PolicyId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}

public sealed class PolicyEntity
{
    public int Id { get; set; }
    public string PolicyNumber { get; set; } = "";
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public string Type { get; set; } = "";
    public long PremiumCents { get; set; }
    public bool Active { get; set; }
    public DateOnly EffectiveDate { get; set; }
    public Policy ToModel() => new(Id, PolicyNumber, Customer.Name, Type, PremiumCents / 100m, Active, EffectiveDate);
}

public sealed class ClaimEntity
{
    public int Id { get; set; }
    public string ClaimNumber { get; set; } = "";
    public int PolicyId { get; set; }
    public PolicyEntity Policy { get; set; } = null!;
    public string Status { get; set; } = "Open";
    public long AmountCents { get; set; }
    public DateOnly LossDate { get; set; }
    public bool IsArchived { get; set; }
    public DateTimeOffset? ArchivedAt { get; set; }
    public DateTimeOffset LastUpdatedAt { get; set; }
    public Claim ToModel() => new() { Id=Id, ClaimNumber=ClaimNumber, PolicyNumber=Policy.PolicyNumber, Status=Status,
        Amount=AmountCents/100m, LossDate=LossDate, IsArchived=IsArchived, ArchivedAt=ArchivedAt, LastUpdatedAt=LastUpdatedAt };
}

public sealed class DomainConflictException(string message) : Exception(message);

public static class Money
{
    public static long ToCents(decimal value)
    {
        if (value < 0 || value > long.MaxValue / 100m || decimal.Truncate(value * 100m) != value * 100m)
            throw new DomainConflictException("Use a nonnegative amount with at most two decimal places.");
        return decimal.ToInt64(value * 100m);
    }
}
