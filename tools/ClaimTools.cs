using System.ComponentModel;
using Microsoft.EntityFrameworkCore;

public sealed class ClaimTools(DbContextOptions<InsuranceDbContext> options)
{
    [Description("Get one claim by its number, including its status. Returns null if it does not exist.")]
    public async Task<ClaimResult?> GetClaimDetails(
        [Description("Claim number, for example CLM-1001")] string claimNumber)
    {
        await using var db = new InsuranceDbContext(options);
        return await db.Claims
            .Where(c => c.ClaimNumber == claimNumber)
            .Select(ClaimResult.FromClaim)
            .SingleOrDefaultAsync();
    }

    [Description("Get all claims made on one policy.")]
    public async Task<PolicyClaimsResult> GetPolicyClaims(
        [Description("Policy number, for example POL-1001")] string policyNumber)
    {
        await using var db = new InsuranceDbContext(options);
        List<ClaimResult> claims = await db.Claims
            .Where(c => c.Policy.PolicyNumber == policyNumber)
            .OrderBy(c => c.IncidentDate)
            .Select(ClaimResult.FromClaim)
            .ToListAsync();

        bool found = claims.Count > 0 || await db.Policies.AnyAsync(p => p.PolicyNumber == policyNumber);
        return new PolicyClaimsResult(found, claims);
    }

    [Description("List claims by status, policy type and incident date. Filters are combined; with none, returns all claims.")]
    public async Task<List<ClaimResult>> SearchClaims(
        [Description("Claim status")] ClaimStatus? status = null,
        [Description("Type of the policy the claim was made on")] PolicyType? policyType = null,
        [Description("Earliest incident date, inclusive")] DateOnly? fromDate = null,
        [Description("Latest incident date, inclusive")] DateOnly? toDate = null)
    {
        await using var db = new InsuranceDbContext(options);
        IQueryable<Claim> query = db.Claims;

        if (status is not null)
        {
            query = query.Where(c => c.Status == status);
        }
        if (policyType is not null)
        {
            query = query.Where(c => c.Policy.PolicyType == policyType);
        }
        if (fromDate is not null)
        {
            query = query.Where(c => c.IncidentDate >= fromDate);
        }
        if (toDate is not null)
        {
            query = query.Where(c => c.IncidentDate <= toDate);
        }

        return await query.OrderByDescending(c => c.IncidentDate).Select(ClaimResult.FromClaim).ToListAsync();
    }
}
