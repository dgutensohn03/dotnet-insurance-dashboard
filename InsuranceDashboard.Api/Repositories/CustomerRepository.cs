using InsuranceDashboard.Api.Data;
using InsuranceDashboard.Shared.Models;
using Microsoft.EntityFrameworkCore;

namespace InsuranceDashboard.Api.Repositories;

public sealed class CustomerRepository(InsuranceDbContext db) : ICustomerRepository
{
    private async Task<Customer> Populate(Customer row)
    {
        var policies=await db.Policies.AsNoTracking().Where(x=>x.CustomerId==row.Id&&x.Active).Select(x=>x.PremiumCents).ToListAsync();
        row.PolicyCount=policies.Count;row.TotalPremium=policies.Sum(x=>x/100m)*12m;return row;
    }
    public async Task<IReadOnlyList<Customer>> GetAllAsync()
    {
        var rows=await db.Customers.AsNoTracking().OrderBy(x=>x.Name).ToListAsync();
        var policies=await db.Policies.AsNoTracking().Where(x=>x.Active).ToListAsync();
        var groups=policies.GroupBy(x=>x.CustomerId).ToDictionary(g=>g.Key,g=>(Count:g.Count(),Premium:g.Sum(x=>x.PremiumCents/100m)*12m));
        foreach(var row in rows)if(groups.TryGetValue(row.Id,out var totals)){row.PolicyCount=totals.Count;row.TotalPremium=totals.Premium;}
        return rows;
    }
    public async Task<Customer?> GetByIdAsync(int id)
    {
        var row=await db.Customers.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id);return row is null?null:await Populate(row);
    }
    public async Task<Customer> AddAsync(Customer customer)
    {
        var row=new Customer {Name=customer.Name.Trim(),Email=customer.Email.Trim(),State=customer.State.ToUpperInvariant(),LastUpdatedAt=DateTimeOffset.UtcNow};
        db.Customers.Add(row);await db.SaveAuditedAsync(row,"Customer","Create");return row;
    }
    public async Task<Customer?> UpdateAsync(int id,Customer customer)
    {
        var row=await db.Customers.FindAsync(id);if(row is null)return null;
        RecordRevision.Require(customer.Revision,row.Revision);
        row.Name=customer.Name.Trim();row.Email=customer.Email.Trim();row.State=customer.State.ToUpperInvariant();row.LastUpdatedAt=DateTimeOffset.UtcNow;
        await db.SaveAuditedAsync(row,"Customer","Update");return await Populate(row);
    }
    public Task<Customer?> ArchiveAsync(int id,long revision)=>SetArchived(id,true,revision);
    public Task<Customer?> RestoreAsync(int id,long revision)=>SetArchived(id,false,revision);
    private async Task<Customer?> SetArchived(int id,bool archived,long revision)
    {
        var row=await db.Customers.FindAsync(id);if(row is null)return null;
        RecordRevision.Require(revision,row.Revision);
        if(row.IsArchived!=archived){row.IsArchived=archived;row.LastUpdatedAt=DateTimeOffset.UtcNow;row.ArchivedAt=archived?row.LastUpdatedAt:null;await db.SaveAuditedAsync(row,"Customer",archived?"Archive":"Restore");}
        return await Populate(row);
    }
}
