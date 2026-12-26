using System.Text.Json.Serialization;

[JsonConverter(typeof(JsonStringEnumConverter<PolicyType>))]
public enum PolicyType { Motor, Property, Travel, Liability }

[JsonConverter(typeof(JsonStringEnumConverter<PolicyStatus>))]
public enum PolicyStatus { Active, Expired, Cancelled }

[JsonConverter(typeof(JsonStringEnumConverter<ClaimStatus>))]
public enum ClaimStatus { Submitted, InReview, Approved, Rejected, Paid }

public sealed class Customer
{
    public int CustomerId { get; set; }
    public required string CustomerNumber { get; set; }
    public required string FullName { get; set; }
    public required string Email { get; set; }
    public required string Phone { get; set; }
    public required string City { get; set; }
    public DateOnly DateOfBirth { get; set; }
    public List<Policy> Policies { get; set; } = [];
}

public sealed class Policy
{
    public int PolicyId { get; set; }
    public required string PolicyNumber { get; set; }
    public int CustomerId { get; set; }
    public PolicyType PolicyType { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public decimal AnnualPremium { get; set; }
    public decimal CoverageLimit { get; set; }
    public PolicyStatus Status { get; set; }
    public Customer Customer { get; set; } = null!;
    public List<Claim> Claims { get; set; } = [];
}

public sealed class Claim
{
    public int ClaimId { get; set; }
    public required string ClaimNumber { get; set; }
    public int PolicyId { get; set; }
    public DateOnly IncidentDate { get; set; }
    public DateOnly ReportedDate { get; set; }
    public required string Description { get; set; }
    public decimal ClaimedAmount { get; set; }
    public decimal? ApprovedAmount { get; set; }
    public ClaimStatus Status { get; set; }
    public Policy Policy { get; set; } = null!;
}
