using Xunit;
using InsuranceDashboard.Client.Services;

namespace InsuranceDashboard.Tests;

public sealed class HistoryDemoTests
{
    [Fact]
    public async Task ActivityIsScopedAndSessionOnly()
    {
        var service=new DemoInsuranceDataService();
        var claim=(await service.GetClaimsAsync()).First();
        Assert.Empty((await service.GetHistoryAsync("Claim",claim.Id)).Entries);
        var archived=await service.ArchiveClaimAsync(claim.Id,claim.Revision);
        await service.ArchiveClaimAsync(claim.Id,archived.Revision);
        await service.RestoreClaimAsync(claim.Id,archived.Revision);
        var history=await service.GetHistoryAsync("Claim",claim.Id);
        Assert.True(history.IsSessionOnly);
        Assert.Equal(new[]{"Restore","Archive"},history.Entries.Select(x=>x.Action));
        Assert.Empty((await service.GetHistoryAsync("Customer",claim.Id)).Entries);
        Assert.Empty((await new DemoInsuranceDataService().GetHistoryAsync("Claim",claim.Id)).Entries);
    }
}
