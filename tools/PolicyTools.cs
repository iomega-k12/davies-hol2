using System.ComponentModel;
using Microsoft.EntityFrameworkCore;

public sealed class PolicyTools(DbContextOptions<InsuranceDbContext> options)
{
    [Description("Get all policies held by one customer.")]
    public async Task<CustomerPoliciesResult> GetCustomerPolicies(
        [Description("Customer number, for example CUS-1001")] string customerNumber)
    {
        await using var db = new InsuranceDbContext(options);
        List<PolicyResult> policies = await db.Policies
            .Where(p => p.Customer.CustomerNumber == customerNumber)
            .OrderBy(p => p.PolicyNumber)
            .Select(PolicyResult.FromPolicy)
            .ToListAsync();

        bool found = policies.Count > 0 || await db.Customers.AnyAsync(c => c.CustomerNumber == customerNumber);
        return new CustomerPoliciesResult(found, policies);
    }

    [Description("Get one policy by its number. Returns null if it does not exist.")]
    public async Task<PolicyResult?> GetPolicyDetails(
        [Description("Policy number, for example POL-1001")] string policyNumber)
    {
        await using var db = new InsuranceDbContext(options);
        return await db.Policies
            .Where(p => p.PolicyNumber == policyNumber)
            .Select(PolicyResult.FromPolicy)
            .SingleOrDefaultAsync();
    }

    [Description("Get active policies that end between today and a number of days from now.")]
    public async Task<List<PolicyResult>> GetExpiringPolicies(
        [Description("Number of days to look ahead, for example 30")] int days)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(days);
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        DateOnly lastDay = today.AddDays(days);

        await using var db = new InsuranceDbContext(options);
        return await db.Policies
            .Where(p => p.Status == PolicyStatus.Active && p.EndDate >= today && p.EndDate <= lastDay)
            .OrderBy(p => p.EndDate)
            .Select(PolicyResult.FromPolicy)
            .ToListAsync();
    }
}
