using InsuranceDashboard.Api.Data;
using InsuranceDashboard.Shared.Models;
using Microsoft.EntityFrameworkCore;

namespace InsuranceDashboard.Api.Repositories;

public sealed class PolicyRepository(InsuranceDbContext db) : IPolicyRepository
{
    private IQueryable<PolicyEntity> Rows => db.Policies.Include(x=>x.Customer);
    public async Task<IReadOnlyList<Policy>> GetAllAsync() => (await Rows.AsNoTracking().OrderBy(x=>x.Id).ToListAsync()).Select(x=>x.ToModel()).ToList();
    public async Task<Policy?> GetByIdAsync(int id) => (await Rows.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id))?.ToModel();
    public async Task<Policy?> UpdateAsync(int id,Policy policy)
    {
        var row=await Rows.SingleOrDefaultAsync(x=>x.Id==id);if(row is null)return null;
        RecordRevision.Require(policy.Revision,row.Revision);
        if(policy.CustomerId<=0)throw new DomainConflictException("A customer ID is required.");
        // Existing archived relationships remain readable/editable; new assignments require an active customer.
        if(row.CustomerId!=policy.CustomerId)
        {
            var customer=await db.Customers.SingleOrDefaultAsync(x=>x.Id==policy.CustomerId&&!x.IsArchived);
            if(customer is null)throw new DomainConflictException("Select an existing active customer.");
            row.Customer=customer;
            row.CustomerId=customer.Id;
        }
        row.Type=policy.Type;row.PremiumCents=Money.ToCents(policy.Premium);row.Active=policy.Active;row.EffectiveDate=policy.EffectiveDate;
        await db.SaveAuditedAsync(row,"Policy","Update");return row.ToModel();
    }
}
