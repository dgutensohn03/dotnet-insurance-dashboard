using Xunit;
using InsuranceDashboard.Api.Validation;
using InsuranceDashboard.Shared.Models;

namespace InsuranceDashboard.Tests;

public class DomainValidationTests
{
    [Fact]
    public void RejectsInvalidClaimStatusAndAmount()
    {
        var claim = new Claim { ClaimNumber = "CLM-100", PolicyNumber = "AUTO-1001", Status = "Unknown", Amount = -1m };
        var errors = DomainValidation.Claim(claim);
        Assert.Contains(nameof(Claim.Status), errors.Keys);
        Assert.Contains(nameof(Claim.Amount), errors.Keys);
    }

    [Theory]
    [InlineData("Open")]
    [InlineData("Investigating")]
    [InlineData("Pending")]
    [InlineData("Closed")]
    public void AcceptsSupportedClaimStatuses(string status)
    {
        Assert.Empty(DomainValidation.Claim(new Claim { ClaimNumber = "CLM-100", PolicyNumber = "AUTO-1001", Status = status, Amount = 50m }));
    }

    [Fact]
    public void RejectsInvalidCustomerContact()
    {
        var errors = DomainValidation.Customer(new Customer(1, "", "invalid-email", "XYZ", 0, 0m));
        Assert.Contains(nameof(Customer.Name), errors.Keys);
        Assert.Contains(nameof(Customer.Email), errors.Keys);
        Assert.Contains(nameof(Customer.State), errors.Keys);
    }

    [Fact]
    public void RejectsInvalidPolicy()
    {
        var errors = DomainValidation.Policy(new Policy(1, "P-1", "", "Unknown", -1m, true, default));
        Assert.Contains(nameof(Policy.CustomerName), errors.Keys);
        Assert.Contains(nameof(Policy.Type), errors.Keys);
        Assert.Contains(nameof(Policy.Premium), errors.Keys);
        Assert.Contains(nameof(Policy.EffectiveDate), errors.Keys);
    }
}
