using System.ComponentModel.DataAnnotations;
using InsuranceDashboard.Shared.Models;

namespace InsuranceDashboard.Api.Validation;

public static class DomainValidation
{
    public static Dictionary<string, string[]> Claim(Claim value)
    {
        var errors = Annotations(value);
        if (value.Status is not ("Open" or "Investigating" or "Pending" or "Closed"))
            errors[nameof(value.Status)] = ["Choose a supported claim status."];
        if (value.Amount < 0m || value.Amount > 1_000_000m)
            errors[nameof(value.Amount)] = ["Amount must be between zero and 1,000,000."];
        if (value.LossDate == default)
            errors[nameof(value.LossDate)] = ["A loss date is required."];
        return errors;
    }

    public static Dictionary<string, string[]> Customer(Customer value) => Annotations(value);

    public static Dictionary<string, string[]> Policy(Policy value)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(value.CustomerName))
            errors[nameof(value.CustomerName)] = ["Customer is required."];
        if (value.Type is not ("Auto" or "Home" or "Renters" or "Umbrella"))
            errors[nameof(value.Type)] = ["Choose a supported coverage type."];
        if (value.Premium < 0m)
            errors[nameof(value.Premium)] = ["Premium must not be negative."];
        if (value.EffectiveDate == default)
            errors[nameof(value.EffectiveDate)] = ["An effective date is required."];
        return errors;
    }

    private static Dictionary<string, string[]> Annotations(object value)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(value, new ValidationContext(value), results, true);
        return results.SelectMany(result => result.MemberNames.DefaultIfEmpty("Record")
                .Select(member => (member, message: result.ErrorMessage ?? "Invalid value.")))
            .GroupBy(x => x.member)
            .ToDictionary(group => group.Key, group => group.Select(x => x.message).ToArray());
    }
}
