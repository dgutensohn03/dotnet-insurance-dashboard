using InsuranceDashboard.Api.Data;
using InsuranceDashboard.Shared.Models;
using Microsoft.EntityFrameworkCore;

namespace InsuranceDashboard.Api.Repositories;

public sealed class ClaimsRepository(InsuranceDbContext db) : IClaimsRepository
{
    private IQueryable<ClaimEntity> Rows => db.Claims.Include(x => x.Policy);
    public async Task<IReadOnlyList<Claim>> GetAllAsync() => (await Rows.AsNoTracking().OrderByDescending(x=>x.LossDate).ToListAsync()).Select(x=>x.ToModel()).ToList();
    public async Task<Claim?> GetByIdAsync(int id) => (await Rows.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id))?.ToModel();
    private async Task<PolicyEntity> ResolvePolicy(string number) =>
        await db.Policies.SingleOrDefaultAsync(x=>x.PolicyNumber==number) ?? throw new DomainConflictException("Unknown policy number.");

    public async Task<Claim> AddAsync(Claim claim)
    {
        var policy=await ResolvePolicy(claim.PolicyNumber);
        var row=new ClaimEntity { ClaimNumber=claim.ClaimNumber.Trim(), Policy=policy, Status=claim.Status, AmountCents=Money.ToCents(claim.Amount),
            LossDate=claim.LossDate, LastUpdatedAt=DateTimeOffset.UtcNow };
        db.Claims.Add(row); await db.SaveAuditedAsync(row,"Claim","Create"); return row.ToModel();
    }
    public async Task<Claim?> UpdateAsync(int id, Claim claim)
    {
        var row=await Rows.SingleOrDefaultAsync(x=>x.Id==id); if(row is null)return null;
        RecordRevision.Require(claim.Revision,row.Revision);
        row.Policy=await ResolvePolicy(claim.PolicyNumber); row.Status=claim.Status; row.AmountCents=Money.ToCents(claim.Amount);
        row.LossDate=claim.LossDate; row.LastUpdatedAt=DateTimeOffset.UtcNow;
        await db.SaveAuditedAsync(row,"Claim","Update"); return row.ToModel();
    }
    public Task<Claim?> ArchiveAsync(int id,long revision)=>SetArchived(id,true,revision);
    public Task<Claim?> RestoreAsync(int id,long revision)=>SetArchived(id,false,revision);
    private async Task<Claim?> SetArchived(int id,bool archived,long revision)
    {
        var row=await Rows.SingleOrDefaultAsync(x=>x.Id==id);if(row is null)return null;
        RecordRevision.Require(revision,row.Revision);
        if(row.IsArchived!=archived){row.IsArchived=archived;row.LastUpdatedAt=DateTimeOffset.UtcNow;row.ArchivedAt=archived?row.LastUpdatedAt:null;await db.SaveAuditedAsync(row,"Claim",archived?"Archive":"Restore");}
        return row.ToModel();
    }
}
