using InsuranceDashboard.Shared.Models;

namespace InsuranceDashboard.Client.Services;

public interface IInsuranceDataService
{
    Task<IReadOnlyList<Policy>> GetPoliciesAsync();
    Task<IReadOnlyList<Claim>> GetClaimsAsync();
    Task<IReadOnlyList<Customer>> GetCustomersAsync();
    Task<DashboardSummary> GetSummaryAsync();
    Task<RecordHistory> GetHistoryAsync(string entityType,int id);
    Task<Claim> AddClaimAsync(Claim claim);
    Task<Claim> UpdateClaimAsync(Claim claim);
    Task<Claim> ArchiveClaimAsync(int id,long revision);
    Task<Claim> RestoreClaimAsync(int id,long revision);
    Task<Policy> UpdatePolicyAsync(Policy policy);
    Task<Customer> AddCustomerAsync(Customer customer);
    Task<Customer> UpdateCustomerAsync(Customer customer);
    Task<Customer> ArchiveCustomerAsync(int id,long revision);
    Task<Customer> RestoreCustomerAsync(int id,long revision);
}
