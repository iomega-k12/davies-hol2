using Microsoft.Agents.AI;
using Microsoft.EntityFrameworkCore;
using OpenAI.Responses;

public static class SqlWriterAgent
{
    public static AIAgent Create(
        ResponsesClient responsesClient, string deployment, DbContextOptions<InsuranceDbContext> options)
    {
        using var db = new InsuranceDbContext(options);

        // The schema comes from the EF Core model, so the prompt cannot drift from the entity classes.
        string instructions = $"""
            You write Microsoft SQL Server (T-SQL) queries for an insurance database.

            Rules:
            - Write exactly one SELECT statement. A WITH clause before it is allowed.
            - Use only the tables and columns below. If they cannot answer the question, return a null statement.
            - Do not add filters the question does not ask for.
            - One customer has many policies and one policy has many claims. When totalling both policies and
              claims, total each in its own CTE before joining, so that no amount is counted twice.
            - Give every calculated column a clear alias.
            - Prefer customer, policy and claim numbers and names over internal Id columns.
            - Today is {DateTime.Today:yyyy-MM-dd}. Use this date instead of GETDATE().

            Allowed values:
            - Policies.PolicyType: {string.Join(", ", Enum.GetNames<PolicyType>())}
            - Policies.Status: {string.Join(", ", Enum.GetNames<PolicyStatus>())}
            - Claims.Status: {string.Join(", ", Enum.GetNames<ClaimStatus>())}

            Meaning of approved amounts:
            - Claims.ApprovedAmount is filled in for claims with status Approved or Paid, and null for all others.
            - For approved amounts, use Claims.ApprovedAmount without filtering on Status, unless the question
              names a status.

            Tables:
            {db.Database.GenerateCreateScript()}
            """;

        return responsesClient.AsAIAgent(model: deployment, name: "SqlWriter", instructions: instructions);
    }
}
