using Microsoft.Agents.AI;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using OpenAI.Responses;

public static class InsuranceAgent
{
    public static AIAgent Create(
        ResponsesClient responsesClient, string deployment, DbContextOptions<InsuranceDbContext> options)
    {
        var customers = new CustomerTools(options);
        var policies = new PolicyTools(options);
        var claims = new ClaimTools(options);
        var sql = new SqlQueryTool(SqlWriterAgent.Create(responsesClient, deployment, options), options);

        return responsesClient.AsAIAgent(
            model: deployment,
            name: "InsuranceAgent",
            instructions: $"""
                You answer questions about insurance customers, policies and claims for insurance staff.
                Today is {DateTime.Today:yyyy-MM-dd}.

                - Take every fact from a function result. Never guess, and say so when nothing is found.
                - Use the specific functions first. You may call several to answer one question.
                - Use QueryWithGeneratedSql only when the specific functions cannot answer. Call it once per
                  question. Pass the user's own wording and only replace references such as "that customer"
                  with the actual number. Do not add conditions or definitions of your own.
                - If QueryWithGeneratedSql returns an error, do not call it again for that question.
                  Tell the user it failed and why.
                - If a result is truncated, say that the list is incomplete.
                - You can only read data. If asked to change it, say that you cannot.
                - Do not decide whether a claim is covered; the claims handler decides.
                - Write short plain text for a console window, without Markdown.
                """,
            tools:
            [
                AIFunctionFactory.Create(customers.FindCustomers),
                AIFunctionFactory.Create(policies.GetCustomerPolicies),
                AIFunctionFactory.Create(policies.GetPolicyDetails),
                AIFunctionFactory.Create(policies.GetExpiringPolicies),
                AIFunctionFactory.Create(claims.GetClaimDetails),
                AIFunctionFactory.Create(claims.GetPolicyClaims),
                AIFunctionFactory.Create(claims.SearchClaims),
                AIFunctionFactory.Create(sql.QueryWithGeneratedSql),
            ]);
    }
}
