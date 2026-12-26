using Microsoft.SqlServer.TransactSql.ScriptDom;

public static class SqlGuard
{
    // Returns null if the text is exactly one read-only SELECT statement, otherwise the reason it was rejected.
    public static string? FindProblem(string sql)
    {
        var parser = new TSql160Parser(initialQuotedIdentifiers: true);
        TSqlFragment fragment = parser.Parse(new StringReader(sql), out IList<ParseError> errors);
        if (errors.Count > 0)
        {
            return $"The SQL is not valid: {errors[0].Message}";
        }

        TSqlStatement[] statements = [.. ((TSqlScript)fragment).Batches.SelectMany(batch => batch.Statements)];
        return statements switch
        {
            [SelectStatement { Into: null }] => null,
            [SelectStatement] => "SELECT INTO is not allowed because it creates a table.",
            [_] => "Only SELECT statements are allowed.",
            _ => "Exactly one statement is allowed.",
        };
    }
}
