using System.ComponentModel;
using System.Data.Common;
using Microsoft.Agents.AI;
using Microsoft.EntityFrameworkCore;

public sealed class SqlQueryTool(AIAgent sqlWriter, DbContextOptions<InsuranceDbContext> options)
{
    private const int MaxRows = 50;

    [Description("Answer a complex question by generating a SQL SELECT statement and running it. "
               + "Use only when no other function can answer, for example for totals, averages, rankings or comparisons.")]
    public async Task<SqlQueryResult> QueryWithGeneratedSql(
        [Description("The complete question in plain English, including any names, numbers and dates it depends on")]
        string question)
    {
        GeneratedSql generated = (await sqlWriter.RunAsync<GeneratedSql>(question)).Result;
        if (string.IsNullOrWhiteSpace(generated.Statement))
        {
            return Failed(generated, generated.Explanation);
        }

        Console.WriteLine($"   [generated SQL] {generated.Explanation}");
        Console.WriteLine($"      {generated.Statement.ReplaceLineEndings("\n      ")}");

        if (SqlGuard.FindProblem(generated.Statement) is { } problem)
        {
            return Failed(generated, problem);
        }

        try
        {
            return await RunAsync(generated);
        }
        catch (DbException ex)
        {
            return Failed(generated, ex.Message);
        }
    }

    private async Task<SqlQueryResult> RunAsync(GeneratedSql generated)
    {
        await using var db = new InsuranceDbContext(options);
        await db.Database.OpenConnectionAsync();
        await using DbCommand command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = generated.Statement;
        command.CommandTimeout = InsuranceDbContext.CommandTimeoutSeconds;

        await using DbDataReader reader = await command.ExecuteReaderAsync();
        string[] columns = [.. Enumerable.Range(0, reader.FieldCount).Select(reader.GetName)];
        var rows = new List<object?[]>();
        bool truncated = false;
        while (await reader.ReadAsync())
        {
            if (rows.Count == MaxRows)
            {
                truncated = true;
                command.Cancel();
                break;
            }

            var values = new object?[reader.FieldCount];
            for (int i = 0; i < values.Length; i++)
            {
                values[i] = reader.IsDBNull(i) ? null : reader.GetValue(i);
            }
            rows.Add(values);
        }

        Console.WriteLine($"   [SQL result] {rows.Count} row(s){(truncated ? $", limited to the first {MaxRows}" : "")}");
        return new SqlQueryResult
        {
            Statement = generated.Statement,
            Explanation = generated.Explanation,
            TablesUsed = generated.TablesUsed,
            Columns = columns,
            Rows = rows,
            Truncated = truncated,
        };
    }

    private static SqlQueryResult Failed(GeneratedSql generated, string error)
    {
        Console.WriteLine($"   [SQL not run or failed] {error}");
        return new SqlQueryResult
        {
            Statement = generated.Statement,
            Explanation = generated.Explanation,
            TablesUsed = generated.TablesUsed,
            Error = error,
        };
    }
}
