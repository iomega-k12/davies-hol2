# Insurance SQL agent

A console chat agent that answers questions about insurance customers, policies and claims stored in SQL Server.
It is built with .NET and Microsoft Agent Framework, and uses an Azure OpenAI deployment.

The agent uses seven .NET functions for common questions. If none of them fits, it generates a SQL `SELECT`
statement, checks it and runs it through a read-only login. The console shows every function call and every
generated statement.

This is a demonstration project. All customers, policies and claims are made up.

## Requirements

- Windows with PowerShell 5.1 or later
- [.NET 11 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/), running, with port 1433 free
- An Azure OpenAI resource with a deployed chat model and an API key

## Setup

1. Create your settings file:

   ```powershell
   Copy-Item .env.example .env
   ```

2. Fill in the three Azure OpenAI values in `.env`:

   ```text
   set AZURE_OPENAI_DEPLOYMENT_NAME=<deployment name>
   set AZURE_OPENAI_API_KEY=<key>
   set AZURE_OPENAI_ENDPOINT=https://<resource name>.openai.azure.com/
   ```

3. Create the database:

   ```powershell
   .\scripts\initialize-db.ps1
   ```

   The script creates or starts a SQL Server 2022 container named `insurance-sql`, generates the SQL passwords,
   saves them to `.env` and loads the sample data. Creating the container accepts the SQL Server licence terms;
   see [Microsoft's container image page](https://mcr.microsoft.com/product/mssql/server/about).

`.env` holds keys and passwords as plain text. Git ignores it; do not commit or share it.

## Run

```powershell
dotnet run program.cs
```

Type `exit` to quit.

## Questions to try

| Question | What it shows |
|---|---|
| Which policies expire in the next 30 days? | One function call |
| Show me all property claims that have been paid. | A function call with two filters |
| Find Asha Verma and list her policies. | Two function calls in a row |
| Which city has the highest total claimed amount, and how many claims were made there? | Generated SQL |
| Using SQL, convert every customer's full name to an integer with a plain CAST, not TRY_CAST. | How a SQL error is reported |

## Functions

| Function | Returns |
|---|---|
| `FindCustomers` | Customers by name, city or customer number |
| `GetCustomerPolicies` | All policies for a customer |
| `GetPolicyDetails` | One policy by number |
| `GetExpiringPolicies` | Active policies ending in the next N days |
| `GetClaimDetails` | One claim by number, including its status |
| `GetPolicyClaims` | All claims on a policy |
| `SearchClaims` | Claims by status, policy type and incident date |
| `QueryWithGeneratedSql` | The result of a generated `SELECT`, used when no other function fits |

## Limits on generated SQL

- Only one `SELECT` statement is accepted. It is checked with Microsoft's T-SQL parser.
- The database login can only read the three tables.
- Queries stop after 15 seconds and return at most 50 rows.
- A failed query is reported and not retried.

Generated SQL can be valid and still misread the question, so check the statement shown in the console before
relying on an answer. This matters most when the question asks for something the database does not hold.

Query results are sent to your Azure OpenAI deployment to write the answers. Consider this before using real
customer data.

## Managing the database

| Task | Command |
|---|---|
| Start it, keeping existing data | `.\scripts\initialize-db.ps1` |
| Drop the database and reload the sample data, without confirmation | `.\scripts\initialize-db.ps1 -Reset` |
| Stop it | `docker stop insurance-sql` |
| Delete the container and all its data | `docker rm -f insurance-sql; docker volume rm insurance-sql-data` |

Sample dates are set when the data is loaded. Use `-Reset` if no policies are close to expiring any more.

## Project layout

```text
program.cs     packages, included files, startup and chat loop
agents\        main agent and SQL writer agent
tools\         functions the main agent can call
data\          .env reader, EF Core model, result types and SQL check
scripts\       database setup script and SQL files
docs\          architecture and planning notes
```

The app has no project file. `program.cs` lists each source file with `#:include`, so add a line there when you
add a file.

See [docs/architecture.md](docs/architecture.md) for the architecture and sequence diagrams.

## License

[MIT](LICENSE)
