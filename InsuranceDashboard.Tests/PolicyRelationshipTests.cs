using Xunit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using InsuranceDashboard.Api.Data;
using InsuranceDashboard.Api.Repositories;
using InsuranceDashboard.Client.Services;
using InsuranceDashboard.Shared.Models;

namespace InsuranceDashboard.Tests;

public sealed class PolicyRelationshipTests
{
    [Fact]
    public async Task DemoDuplicateNamesRemainDistinctAndReassignmentUsesId()
    {
        var service = new DemoInsuranceDataService();
        var first = (await service.GetCustomersAsync()).Single(c=>c.Id==1);
        var second = (await service.GetCustomersAsync()).Single(c=>c.Id==2);
        await service.UpdateCustomerAsync(new Customer(second.Id,first.Name,second.Email,second.State,0,0){Revision=second.Revision});
        var policies = await service.GetPoliciesAsync();
        Assert.Equal(policies.Count(p=>p.CustomerId==first.Id&&p.Active),first.PolicyCount);
        Assert.Equal(policies.Count(p=>p.CustomerId==second.Id&&p.Active),second.PolicyCount);
        var policy = policies.Single(p=>p.Id==1);
        var updated = await service.UpdatePolicyAsync(policy with {CustomerId=second.Id,CustomerName="Untrusted"});
        Assert.Equal(second.Id,updated.CustomerId);
        Assert.Equal(second.Name,updated.CustomerName);
        await service.UpdateCustomerAsync(new Customer(second.Id,"Renamed second",second.Email,second.State,0,0){Revision=second.Revision});
        Assert.Equal("Renamed second",(await service.GetPoliciesAsync()).Single(p=>p.Id==1).CustomerName);
        Assert.All((await service.GetPoliciesAsync()).Where(p=>p.CustomerId==first.Id),p=>Assert.Equal(first.Name,p.CustomerName));
        await service.ArchiveCustomerAsync(first.Id,first.Revision);
        await Assert.ThrowsAsync<System.Net.Http.HttpRequestException>(()=>service.UpdatePolicyAsync(updated with {CustomerId=first.Id}));
        Assert.Equal(second.Id,(await service.GetPoliciesAsync()).Single(p=>p.Id==1).CustomerId);
    }

    [Fact]
    public async Task DatabaseReassignmentPersistsAndRejectsInvalidTargets()
    {
        var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".db");
        var options=new DbContextOptionsBuilder<InsuranceDbContext>().UseSqlite(new SqliteConnectionStringBuilder{DataSource=path,ForeignKeys=true,Pooling=false}.ToString()).Options;
        try
        {
            int targetId;
            await using(var db=new InsuranceDbContext(options))
            {
                await db.Database.MigrateAsync();
                var policies=new PolicyRepository(db);
                var customers=new CustomerRepository(db);
                var policy=(await policies.GetByIdAsync(1))!;
                var original=(await customers.GetByIdAsync(policy.CustomerId))!;
                var target=await customers.AddAsync(new Customer(0,original.Name,"duplicate@example.com","CO",0,0));
                targetId=target.Id;
                await Assert.ThrowsAsync<DomainConflictException>(()=>policies.UpdateAsync(1,policy with {CustomerId=999999}));
                var updated=(await policies.UpdateAsync(1,policy with {CustomerId=target.Id,CustomerName="Untrusted"}))!;
                Assert.Equal(target.Id,updated.CustomerId);
                Assert.Equal(target.Name,updated.CustomerName);
                Assert.Equal(updated.Premium*12m,(await customers.GetByIdAsync(target.Id))!.TotalPremium);
                await customers.ArchiveAsync(original.Id,original.Revision);
                await Assert.ThrowsAsync<DomainConflictException>(()=>policies.UpdateAsync(1,updated with {CustomerId=original.Id}));
                Assert.Equal(target.Id,(await policies.GetByIdAsync(1))!.CustomerId);
            }
            await using(var db=new InsuranceDbContext(options))
            {
                Assert.Equal(targetId,(await new PolicyRepository(db).GetByIdAsync(1))!.CustomerId);
                var audit=await db.AuditEvents.SingleAsync(e=>e.EntityType=="Policy"&&e.EntityId==1);
                Assert.Contains("CustomerId",audit.ChangedFields);
            }
        }
        finally{File.Delete(path);}
    }
}
