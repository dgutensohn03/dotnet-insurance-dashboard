namespace InsuranceDashboard.Shared.Models;

public record Policy(
    int Id,
    string PolicyNumber,
    string CustomerName,
    string Type,
    decimal Premium,
    bool Active,
    DateOnly EffectiveDate)
{
    // CustomerName is display-only; CustomerId is the relationship key.
    public int CustomerId { get; init; }
    public long Revision { get; init; } = 1;
}
