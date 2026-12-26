using System.ComponentModel;
using System.Linq.Expressions;

public sealed record CustomerResult(
    string CustomerNumber, string FullName, string Email, string Phone, string City, DateOnly DateOfBirth)
{
    public static readonly Expression<Func<Customer, CustomerResult>> FromCustomer = c => new CustomerResult(
        c.CustomerNumber, c.FullName, c.Email, c.Phone, c.City, c.DateOfBirth);
}

public sealed record PolicyResult(
    string PolicyNumber, string CustomerNumber, string CustomerName, PolicyType PolicyType,
    DateOnly StartDate, DateOnly EndDate, decimal AnnualPremium, decimal CoverageLimit, PolicyStatus Status)
{
    public static readonly Expression<Func<Policy, PolicyResult>> FromPolicy = p => new PolicyResult(
        p.PolicyNumber, p.Customer.CustomerNumber, p.Customer.FullName, p.PolicyType,
        p.StartDate, p.EndDate, p.AnnualPremium, p.CoverageLimit, p.Status);
}

public sealed record ClaimResult(
    string ClaimNumber, string PolicyNumber, PolicyType PolicyType, string CustomerNumber, string CustomerName,
    DateOnly IncidentDate, DateOnly ReportedDate, string Description,
    decimal ClaimedAmount, decimal? ApprovedAmount, ClaimStatus Status)
{
    public static readonly Expression<Func<Claim, ClaimResult>> FromClaim = c => new ClaimResult(
        c.ClaimNumber, c.Policy.PolicyNumber, c.Policy.PolicyType,
        c.Policy.Customer.CustomerNumber, c.Policy.Customer.FullName,
        c.IncidentDate, c.ReportedDate, c.Description, c.ClaimedAmount, c.ApprovedAmount, c.Status);
}

public sealed record CustomerPoliciesResult(bool CustomerFound, IReadOnlyList<PolicyResult> Policies);

public sealed record PolicyClaimsResult(bool PolicyFound, IReadOnlyList<ClaimResult> Claims);

public sealed class GeneratedSql
{
    [Description("One T-SQL SELECT statement, or null if the tables cannot answer the question")]
    public string? Statement { get; set; }

    [Description("One sentence: what the statement returns, or why the question cannot be answered")]
    public string Explanation { get; set; } = "";

    [Description("Names of the tables used")]
    public string[] TablesUsed { get; set; } = [];
}

public sealed class SqlQueryResult
{
    public string? Statement { get; init; }
    public string Explanation { get; init; } = "";
    public string[] TablesUsed { get; init; } = [];
    public IReadOnlyList<string> Columns { get; init; } = [];
    public IReadOnlyList<object?[]> Rows { get; init; } = [];

    [Description("True if there were more rows than the limit, so Rows is incomplete")]
    public bool Truncated { get; init; }

    [Description("Null when the query succeeded")]
    public string? Error { get; init; }
}
