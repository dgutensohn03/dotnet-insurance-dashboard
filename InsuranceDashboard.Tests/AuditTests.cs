using Xunit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Data.Sqlite;
using InsuranceDashboard.Api.Data;
using InsuranceDashboard.Api.Repositories;
using InsuranceDashboard.Shared.Models;

namespace InsuranceDashboard.Tests;

public sealed class AuditTests
{
    private static DbContextOptions<InsuranceDbContext> Options(string path) =>
        new DbContextOptionsBuilder<InsuranceDbContext>().UseSqlite(new SqliteConnectionStringBuilder{DataSource=path,ForeignKeys=true,Pooling=false}.ToString()).Options;

    [Fact]
    public async Task UpgradePreservesRecordsAndAuditsLifecycleExactlyOnce()
    {
        var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".db");
        try
        {
            await using var db=new InsuranceDbContext(Options(path));
            await db.GetService<IMigrator>().MigrateAsync("20261202000100_InitialRelational");
            await db.Database.MigrateAsync();
            Assert.Equal(6,await db.Customers.CountAsync());
            var repository=new ClaimsRepository(db);
            var claim=await repository.AddAsync(new Claim{ClaimNumber="CLM-AUDIT",PolicyNumber="AUTO-1001",Amount=12.34m});
            var archived=(await repository.ArchiveAsync(claim.Id,claim.Revision))!;
            await repository.ArchiveAsync(claim.Id,archived.Revision);
            await repository.RestoreAsync(claim.Id,archived.Revision);
            var events=await db.AuditEvents.Where(x=>x.EntityType=="Claim"&&x.EntityId==claim.Id).OrderBy(x=>x.Revision).ToListAsync();
            Assert.Equal(new[]{"Create","Archive","Restore"},events.Select(x=>x.Action));
            Assert.Equal(new long[]{1,2,3},events.Select(x=>x.Revision));
            Assert.Contains("IsArchived",events[1].ChangedFields);
        }
        finally{File.Delete(path);}
    }

    [Fact]
    public async Task ConcurrentTrackedUpdateCannotOverwriteWinner()
    {
        var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".db");
        try
        {
            await using var first=new InsuranceDbContext(Options(path));
            await first.Database.MigrateAsync();
            await using var second=new InsuranceDbContext(Options(path));
            var original=await first.Customers.FindAsync(1);
            var stale=await second.Customers.FindAsync(1);
            Assert.NotNull(original);Assert.NotNull(stale);
            original!.Name="Winner";
            await first.SaveAuditedAsync(original,"Customer","Update");
            stale!.Name="Stale writer";
            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(()=>second.SaveAuditedAsync(stale,"Customer","Update"));
            await using var check=new InsuranceDbContext(Options(path));
            Assert.Equal("Winner",(await check.Customers.FindAsync(1))!.Name);
            Assert.Equal(1,await check.AuditEvents.CountAsync());
        }
        finally{File.Delete(path);}
    }

    [Fact]
    public async Task AuditInsertFailureRollsBackRecordWrite()
    {
        var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".db");
        try
        {
            await using(var db=new InsuranceDbContext(Options(path)))
            {
                await db.Database.MigrateAsync();
                await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER RejectAudit BEFORE INSERT ON AuditEvents BEGIN SELECT RAISE(ABORT, 'test audit failure'); END;");
                var repository=new ClaimsRepository(db);
                await Assert.ThrowsAsync<DbUpdateException>(()=>repository.AddAsync(new Claim{ClaimNumber="CLM-ROLLBACK",PolicyNumber="AUTO-1001",Amount=1m}));
            }
            await using var check=new InsuranceDbContext(Options(path));
            Assert.False(await check.Claims.AnyAsync(x=>x.ClaimNumber=="CLM-ROLLBACK"));
            Assert.Equal(0,await check.AuditEvents.CountAsync());
        }
        finally{File.Delete(path);}
    }
}
