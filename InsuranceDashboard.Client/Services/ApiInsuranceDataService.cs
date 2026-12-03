using System.Net.Http.Json;
using InsuranceDashboard.Shared.Models;

namespace InsuranceDashboard.Client.Services;

public sealed class ApiInsuranceDataService(HttpClient httpClient, IConfiguration configuration) : IInsuranceDataService
{
    private readonly string _apiBaseUrl = configuration["ApiBaseUrl"]?.TrimEnd('/') ?? "http://localhost:5159";

    public async Task<IReadOnlyList<Policy>> GetPoliciesAsync() =>
        await httpClient.GetFromJsonAsync<List<Policy>>($"{_apiBaseUrl}/api/policies") ?? [];

    public async Task<IReadOnlyList<Claim>> GetClaimsAsync() =>
        await httpClient.GetFromJsonAsync<List<Claim>>($"{_apiBaseUrl}/api/claims") ?? [];

    public async Task<IReadOnlyList<Customer>> GetCustomersAsync() =>
        await httpClient.GetFromJsonAsync<List<Customer>>($"{_apiBaseUrl}/api/customers") ?? [];

    public async Task<DashboardSummary> GetSummaryAsync() =>
        await httpClient.GetFromJsonAsync<DashboardSummary>($"{_apiBaseUrl}/api/summary") ?? new(0, 0, 0, 0, 0);

    public async Task<RecordHistory> GetHistoryAsync(string entityType,int id) =>
        await httpClient.GetFromJsonAsync<RecordHistory>($"{_apiBaseUrl}/api/history/{Uri.EscapeDataString(entityType)}/{id}")
        ?? throw new InvalidOperationException("API did not return record history.");

    public async Task<Claim> AddClaimAsync(Claim claim)
    {
        var response = await httpClient.PostAsJsonAsync($"{_apiBaseUrl}/api/claims", claim);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Claim>() ?? throw new InvalidOperationException("API did not return a claim.");
    }

    public async Task<Claim> UpdateClaimAsync(Claim claim)
    {
        var response = await httpClient.PutAsJsonAsync($"{_apiBaseUrl}/api/claims/{claim.Id}", claim);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Claim>() ?? throw new InvalidOperationException("API did not return a claim.");
    }

    public Task<Claim> ArchiveClaimAsync(int id,long revision) => PostLifecycleAsync<Claim>($"api/claims/{id}/archive?revision={revision.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
    public Task<Claim> RestoreClaimAsync(int id,long revision) => PostLifecycleAsync<Claim>($"api/claims/{id}/restore?revision={revision.ToString(System.Globalization.CultureInfo.InvariantCulture)}");

    public async Task<Policy> UpdatePolicyAsync(Policy policy)
    {
        var response = await httpClient.PutAsJsonAsync($"{_apiBaseUrl}/api/policies/{policy.Id}", policy);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Policy>() ?? throw new InvalidOperationException("API did not return a policy.");
    }

    public async Task<Customer> AddCustomerAsync(Customer customer)
    {
        var response = await httpClient.PostAsJsonAsync($"{_apiBaseUrl}/api/customers", customer);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Customer>() ?? throw new InvalidOperationException("API did not return a customer.");
    }

    public async Task<Customer> UpdateCustomerAsync(Customer customer)
    {
        var response = await httpClient.PutAsJsonAsync($"{_apiBaseUrl}/api/customers/{customer.Id}", customer);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Customer>() ?? throw new InvalidOperationException("API did not return a customer.");
    }

    public Task<Customer> ArchiveCustomerAsync(int id,long revision) => PostLifecycleAsync<Customer>($"api/customers/{id}/archive?revision={revision.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
    public Task<Customer> RestoreCustomerAsync(int id,long revision) => PostLifecycleAsync<Customer>($"api/customers/{id}/restore?revision={revision.ToString(System.Globalization.CultureInfo.InvariantCulture)}");

    private async Task<T> PostLifecycleAsync<T>(string path)
    {
        var response = await httpClient.PostAsync($"{_apiBaseUrl}/{path}", null);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>() ?? throw new InvalidOperationException("API did not return the updated record.");
    }
}
