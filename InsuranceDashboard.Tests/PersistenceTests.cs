using Xunit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using InsuranceDashboard.Api.Data;
using InsuranceDashboard.Api.Repositories;
using InsuranceDashboard.Shared.Models;

namespace InsuranceDashboard.Tests;

public sealed class PersistenceTests
{
    [Fact]
    public async Task MigrationAndWritesSurviveReopeningDatabase()
    {
        var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".db");
        var options=new DbContextOptionsBuilder<InsuranceDbContext>().UseSqlite(new SqliteConnectionStringBuilder{DataSource=path,ForeignKeys=true,Pooling=false}.ToString()).Options;
        try
        {
            int id;
            await using(var db=new InsuranceDbContext(options))
            {
                await db.Database.MigrateAsync();
                Assert.Equal(6,await db.Policies.CountAsync());
                var claims=new ClaimsRepository(db);
                var created=await claims.AddAsync(new Claim{ClaimNumber="CLM-PERSIST",PolicyNumber="AUTO-1001",Amount=123.45m,Status="Open"});
                id=created.Id;await claims.ArchiveAsync(id,created.Revision);
                var customers=new CustomerRepository(db);
                await customers.UpdateAsync(1,new Customer(1,"Renamed customer","rename@example.invalid","CO",0,0));
            }
            await using(var db=new InsuranceDbContext(options))
            {
                await db.Database.MigrateAsync();
                var claims=new ClaimsRepository(db);var restored=await claims.GetByIdAsync(id);
                Assert.NotNull(restored);Assert.True(restored!.IsArchived);Assert.Equal(123.45m,restored.Amount);
                Assert.Equal("Renamed customer",(await new PolicyRepository(db).GetByIdAsync(1))!.CustomerName);
                Assert.False((await claims.RestoreAsync(id,restored.Revision))!.IsArchived);
                Assert.Equal(5,await db.Claims.CountAsync());
                Assert.Equal(1500m,(await new CustomerRepository(db).GetByIdAsync(1))!.TotalPremium);
                await Assert.ThrowsAsync<DomainConflictException>(()=>claims.AddAsync(new Claim{ClaimNumber="BAD",PolicyNumber="UNKNOWN",Amount=1m}));
                await Assert.ThrowsAsync<DbUpdateException>(()=>claims.AddAsync(new Claim{ClaimNumber="CLM-PERSIST",PolicyNumber="AUTO-1001",Amount=1m}));
            }
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void MoneyUsesExactCents()
    {
        Assert.Equal(12345L,Money.ToCents(123.45m));
        Assert.Throws<DomainConflictException>(()=>Money.ToCents(1.001m));
    }
}
