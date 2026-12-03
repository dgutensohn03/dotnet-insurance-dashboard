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
        // Keep the legacy wire contract while avoiding silent ambiguity on reassignment.
        if(row.Customer.Name!=policy.CustomerName)
        {
            var matches=await db.Customers.Where(x=>x.Name==policy.CustomerName&&!x.IsArchived).Take(2).ToListAsync();
            if(matches.Count!=1)throw new DomainConflictException("Select an existing, uniquely named active customer.");
            row.Customer=matches[0];
        }
        row.Type=policy.Type;row.PremiumCents=Money.ToCents(policy.Premium);row.Active=policy.Active;row.EffectiveDate=policy.EffectiveDate;
        await db.SaveAuditedAsync(row,"Policy","Update");return row.ToModel();
    }
}
