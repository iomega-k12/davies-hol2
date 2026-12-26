#!/usr/bin/env dotnet
#:package Microsoft.Agents.AI.OpenAI@1.29.0
#:package Microsoft.EntityFrameworkCore.SqlServer@11.0.1
#:package Microsoft.SqlServer.TransactSql.ScriptDom@180.154.0
#:property PublishAot=false
#:property NoWarn=$(NoWarn);OPENAI001
#:include agents/InsuranceAgent.cs
#:include agents/SqlWriterAgent.cs
#:include tools/CustomerTools.cs
#:include tools/PolicyTools.cs
#:include tools/ClaimTools.cs
#:include tools/SqlQueryTool.cs
#:include data/EnvFile.cs
#:include data/Entities.cs
#:include data/InsuranceDbContext.cs
#:include data/Results.cs
#:include data/SqlGuard.cs

using System.ClientModel;
using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OpenAI;
using OpenAI.Responses;

string appFolder = AppContext.GetData("EntryPointFileDirectoryPath") as string ?? Directory.GetCurrentDirectory();
EnvFile.Load(Path.Combine(appFolder, ".env"));

string endpoint = EnvFile.Require("AZURE_OPENAI_ENDPOINT");
string deployment = EnvFile.Require("AZURE_OPENAI_DEPLOYMENT_NAME");
string apiKey = EnvFile.Require("AZURE_OPENAI_API_KEY");
var dbOptions = InsuranceDbContext.CreateOptions(EnvFile.Require("INSURANCE_SQL_CONNECTION_STRING"));

await using (var db = new InsuranceDbContext(dbOptions))
{
    if (!await db.Database.CanConnectAsync())
    {
        Console.WriteLine(@"Cannot connect to the database. Run .\scripts\initialize-db.ps1 first.");
        return 1;
    }
}

var openAIClient = new OpenAIClient(
    new ApiKeyCredential(apiKey),
    new OpenAIClientOptions { Endpoint = new Uri($"{endpoint.TrimEnd('/')}/openai/v1/") });

ResponsesClient responsesClient = openAIClient.GetResponsesClient();

AIAgent agent = InsuranceAgent.Create(responsesClient, deployment, dbOptions);
AgentSession session = await agent.CreateSessionAsync();

Console.WriteLine("Ask about customers, policies and claims. Type 'exit' to quit.");

while (true)
{
    Console.WriteLine();
    Console.Write("You:   ");
    string? question = Console.ReadLine()?.Trim();
    if (question is null || question.Equals("exit", StringComparison.OrdinalIgnoreCase))
    {
        return 0;
    }
    if (question.Length == 0)
    {
        continue;
    }

    try
    {
        await AskAsync(question);
    }
    catch (Exception ex) when (ex is ClientResultException or HttpRequestException)
    {
        Console.WriteLine();
        Console.WriteLine($"The model request failed: {ex.Message}");
    }
}

async Task AskAsync(string question)
{
    bool writingAnswer = false;
    await foreach (AgentResponseUpdate update in agent.RunStreamingAsync(question, session))
    {
        foreach (FunctionCallContent call in update.Contents.OfType<FunctionCallContent>())
        {
            if (writingAnswer)
            {
                Console.WriteLine();
                writingAnswer = false;
            }
            Console.WriteLine($"   [function] {call.Name}({FormatArguments(call.Arguments)})");
        }

        if (update.Text.Length > 0)
        {
            if (!writingAnswer)
            {
                Console.Write("Agent: ");
                writingAnswer = true;
            }
            Console.Write(update.Text);
        }
    }
    Console.WriteLine();
}

static string FormatArguments(IDictionary<string, object?>? arguments) =>
    string.Join(", ", (arguments ?? new Dictionary<string, object?>())
        .Where(argument => argument.Value is not (null or JsonElement { ValueKind: JsonValueKind.Null }))
        .Select(argument => $"{argument.Key}: {JsonSerializer.Serialize(argument.Value)}"));
