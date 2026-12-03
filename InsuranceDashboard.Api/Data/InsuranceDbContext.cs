using InsuranceDashboard.Shared.Models;
using Microsoft.EntityFrameworkCore;

namespace InsuranceDashboard.Api.Data;

public sealed class InsuranceDbContext(DbContextOptions<InsuranceDbContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<PolicyEntity> Policies => Set<PolicyEntity>();
    public DbSet<ClaimEntity> Claims => Set<ClaimEntity>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();

    // The record write and event commit together, including generated IDs.
    public async Task SaveAuditedAsync(object entity, string entityType, string action)
    {
        ChangeTracker.DetectChanges();
        var entry = Entry(entity);
        var isNew = entry.State == EntityState.Added;
        if (!isNew && entry.State != EntityState.Modified && entry.State != EntityState.Unchanged)
            throw new InvalidOperationException("Only tracked create/update operations may be audited.");
        var changed = string.Join(",", entry.Properties
            .Where(p => isNew || p.IsModified)
            .Select(p => p.Metadata.Name)
            .Where(n => n != "Id" && n != "Revision")
            .OrderBy(n => n, StringComparer.Ordinal));
        var revision = entry.Property("Revision");
        revision.CurrentValue = isNew ? 1L : checked((long)revision.OriginalValue! + 1L);
        await using var transaction = await Database.BeginTransactionAsync();
        await SaveChangesAsync();
        AuditEvents.Add(new AuditEvent
        {
            EntityType = entityType, EntityId = (int)entry.Property("Id").CurrentValue!,
            Revision = (long)revision.CurrentValue!, Action = action, ChangedFields = changed,
            OccurredAt = DateTimeOffset.UtcNow
        });
        await SaveChangesAsync();
        await transaction.CommitAsync();
    }

    protected override void OnModelCreating(ModelBuilder model) => Configure(model);

    internal static void Configure(ModelBuilder model)
    {
        model.Entity<Customer>(e => {
            e.Property<long>("Revision").HasDefaultValue(1L).IsConcurrencyToken();
            e.ToTable("Customers"); e.HasKey(x => x.Id);
            e.Ignore(x => x.PolicyCount); e.Ignore(x => x.TotalPremium);
            e.Property(x => x.Name).HasMaxLength(80);
            e.Property(x => x.State).HasMaxLength(2);
        });
        model.Entity<PolicyEntity>(e => {
            e.Property<long>("Revision").HasDefaultValue(1L).IsConcurrencyToken();
            e.ToTable("Policies", t => t.HasCheckConstraint("CK_Policies_Premium", "PremiumCents >= 0"));
            e.HasKey(x => x.Id); e.HasIndex(x => x.PolicyNumber).IsUnique();
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<AuditEvent>(e => {
            e.ToTable("AuditEvents"); e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.EntityType, x.EntityId, x.Revision }).IsUnique();
        });
        model.Entity<ClaimEntity>(e => {
            e.Property<long>("Revision").HasDefaultValue(1L).IsConcurrencyToken();
            e.ToTable("Claims", t => t.HasCheckConstraint("CK_Claims_Amount", "AmountCents >= 0 AND AmountCents <= 100000000"));
            e.HasKey(x => x.Id); e.HasIndex(x => x.ClaimNumber).IsUnique();
            e.HasOne(x => x.Policy).WithMany().HasForeignKey(x => x.PolicyId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}

public sealed class PolicyEntity
{
    public int Id { get; set; }
    public long Revision { get; set; } = 1;
    public string PolicyNumber { get; set; } = "";
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public string Type { get; set; } = "";
    public long PremiumCents { get; set; }
    public bool Active { get; set; }
    public DateOnly EffectiveDate { get; set; }
    public Policy ToModel() => new(Id, PolicyNumber, Customer.Name, Type, PremiumCents / 100m, Active, EffectiveDate) { CustomerId = CustomerId, Revision = Revision };
}

public sealed class ClaimEntity
{
    public int Id { get; set; }
    public long Revision { get; set; } = 1;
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
        Amount=AmountCents/100m, LossDate=LossDate, IsArchived=IsArchived, ArchivedAt=ArchivedAt, LastUpdatedAt=LastUpdatedAt, Revision=Revision };
}

public sealed class AuditEvent
{
    public long Id { get; set; }
    public string EntityType { get; set; } = "";
    public int EntityId { get; set; }
    public long Revision { get; set; }
    public string Action { get; set; } = "";
    public string ChangedFields { get; set; } = "";
    public DateTimeOffset OccurredAt { get; set; }
}

public sealed class DomainConflictException(string message) : Exception(message);

public static class RecordRevision
{
    public static void Require(long expected, long actual)
    {
        if (expected < 1 || expected != actual)
            throw new DomainConflictException("The record has changed since it was opened. Reload the latest record before editing again.");
    }
}

public static class Money
{
    public static long ToCents(decimal value)
    {
        if (value < 0 || value > long.MaxValue / 100m || decimal.Truncate(value * 100m) != value * 100m)
            throw new DomainConflictException("Use a nonnegative amount with at most two decimal places.");
        return decimal.ToInt64(value * 100m);
    }
}
