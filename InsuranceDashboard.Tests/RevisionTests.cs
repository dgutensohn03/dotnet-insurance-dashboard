using Xunit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using InsuranceDashboard.Api.Data;
using InsuranceDashboard.Api.Repositories;
using InsuranceDashboard.Shared.Models;

namespace InsuranceDashboard.Tests;

public sealed class RevisionTests
{
    [Fact]
    public async Task StaleReadModelsCannotOverwriteLaterEdits()
    {
        var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".db");
        var options=new DbContextOptionsBuilder<InsuranceDbContext>().UseSqlite(new SqliteConnectionStringBuilder{DataSource=path,ForeignKeys=true,Pooling=false}.ToString()).Options;
        try
        {
            Claim staleClaim;
            Customer staleCustomer;
            Policy stalePolicy;
            await using(var db=new InsuranceDbContext(options))
            {
                await db.Database.MigrateAsync();
                staleClaim=(await new ClaimsRepository(db).GetByIdAsync(1))!;
                staleCustomer=(await new CustomerRepository(db).GetByIdAsync(1))!;
                stalePolicy=(await new PolicyRepository(db).GetByIdAsync(1))!;
                Assert.Equal(1L,staleClaim.Revision);
                Assert.Equal(1L,staleCustomer.Revision);
                Assert.Equal(1L,stalePolicy.Revision);
            }
            await using(var db=new InsuranceDbContext(options))
            {
                var claims=new ClaimsRepository(db);
                var claim=(await claims.GetByIdAsync(1))!;claim.Amount=4321.23m;
                Assert.Equal(2L,(await claims.UpdateAsync(1,claim))!.Revision);
                var customers=new CustomerRepository(db);
                var customer=(await customers.GetByIdAsync(1))!;customer.State="WA";
                Assert.Equal(2L,(await customers.UpdateAsync(1,customer))!.Revision);
                var policies=new PolicyRepository(db);
                var policy=(await policies.GetByIdAsync(1))!;
                Assert.Equal(2L,(await policies.UpdateAsync(1,policy with {Premium=222.22m}))!.Revision);
            }
            await using(var db=new InsuranceDbContext(options))
            {
                await Assert.ThrowsAsync<DomainConflictException>(()=>new ClaimsRepository(db).UpdateAsync(1,staleClaim));
                await Assert.ThrowsAsync<DomainConflictException>(()=>new CustomerRepository(db).UpdateAsync(1,staleCustomer));
                await Assert.ThrowsAsync<DomainConflictException>(()=>new PolicyRepository(db).UpdateAsync(1,stalePolicy));
                Assert.Equal(3,await db.AuditEvents.CountAsync());
                Assert.Equal(4321.23m,(await new ClaimsRepository(db).GetByIdAsync(1))!.Amount);
                Assert.Equal("WA",(await new CustomerRepository(db).GetByIdAsync(1))!.State);
                Assert.Equal(222.22m,(await new PolicyRepository(db).GetByIdAsync(1))!.Premium);
            }
        }
        finally{File.Delete(path);}
    }
}
